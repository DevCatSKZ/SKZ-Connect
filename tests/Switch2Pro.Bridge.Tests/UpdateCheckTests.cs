using System.Reflection;
using System.Text.Json;
using System.Xml.Linq;

namespace Switch2Pro.Bridge.Tests;

/// <summary>Versionen der Update-Prüfung: CI-Builds ohne Tag („1.0.22-ci.7“) sind Vorabversionen des nächsten Releases
/// und dürfen nie neuer aussehen als dieses Release.</summary>
public sealed class UpdateCheckTests
{
    private static readonly Version Fallback = new(9, 8, 7, 6);

    [Theory]
    [InlineData("1.0.22", "1.0.22", false, "1.0.22")]
    [InlineData("1.0.22+3f2a9c1", "1.0.22", false, "1.0.22")]
    [InlineData("1.0.22-ci.57", "1.0.22", true, "1.0.22-ci.57")]
    [InlineData("1.0.22-ci.57+3f2a9c1d", "1.0.22", true, "1.0.22-ci.57")]
    [InlineData(" 1.0.22-beta.1 ", "1.0.22", true, "1.0.22-beta.1")]
    public void ParseBuild_LiestZahlVorabversionUndAnzeige(string informational, string version, bool prerelease, string label)
    {
        var build = UpdateCheck.ParseBuild(informational, Fallback);
        Assert.Equal(Version.Parse(version), build.Version);
        Assert.Equal(prerelease, build.Prerelease);
        Assert.Equal(label, build.Label);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ci-build")]
    public void ParseBuild_UnlesbarNimmtAssemblyVersion(string? informational)
    {
        var build = UpdateCheck.ParseBuild(informational, Fallback);
        Assert.Equal(Fallback, build.Version);
        Assert.False(build.Prerelease);
        Assert.Equal("9.8.7", build.Label);
    }

    [Theory]
    // Vorabversion 1.0.22-ci.N: das Release 1.0.22 ist neuer, 1.0.21 nicht.
    [InlineData("1.0.22", "1.0.22", true, true)]
    [InlineData("1.0.22.0", "1.0.22", true, true)]
    [InlineData("1.0.23", "1.0.22", true, true)]
    [InlineData("1.0.21", "1.0.22", true, false)]
    // Release-Build: nur höhere Versionen; 1.2 und 1.2.0 gelten als gleich.
    [InlineData("1.0.22", "1.0.22", false, false)]
    [InlineData("1.0.22.0", "1.0.22", false, false)]
    [InlineData("1.0", "1.0.0", false, false)]
    [InlineData("1.0.23", "1.0.22", false, true)]
    [InlineData("1.1", "1.0.99", false, true)]
    [InlineData("1.0.21", "1.0.22", false, false)]
    public void IsNewer_VorabversionAelterAlsGleichnamigesRelease(string release, string current, bool prerelease, bool expected)
        => Assert.Equal(expected, UpdateCheck.IsNewer(Version.Parse(release), Version.Parse(current), prerelease));

    private static string Release(string version, params string[] files) =>
        $$"""{"tag_name":"v{{version}}","html_url":"https://github.com/x/{{version}}","draft":false,"prerelease":false,"assets":[{{string.Join(',',
            files.Select(f => $$"""{"name":"{{f}}","size":1,"browser_download_url":"https://github.com/x/{{f}}","digest":null}"""))}}]}""";

    /// <summary>Ein Release ohne Windows-Paket (Build gescheitert oder noch nicht fertig) ist kein Update.</summary>
    [Theory]
    [InlineData(false, "1.0.31", "SKZ-Connect-Setup-1.0.31.exe")]
    [InlineData(true, "1.0.30", "SKZ-Connect-Portable-1.0.30.zip")]
    public void FindBest_UeberspringtReleasesOhnePassendesPaket(bool portable, string version, string file)
    {
        using var doc = JsonDocument.Parse("[" + string.Join(',',
            Release("1.0.32", "SKZ-Connect-Kodi-LibreELEC-0.4.13-alle-Geraete.zip"),
            Release("1.0.31", "SKZ-Connect-Setup-1.0.31.exe"),
            Release("1.0.30", "SKZ-Connect-Setup-1.0.30.exe", "SKZ-Connect-Portable-1.0.30.zip")) + "]");
        var best = UpdateCheck.FindBest(doc.RootElement, portable);
        Assert.Equal(Version.Parse(version), best?.Version);
        Assert.Equal(file, best?.Setup?.Name);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(4, 8)]
    [InlineData(7, 60)]
    [InlineData(5000, 60)]
    public void RetryDelay_WaechstBisEineStunde(int failures, int minutes) =>
        Assert.Equal(TimeSpan.FromMinutes(minutes), UpdateCheck.RetryDelay(failures));

    [Fact]
    public async Task CopyAsync_KopiertAlles()
    {
        byte[] data = [.. Enumerable.Range(0, 200_000).Select(i => (byte)i)];
        using var target = new MemoryStream();
        long reported = 0;
        await UpdateCheck.CopyAsync(new MemoryStream(data), target, TimeSpan.FromSeconds(30), (_, n) => reported += n, CancellationToken.None);
        Assert.Equal(data, target.ToArray());
        Assert.Equal(data.Length, reported);
    }

    /// <summary>Bleibt die Verbindung mitten im Download stehen, endet er, statt endlos zu warten.</summary>
    [Fact]
    public async Task CopyAsync_BrichtBeiStillstandAb()
    {
        var pipe = new System.IO.Pipelines.Pipe();
        await pipe.Writer.WriteAsync(new byte[] { 1, 2, 3 });
        using var target = new MemoryStream();
        var copy = UpdateCheck.CopyAsync(pipe.Reader.AsStream(), target, TimeSpan.FromMilliseconds(200), (_, _) => { }, CancellationToken.None);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => copy.WaitAsync(TimeSpan.FromSeconds(20)));
        Assert.Equal(3, target.Length);
    }

    [Fact]
    public void EigeneVersion_IstDieAusSwitch2ProBridgeCsproj()
    {
        // Die Zahl kommt aus der Projektdatei (der Build-Workflow hängt höchstens „-ci.N“ an), die Anzeige ohne „+Commit“.
        var csproj = XDocument.Load(Path.Combine(Repo.Root(), "src", "Switch2Pro.Bridge", "Switch2Pro.Bridge.csproj"));
        string version = csproj.Descendants("Version").Single().Value;
        string? informational = typeof(UpdateCheck).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Assert.NotNull(informational);
        Assert.Equal(Version.Parse(version), UpdateCheck.Current);
        Assert.Equal(informational!.Split('+')[0], UpdateCheck.Label);
        Assert.StartsWith(version, UpdateCheck.Label, StringComparison.Ordinal);
    }
}
