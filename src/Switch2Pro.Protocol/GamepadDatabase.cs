using System.Globalization;

namespace Switch2Pro.Protocol;

public enum GamepadPlatform
{
    Windows,
    Linux,
}

/// <summary>Gerätekennung, unter der die Datenbank ein Gamepad führt. Unter Windows sind Anschluss und Version immer 3 und 0.</summary>
public readonly record struct GamepadId(ushort Bus, ushort Vendor, ushort Product, ushort Version);

/// <summary>
/// Bekannte Gamepads aus der SDL_GameControllerDB (mitgelieferte Datei <c>gamecontrollerdb.txt</c>, zlib-Lizenz):
/// 8BitDo, Google Stadia, Logitech und viele andere. Tasten sind nach ihrer Lage zugeordnet, nicht nach der Beschriftung.
/// </summary>
public static class GamepadDatabase
{
    private static readonly Lazy<Dictionary<(GamepadPlatform, ushort, ushort), List<(GamepadId Id, string Line)>>> Entries = new(Load);

    /// <summary>
    /// Zuordnung für ein Gerät: genaue Kennung, sonst gleicher Anschluss, sonst irgendein Eintrag dieses Modells.
    /// <paramref name="accept"/> prüft, ob die Zuordnung zum Gerät passt (hat es so viele Tasten und Achsen?).
    /// null = nicht bekannt.
    /// </summary>
    public static GamepadMapping? Find(GamepadPlatform platform, GamepadId id, Func<GamepadMapping, bool>? accept = null)
    {
        if (!Entries.Value.TryGetValue((platform, id.Vendor, id.Product), out var candidates))
            return null;
        foreach (var (_, line) in candidates.OrderBy(c => c.Id == id ? 0 : c.Id.Bus == id.Bus ? 1 : 2))
            if (Parse(line) is { } mapping && accept?.Invoke(mapping) != false)
                return mapping;
        return null;
    }

    public static bool Knows(GamepadPlatform platform, ushort vendor, ushort product) =>
        Entries.Value.ContainsKey((platform, vendor, product));

    public static int Count => Entries.Value.Values.Sum(l => l.Count);

    /// <summary>Alle Zeilen (für Tests der mitgelieferten Datei).</summary>
    internal static IEnumerable<string> Lines => Entries.Value.Values.SelectMany(l => l.Select(e => e.Line));

    private static Dictionary<(GamepadPlatform, ushort, ushort), List<(GamepadId, string)>> Load()
    {
        var entries = new Dictionary<(GamepadPlatform, ushort, ushort), List<(GamepadId, string)>>();
        using var stream = typeof(GamepadDatabase).Assembly.GetManifestResourceStream("gamecontrollerdb.txt")
            ?? throw new InvalidOperationException("gamecontrollerdb.txt fehlt im Programm");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#') || !TryReadId(line, out var id) || UsesLabels(line))
                continue;
            GamepadPlatform platform;
            if (line.Contains("platform:Windows", StringComparison.Ordinal))
                platform = GamepadPlatform.Windows;
            else if (line.Contains("platform:Linux", StringComparison.Ordinal))
                platform = GamepadPlatform.Linux;
            else
                continue;
            var key = (platform, id.Vendor, id.Product);
            if (!entries.TryGetValue(key, out var list))
                entries[key] = list = [];
            list.Add((id, line));
        }
        return entries;
    }

    /// <summary>Zeile, die nur gilt, wenn nach Beschriftung statt nach Lage zugeordnet wird – die nehmen wir nie.</summary>
    private static bool UsesLabels(string line) =>
        line.Contains("hint:SDL_GAMECONTROLLER_USE_BUTTON_LABELS", StringComparison.Ordinal);

    /// <summary>
    /// SDL-Kennung (32 Hexziffern, Little Endian): Anschluss, Prüfsumme, Hersteller, 0, Produkt, 0, Version, Treiber.
    /// Kennungen ohne Hersteller/Produkt (Name statt Nummern) liefern false.
    /// </summary>
    internal static bool TryReadId(ReadOnlySpan<char> line, out GamepadId id)
    {
        id = default;
        if (line.Length < 33 || line[32] != ',')
            return false;
        if (!Word(line, 0, out ushort bus) || !Word(line, 8, out ushort vendor) || !Word(line, 12, out ushort zero1)
            || !Word(line, 16, out ushort product) || !Word(line, 20, out ushort zero2) || !Word(line, 24, out ushort version)
            || zero1 != 0 || zero2 != 0 || vendor == 0)
            return false;
        id = new GamepadId(bus, vendor, product, version);
        return true;

        static bool Word(ReadOnlySpan<char> s, int at, out ushort value)
        {
            value = 0;
            if (!byte.TryParse(s.Slice(at, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte low)
                || !byte.TryParse(s.Slice(at + 2, 2), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out byte high))
                return false;
            value = (ushort)(low | high << 8);
            return true;
        }
    }

    /// <summary>Eine Zeile der Datenbank lesen; null, wenn sie keine brauchbare Zuordnung enthält.</summary>
    public static GamepadMapping? Parse(string line)
    {
        string[] parts = line.Split(',', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 3)
            return null;
        var bindings = new List<PadBinding>();
        foreach (string part in parts.AsSpan(2))
        {
            int colon = part.IndexOf(':');
            if (colon <= 0)
                continue;
            int half = part[0] == '+' ? 1 : part[0] == '-' ? -1 : 0; // „-rightx:b8“: Taste lenkt den Stick aus
            if (Element(part[(half == 0 ? 0 : 1)..colon]) is { } element && PadSource.TryParse(part.AsSpan(colon + 1), out var source))
                bindings.Add(new PadBinding(element, source, half));
        }
        return bindings.Count == 0 ? null : new GamepadMapping(parts[1].Trim(), bindings);
    }

    private static PadElement? Element(string name) => name switch
    {
        "a" => PadElement.A,
        "b" => PadElement.B,
        "x" => PadElement.X,
        "y" => PadElement.Y,
        "back" => PadElement.Back,
        "guide" => PadElement.Guide,
        "start" => PadElement.Start,
        "leftstick" => PadElement.LeftStick,
        "rightstick" => PadElement.RightStick,
        "leftshoulder" => PadElement.LeftShoulder,
        "rightshoulder" => PadElement.RightShoulder,
        "dpup" => PadElement.DpUp,
        "dpdown" => PadElement.DpDown,
        "dpleft" => PadElement.DpLeft,
        "dpright" => PadElement.DpRight,
        "misc1" => PadElement.Misc1,
        "touchpad" => PadElement.Touchpad,
        "paddle1" => PadElement.Paddle1,
        "paddle2" => PadElement.Paddle2,
        "paddle3" => PadElement.Paddle3,
        "paddle4" => PadElement.Paddle4,
        "leftx" => PadElement.LeftX,
        "lefty" => PadElement.LeftY,
        "rightx" => PadElement.RightX,
        "righty" => PadElement.RightY,
        "lefttrigger" => PadElement.LeftTrigger,
        "righttrigger" => PadElement.RightTrigger,
        _ => null, // misc2 … – kein Gegenstück
    };
}
