using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Evdev;

/// <summary>Sucht unter <c>/dev/input</c> nach Controllern. Schon bekannte Geräte werden nicht erneut geöffnet.</summary>
internal sealed class EvdevScanner
{
    private readonly Dictionary<string, (DateTime Created, EvdevInfo Info)> _seen = [];

    public List<EvdevController> Scan()
    {
        var present = new HashSet<string>();
        try
        {
            foreach (string path in Directory.EnumerateFiles("/dev/input", "event*"))
            {
                present.Add(path);
                var created = File.GetLastWriteTimeUtc(path); // neues Gerät unter alter Nummer
                if (_seen.TryGetValue(path, out var known) && known.Created == created)
                    continue;
                _seen.Remove(path);
                try
                {
                    string parent = ParentOf(path);
                    using var file = EvdevFile.Open(path);
                    _seen[path] = (created, file.Describe(parent, HidUniq(parent)));
                }
                catch (IOException)
                {
                    // Rechte noch nicht gesetzt (udev) oder schon wieder weg – nächster Suchlauf
                }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return []; // kein /dev/input
        }
        foreach (string gone in _seen.Keys.Where(k => !present.Contains(k)).ToList())
            _seen.Remove(gone);
        return EvdevControllers.Find(_seen.Values.Select(v => v.Info));
    }

    /// <summary>
    /// Gerät in /sys, zu dem der Eingang gehört – alle Eingänge eines Controllers haben dasselbe. Virtuelle (uinput) haben
    /// keines darüber; dann der Eingang selbst.
    /// </summary>
    private static string ParentOf(string path)
    {
        string input = $"/sys/class/input/{Path.GetFileName(path)}/device";
        return RealPath($"{input}/device") ?? RealPath(input) ?? "";
    }

    /// <summary>Verknüpfungen in jedem Teil des Pfads auflösen; null, wenn es ihn nicht gibt.</summary>
    private static string? RealPath(string path) => RealPath(path, p =>
    {
        var info = new DirectoryInfo(p);
        return (info.Exists, info.LinkTarget);
    });

    /// <param name="path">Absoluter Pfad mit „/“.</param>
    /// <param name="lookup">Gibt es den Pfad, und wohin zeigt er, wenn er eine Verknüpfung ist?</param>
    internal static string? RealPath(string path, Func<string, (bool Exists, string? Target)> lookup)
    {
        string result = "/";
        var rest = new Stack<string>(path.Split('/', StringSplitOptions.RemoveEmptyEntries).Reverse());
        for (int links = 0; rest.Count > 0;)
        {
            string part = rest.Pop();
            if (part == ".")
                continue;
            if (part == "..")
            {
                result = result[..Math.Max(1, result.LastIndexOf('/'))];
                continue;
            }
            string next = result == "/" ? "/" + part : $"{result}/{part}";
            var (exists, link) = lookup(next);
            if (link is { } target)
            {
                if (++links > 32)
                    return null;
                if (target.StartsWith('/'))
                    result = "/";
                foreach (string p in target.Split('/', StringSplitOptions.RemoveEmptyEntries).Reverse())
                    rest.Push(p);
                continue;
            }
            if (!exists)
                return null;
            result = next;
        }
        return result;
    }

    /// <summary>Bluetooth-Adresse aus der HID-Beschreibung – hid-wiimote gibt sie am Eingabegerät nicht an.</summary>
    private static string? HidUniq(string parent)
    {
        try
        {
            string file = Path.Combine(parent, "uevent");
            return parent.Length > 0 && File.Exists(file)
                ? File.ReadLines(file).FirstOrDefault(l => l.StartsWith("HID_UNIQ=", StringComparison.Ordinal))?["HID_UNIQ=".Length..] : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }
}
