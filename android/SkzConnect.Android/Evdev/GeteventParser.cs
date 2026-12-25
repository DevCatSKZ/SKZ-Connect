using System.Globalization;
using System.Text.RegularExpressions;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Evdev;

/// <summary>Ein Eingabegerät aus der Liste von <c>getevent -i</c>, dazu die gerade gedrückten Tasten.</summary>
public sealed record GeteventDevice(EvdevInfo Info, IReadOnlySet<int> Pressed);

/// <summary>
/// Liest die Geräteliste des Android-Befehls <c>getevent -i</c> (system/core/toolbox/getevent.c) – ohne
/// Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).
/// </summary>
public static partial class GeteventParser
{
    private const int EvKey = 1, EvAbs = 3, EvForceFeedback = 0x15, FfRumble = 0x50;

    private sealed class Draft(string path)
    {
        public string Path { get; } = path;
        public string Name = "", Phys = "", Uniq = "";
        public ushort Bus, Vendor, Product, Version;
        public readonly HashSet<int> Keys = [], Pressed = [];
        public readonly Dictionary<int, EvdevAxis> Axes = [];
        public bool Rumble;

        public GeteventDevice Build() => new(new EvdevInfo
        {
            Path = Path, Name = Name, Phys = Phys, Uniq = Uniq, Bus = Bus, Vendor = Vendor, Product = Product, Version = Version,
            Keys = Keys, Axes = Axes, Rumble = Rumble,
        }, Pressed);
    }

    public static List<GeteventDevice> Parse(string text)
    {
        var result = new List<GeteventDevice>();
        Draft? device = null;
        int type = -1; // Ereignisart, deren Nummern gerade aufgezählt werden
        foreach (string raw in text.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (AddDevice().Match(line) is { Success: true } add)
            {
                Finish();
                device = new Draft(add.Groups[1].Value);
                continue;
            }
            if (device is null)
                continue;
            if (EventType().Match(line) is { Success: true } start)
            {
                type = int.Parse(start.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                Codes(device, type, start.Groups[2].Value);
            }
            else if (type >= 0 && line.StartsWith("          ", StringComparison.Ordinal))
            {
                Codes(device, type, line); // Fortsetzung der Aufzählung
            }
            else
            {
                type = -1;
                Property(device, line);
            }
        }
        Finish();
        return result;

        void Finish()
        {
            if (device is not null)
                result.Add(device.Build());
            (device, type) = (null, -1);
        }
    }

    private static void Property(Draft device, string line)
    {
        var m = NamedValue().Match(line);
        if (!m.Success)
            return;
        string value = m.Groups[2].Value.Trim();
        string text = value is ['"', .., '"'] ? value[1..^1] : "";
        ushort.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort number);
        switch (m.Groups[1].Value)
        {
            case "bus": device.Bus = number; break;
            case "vendor": device.Vendor = number; break;
            case "product": device.Product = number; break;
            case "version" when !value.Contains('.'): device.Version = number; break; // die zweite Zeile ist die Treiberversion
            case "name": device.Name = text; break;
            case "location": device.Phys = text; break;
            case "id": device.Uniq = text; break;
        }
    }

    private static void Codes(Draft device, int type, string text)
    {
        switch (type)
        {
            case EvKey:
                foreach (Match m in Code().Matches(text))
                {
                    int code = Hex(m.Groups[1].Value);
                    device.Keys.Add(code);
                    if (m.Groups[2].Length > 0)
                        device.Pressed.Add(code);
                }
                break;
            case EvAbs when Axis().Match(text) is { Success: true } a:
                int Int(int group) => int.TryParse(a.Groups[group].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v) ? v : 0;
                device.Axes[Hex(a.Groups[1].Value)] = new EvdevAxis(Int(3), Int(4), Int(2), Int(5));
                break;
            case EvForceFeedback:
                device.Rumble |= Code().Matches(text).Any(m => Hex(m.Groups[1].Value) == FfRumble);
                break;
        }
    }

    private static int Hex(string text) => int.Parse(text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    [GeneratedRegex(@"^add device \d+: (/\S+)")]
    private static partial Regex AddDevice();

    [GeneratedRegex(@"^\s+\S+\s*\(([0-9a-fA-F]{4})\):(.*)$")]
    private static partial Regex EventType();

    [GeneratedRegex(@"^\s+(bus|vendor|product|version|name|location|id):?\s+(.*)$")]
    private static partial Regex NamedValue();

    [GeneratedRegex(@"\b([0-9a-fA-F]{4})\b(\*?)")]
    private static partial Regex Code();

    [GeneratedRegex(@"\b([0-9a-fA-F]{4})\*?\s*: value (-?\d+), min (-?\d+), max (-?\d+), fuzz -?\d+, flat -?\d+(?:, resolution (-?\d+))?")]
    private static partial Regex Axis();
}
