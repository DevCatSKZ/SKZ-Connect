using System.Text;

namespace Switch2Pro.Protocol;

/// <summary>
/// Mitschnitt der Eingabeberichte eines Controllers: je Tastenwechsel der rohe Bericht samt erkannter Tasten (und der
/// Bericht davor, weil die Wii-Fernbedienung Daten abwechselnd schickt). „Diagnose exportieren“ legt ihn bei; als Datei
/// in tests/Switch2Pro.Protocol.Tests/Fixtures/Mitschnitte wird daraus ein Test mit echten Daten.
/// Eingabeberichte enthalten keine Adressen, Seriennummern oder Schlüssel – andere Berichte gehören nicht hierher.
/// </summary>
public sealed class ReportTrace
{
    /// <summary>So viele Tastenwechsel werden behalten (die letzten).</summary>
    public const int MaxChanges = 200;
    /// <summary>Format der Berichte (hinter der Report-ID beginnend, wo der Parser es so erwartet).</summary>
    public const string Switch2 = "Switch2", Switch1Full = "Switch1", WiredPad = "WiredPad", WiredPadC = "WiredPadC", Wii = "Wii",
        DualSense = "DualSense", DualSenseBluetooth = "DualSenseBT", DualShock4 = "DualShock4", DualShock4Bluetooth = "DualShock4BT";

    private const string Context = "-", Comment = "#";

    private readonly record struct Entry(ControllerKind Kind, string Format, WiiExtension Extension, byte[] Report, ProButtons Buttons);

    private readonly object _gate = new();
    private readonly Queue<(Entry? Before, Entry Change)> _changes = new();
    private byte[] _last = [];
    private int _lastLength;
    private (ControllerKind Kind, string Format, WiiExtension Extension, ProButtons Buttons)? _lastInfo;

    /// <summary>Erfolgreich gelesenen Bericht melden. Legt nur bei einem Tastenwechsel etwas an.</summary>
    public void Add(ControllerKind kind, string format, ReadOnlySpan<byte> report, ProButtons buttons, WiiExtension extension = default)
    {
        lock (_gate)
        {
            if (_lastInfo?.Buttons != buttons)
            {
                Entry? before = _lastInfo is { } l ? new(l.Kind, l.Format, l.Extension, _last.AsSpan(0, _lastLength).ToArray(), l.Buttons) : null;
                _changes.Enqueue((before, new(kind, format, extension, report.ToArray(), buttons)));
                if (_changes.Count > MaxChanges)
                    _changes.Dequeue();
            }
            if (_last.Length < report.Length)
                _last = new byte[report.Length];
            report.CopyTo(_last);
            _lastLength = report.Length;
            _lastInfo = (kind, format, extension, buttons);
        }
    }

    /// <summary>Mitschnitt als Text: je Zeile Controller, Format, Tasten („-“: Bericht davor, wird nicht verglichen) und Bericht.</summary>
    public string Export()
    {
        var sb = new StringBuilder();
        sb.AppendLine("# SKZ Connect: Eingabeberichte je Tastenwechsel (Controller, Format, erkannte Tasten, Bericht)");
        lock (_gate)
        {
            foreach (var (before, change) in _changes)
            {
                if (before is { } b)
                    Line(b, Context);
                Line(change, change.Buttons.ToString().Replace(", ", "+"));
            }
        }
        return sb.ToString();

        void Line(in Entry e, string buttons) =>
            sb.AppendLine($"{e.Kind} {e.Format}{(e.Format == Wii ? ":" + e.Extension : "")} {buttons} {Convert.ToHexString(e.Report)}");
    }

    /// <summary>Mitschnitt noch einmal lesen; Ergebnis: Zeilen, bei denen andere Tasten herauskommen, und Zahl der verglichenen.</summary>
    public static (int Compared, List<string> Differences) Replay(string text)
    {
        int compared = 0, number = 0;
        var differences = new List<string>();
        var wii = new WiiParser();
        foreach (string raw in text.Split('\n'))
        {
            number++;
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith(Comment, StringComparison.Ordinal))
                continue;
            string[] parts = line.Split(' ');
            if (parts.Length != 4 || !Enum.TryParse(parts[0], out ControllerKind kind))
                throw new FormatException($"Zeile {number}: Controller, Format, Tasten und Bericht erwartet");
            var read = Read(kind, parts[1], Convert.FromHexString(parts[3]), wii);
            if (parts[2] == Context)
                continue;
            compared++;
            if (!Enum.TryParse(parts[2].Replace('+', ','), out ProButtons expected))
                throw new FormatException($"Zeile {number}: unbekannte Taste in „{parts[2]}“");
            if (read != expected)
                differences.Add($"Zeile {number}: erwartet {expected}, gelesen {(read is { } b ? b.ToString() : "nichts")}");
        }
        return (compared, differences);
    }

    private static ProButtons? Read(ControllerKind kind, string format, byte[] report, WiiParser wii)
    {
        ControllerState state;
        bool ok;
        if (format.StartsWith(Wii + ":", StringComparison.Ordinal))
            ok = wii.TryParse(report, Enum.Parse<WiiExtension>(format[(Wii.Length + 1)..]), -1, out state);
        else
            ok = format switch
            {
                Switch2 => InputReports.TryParseReport05(report, out state, kind),
                Switch1Full => Switch1.TryParseFull(report, kind, new ImuCalibration(), out state),
                WiredPad or WiredPadC => WiredSwitchPad.TryParse(report, out state, format == WiredPadC),
                DualSense or DualSenseBluetooth => PlayStationPad.TryParseDualSense(report, out state, format == DualSenseBluetooth),
                DualShock4 or DualShock4Bluetooth => PlayStationPad.TryParseDualShock4(report, out state, format == DualShock4Bluetooth),
                _ => throw new FormatException($"Unbekanntes Format „{format}“"),
            };
        return ok ? state.Buttons : null;
    }
}
