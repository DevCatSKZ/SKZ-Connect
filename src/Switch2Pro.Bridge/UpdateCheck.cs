using System.Net.Http.Headers;
using System.Reflection;
using System.Text.Json;

namespace Switch2Pro.Bridge;

/// <summary>
/// Sucht auf GitHub nach einer neueren Version (Releases mit Tag „v1.2.3“, wie sie der Build-Workflow anlegt) und lädt
/// auf Wunsch deren Installer herunter (<see cref="DownloadAsync"/>). Heruntergeladen wird nur, wenn der Benutzer
/// zustimmt, nur von GitHub, und die Datei wird geprüft (Größe, SHA-256, falls GitHub sie angibt). Fehler (offline,
/// privates Repo) werden still ignoriert.
/// </summary>
internal static class UpdateCheck
{
    private const string Releases = "https://api.github.com/repos/DevCatSKZ/SKZ-Connect/releases?per_page=30";
    private const string TagPrefix = "v";

    /// <summary>Gefundene Version: Seite des Releases und – falls vorhanden – die passende Paket-Datei.</summary>
    public sealed record Update(Version Version, string Url, Installer? Setup = null);

    /// <summary>Paket-Datei eines Releases (Name, Download-Adresse, Größe, SHA-256 als Hex – falls GitHub sie liefert).
    /// Installiert: „SKZ-Connect-Setup-….exe“; portable: „SKZ-Connect-Portable-….zip“.</summary>
    public sealed record Installer(string Name, string Url, long Size, string? Sha256)
    {
        public bool IsZip => Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Paket unter den Dateien eines Releases: Setup-EXE, in der portablen Variante das ZIP.</summary>
    private static Installer? FindInstaller(JsonElement release, bool portable)
    {
        string[] prefixes = portable ? ["SKZ-Connect-Portable"] : ["SKZ-Connect-Setup"];
        string extension = portable ? ".zip" : ".exe";
        if (!release.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return null;
        foreach (var asset in assets.EnumerateArray())
        {
            string? name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
            string? url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (name is null || url is null || !prefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase))
                || !name.EndsWith(extension, StringComparison.OrdinalIgnoreCase) || !IsGitHub(url))
                continue;
            long size = asset.TryGetProperty("size", out var s) && s.TryGetInt64(out long v) ? v : 0;
            // GitHub liefert „digest“: "sha256:…" für neuere Uploads.
            string? digest = asset.TryGetProperty("digest", out var d) ? d.GetString() : null;
            string? sha = digest is not null && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase) ? digest[7..] : null;
            return new Installer(name, url, size, sha);
        }
        return null;
    }

    /// <summary>Nur Downloads von GitHub (Release-Dateien liegen dort bzw. werden dorthin umgeleitet).</summary>
    private static bool IsGitHub(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
        && (uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
            || uri.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase));

    /// <summary>So lange darf der Download ohne neue Daten stehen, dann gilt er als gescheitert.</summary>
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Kopiert bis zum Ende von <paramref name="source"/> und meldet jeden Block an <paramref name="onBlock"/>. Kommen
    /// <paramref name="idle"/> lang keine Daten, bricht es mit <see cref="OperationCanceledException"/> ab: Das Timeout von
    /// HttpClient gilt bei ResponseHeadersRead nur bis zu den Kopfzeilen, eine stehende Verbindung hinge sonst endlos.
    /// </summary>
    internal static async Task CopyAsync(Stream source, Stream target, TimeSpan idle, Action<byte[], int> onBlock, CancellationToken ct)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(ct);
        var buffer = new byte[81920];
        while (true)
        {
            stop.CancelAfter(idle);
            int read = await source.ReadAsync(buffer, stop.Token);
            if (read == 0)
                return;
            stop.CancelAfter(Timeout.InfiniteTimeSpan); // Schreiben und Melden zählen nicht als Stillstand
            await target.WriteAsync(buffer.AsMemory(0, read), ct);
            onBlock(buffer, read);
        }
    }

    /// <summary>
    /// Installer herunterladen (in den Temp-Ordner) und prüfen. Liefert den Pfad oder null (Fehler – Grund im Protokoll).
    /// <paramref name="progress"/>: Prozent 0–100.
    /// </summary>
    public static async Task<string?> DownloadAsync(Installer setup, IProgress<int>? progress, CancellationToken ct)
    {
        string folder = Path.Combine(Path.GetTempPath(), "SKZ-Connect-Update");
        string path = Path.Combine(folder, Path.GetFileName(setup.Name));
        try
        {
            Directory.CreateDirectory(folder);
            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("SKZ-Connect", Current.ToString()));
            using var response = await http.GetAsync(setup.Url, HttpCompletionOption.ResponseHeadersRead, ct);
            if (!response.IsSuccessStatusCode || response.RequestMessage?.RequestUri is not { } final || !IsGitHub(final.ToString()))
            {
                Log.Warn($"Update: Download abgelehnt ({(int)response.StatusCode}, {response.RequestMessage?.RequestUri?.Host})");
                return null;
            }
            long total = response.Content.Headers.ContentLength ?? setup.Size;
            using var sha = System.Security.Cryptography.SHA256.Create();
            await using (var source = await response.Content.ReadAsStreamAsync(ct))
            await using (var file = File.Create(path))
            {
                long done = 0;
                await CopyAsync(source, file, IdleTimeout, (buffer, read) =>
                {
                    sha.TransformBlock(buffer, 0, read, null, 0);
                    done += read;
                    if (total > 0)
                        progress?.Report((int)(done * 100 / total));
                }, ct);
                sha.TransformFinalBlock([], 0, 0);
                if (setup.Size > 0 && done != setup.Size)
                {
                    Log.Warn($"Update: Größe stimmt nicht ({done} statt {setup.Size} Byte)");
                    file.Close();
                    File.Delete(path);
                    return null;
                }
            }
            string hash = Convert.ToHexString(sha.Hash!);
            if (setup.Sha256 is { } expected && !hash.Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                Log.Warn($"Update: Prüfsumme stimmt nicht – Datei verworfen");
                File.Delete(path);
                return null;
            }
            Log.Info($"Update: {setup.Name} heruntergeladen (SHA-256 {hash}{(setup.Sha256 is null ? ", ohne Vergleichswert" : ", geprüft")})");
            return path;
        }
        catch (Exception e) when (e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Update: Download fehlgeschlagen: {Log.Reason(e)}");
            try { File.Delete(path); } catch (Exception) { /* bleibt im Temp-Ordner */ }
            return null;
        }
    }

    /// <summary>Eigene Version (aus dem Build, z. B. 1.0.42) – bei einer Vorabversion ohne den Zusatz „-ci.7“.</summary>
    public static Version Current => Own.Version;

    /// <summary>Angezeigte Version: „1.0.42“, bei einem CI-Build ohne Tag „1.0.42-ci.7“.</summary>
    public static string Label => Own.Label;

    private static readonly BuildVersion Own = ParseBuild(
        Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion,
        Assembly.GetExecutingAssembly().GetName().Version);

    /// <summary>Version aus dem Build. <see cref="Prerelease"/>: CI-Build ohne Tag („1.0.42-ci.7“, Vorabversion des
    /// nächsten Releases 1.0.42) – das Release mit derselben Nummer gilt dann als neuer.</summary>
    internal readonly record struct BuildVersion(Version Version, bool Prerelease, string Label);

    /// <summary>„1.0.42-ci.7+3f2a…“ (InformationalVersion) → 1.0.42, Vorabversion, „1.0.42-ci.7“. Unlesbar → <paramref name="fallback"/>.</summary>
    internal static BuildVersion ParseBuild(string? informational, Version? fallback)
    {
        string text = informational?.Split('+')[0].Trim() ?? "";
        int dash = text.IndexOf('-');
        if (Version.TryParse(dash < 0 ? text : text[..dash], out var v))
            return new BuildVersion(v, dash >= 0, text);
        var f = fallback ?? new Version(1, 0, 0);
        return new BuildVersion(f, false, f.ToString(3));
    }

    /// <summary>Ist das Release neuer als die eigene Version? 1.2 und 1.2.0 gelten als gleich; eine Vorabversion
    /// (1.2.3-ci.7) ist älter als das Release 1.2.3.</summary>
    internal static bool IsNewer(Version release, Version current, bool currentIsPrerelease)
    {
        var r = Normalize(release);
        var c = Normalize(current);
        return r > c || currentIsPrerelease && r == c;
    }

    /// <summary>Ergebnis der Suche: <see cref="Reached"/> = GitHub hat geantwortet (sonst später erneut versuchen),
    /// <see cref="Update"/> = neuere Version oder null.</summary>
    public readonly record struct Result(bool Reached, Update? Update);

    /// <summary>Pause vor dem nächsten Versuch, wenn GitHub nicht erreichbar war (etwa WLAN beim Autostart noch nicht
    /// verbunden): 1, 2, 4 … Minuten, höchstens eine Stunde.</summary>
    internal static TimeSpan RetryDelay(int failures) => TimeSpan.FromMinutes(Math.Min(60, 1 << Math.Clamp(failures - 1, 0, 6)));

    /// <summary>Neuestes Release mit einem Paket für diese Variante. Releases ohne passendes Paket (Windows-Build
    /// gescheitert oder noch nicht fertig), Entwürfe und Vorabversionen zählen nicht.</summary>
    internal static Update? FindBest(JsonElement releases, bool portable)
    {
        Update? best = null;
        foreach (var release in releases.EnumerateArray())
        {
            if (release.TryGetProperty("draft", out var draft) && draft.GetBoolean()
                || release.TryGetProperty("prerelease", out var pre) && pre.GetBoolean())
                continue;
            var tag = release.GetProperty("tag_name").GetString();
            if (tag is null || !tag.StartsWith(TagPrefix, StringComparison.OrdinalIgnoreCase)
                || !Version.TryParse(tag[TagPrefix.Length..], out var version))
                continue;
            if ((best is null || version > best.Version) && FindInstaller(release, portable) is { } setup)
                best = new Update(version, release.GetProperty("html_url").GetString() ?? "", setup);
        }
        return best;
    }

    public static async Task<Result> FindAsync(CancellationToken ct)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("SKZ-Connect", Current.ToString()));
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            using var response = await http.GetAsync(Releases, ct);
            if (!response.IsSuccessStatusCode)
                return default;
            using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var best = FindBest(doc.RootElement, Paths.IsPortable);
            return new Result(true, best is not null && IsNewer(best.Version, Current, Own.Prerelease) ? best : null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException
                                      or KeyNotFoundException)
        {
            Log.Info($"Update-Prüfung nicht möglich: {Log.Reason(e)}");
            return default;
        }
    }

    /// <summary>1.2 und 1.2.0 gelten als gleich.</summary>
    private static Version Normalize(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));
}
