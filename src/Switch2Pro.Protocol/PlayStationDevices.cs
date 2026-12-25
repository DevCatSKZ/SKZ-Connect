// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

using System.Buffers.Binary;
using System.Globalization;

namespace Switch2Pro.Protocol;

/// <summary>Ein bekannter PlayStation-Controller (USB-Hersteller, -Produkt, Berichtsformat, Name).</summary>
/// <param name="Name">Name für die Anzeige, wenn das Gerät selbst keinen meldet; null = Name der Controller-Art.</param>
public sealed record PlayStationModel(ushort Vendor, ushort Product, ControllerKind Kind, string? Name = null)
{
    /// <summary>Gerät eines anderen Herstellers (HORI, Razer, Nacon …) statt von Sony.</summary>
    public bool Licensed => Vendor != PlayStationPad.VendorId;
}

/// <summary>
/// PlayStation-Controller von Sony und anderen Herstellern. Fremde Modelle stehen einzeln in der Liste (nach SDL,
/// controller_list.h): Abfragen auf Verdacht könnten andere HID-Geräte stören. Modelle, die sich am PC als
/// Xbox-Controller melden, laufen über XInput und fehlen hier.
/// </summary>
public static class PlayStationDevices
{
    private const ControllerKind Ps4 = ControllerKind.DualShock4, Ps5 = ControllerKind.DualSense;

    public static readonly IReadOnlyList<PlayStationModel> Known =
    [
        new(0x054C, PlayStationPad.DualShock4Pid, Ps4),
        new(0x054C, PlayStationPad.StrikePadPid, Ps4, "STRIKEPAD PS4"),
        new(0x054C, PlayStationPad.DualShock4V2Pid, Ps4),
        new(0x054C, PlayStationPad.DualShock4DonglePid, Ps4),
        new(0x054C, PlayStationPad.DualSensePid, Ps5),
        new(0x054C, PlayStationPad.DualSenseEdgePid, Ps5, "Sony DualSense Edge"),
        new(0x054C, PlayStationPad.AccessControllerPid, Ps5, "Sony Access Controller"),

        new(0x0079, 0x181B, Ps4, "Venom Arcade Stick"),
        new(0x044F, 0xD00E, Ps4, "Thrustmaster eSwap Pro"),
        new(0x0738, 0x8250, Ps4, "Mad Catz FightPad Pro"),
        new(0x0738, 0x8384, Ps4, "Mad Catz FightStick TE S+"),
        new(0x0738, 0x8480, Ps4, "Mad Catz FightStick TE 2"),
        new(0x0738, 0x8481, Ps4, "Mad Catz FightStick TE 2+"),
        new(0x0C12, 0x0E10, Ps4, "Armor 3 PS4"),
        new(0x0C12, 0x0E13, Ps4, "ZEROPLUS P4"),
        new(0x0C12, 0x0E15, Ps4, "Game:Pad 4"),
        new(0x0C12, 0x0E20, Ps4, "Brook Mars Controller"),
        new(0x0C12, 0x0EF6, Ps4, "Hit Box Arcade Stick"),
        new(0x0C12, 0x1CF6, Ps4, "EMIO PS4 Elite Controller"),
        new(0x0C12, 0x1E10, Ps4, "P4 Wired Gamepad"),
        new(0x0C12, 0x2E18, Ps4, "ZEROPLUS P4"),
        new(0x0E6F, 0x0203, Ps4, "Victrix Pro FS"),
        new(0x0E6F, 0x0207, Ps4, "Victrix Pro FS V2"),
        new(0x0E6F, 0x020A, Ps4, "Victrix Pro FS (PS4)"),
        new(0x0F0D, 0x0055, Ps4, "HORIPAD 4 FPS"),
        new(0x0F0D, 0x005E, Ps4, "HORI Fighting Commander 4"),
        new(0x0F0D, 0x0066, Ps4, "HORIPAD 4 FPS Plus"),
        new(0x0F0D, 0x0084, Ps4, "HORI Fighting Commander PS4"),
        new(0x0F0D, 0x0087, Ps4, "HORI Fighting Stick mini 4"),
        new(0x0F0D, 0x008A, Ps4, "HORI Real Arcade Pro 4"),
        new(0x0F0D, 0x009C, Ps4, "HORI TAC PRO"),
        new(0x0F0D, 0x00A0, Ps4, "HORI TAC 4"),
        new(0x0F0D, 0x00C9, Ps4, "HORI Taiko Controller (PS4)"),
        new(0x0F0D, 0x00EE, Ps4, "HORI Mini Wired Gamepad"),
        new(0x0F0D, 0x011C, Ps4, "HORI Fighting Stick α (PS4)"),
        new(0x0F0D, 0x0123, Ps4, "HORI Wireless Controller Light"), // nur Bluetooth; per USB Xbox-Controller
        new(0x0F0D, 0x0162, Ps4, "HORI Fighting Commander OCTA (PS4)"),
        new(0x11C0, 0x4001, Ps4, "PS4 Fun Controller"),
        new(0x146B, 0x0D01, Ps4, "Nacon Revolution Pro Controller"),
        new(0x146B, 0x0D02, Ps4, "Nacon Revolution Pro Controller 2"),
        new(0x146B, 0x0D08, Ps4, "Nacon Revolution Unlimited"),
        new(0x146B, 0x0D09, Ps4, "Nacon Daija"),
        new(0x146B, 0x0D10, Ps4, "Nacon Revolution Unlimited"),
        new(0x146B, 0x0D13, Ps4, "Nacon Revolution Pro Controller 3"),
        new(0x146B, 0x1103, Ps4, "Nacon Asymmetric Controller"),
        new(0x1532, 0x0401, Ps4, "Razer Panthera"),
        new(0x1532, 0x1000, Ps4, "Razer Raiju"),
        new(0x1532, 0x1004, Ps4, "Razer Raiju Ultimate"),
        new(0x1532, 0x1007, Ps4, "Razer Raiju Tournament Edition"),
        new(0x1532, 0x1008, Ps4, "Razer Panthera Evo"),
        new(0x1532, 0x1009, Ps4, "Razer Raiju Ultimate"),
        new(0x1532, 0x100A, Ps4, "Razer Raiju Tournament Edition"),
        new(0x1532, 0x1100, Ps4, "Razer Raion"),
        new(0x20D6, 0x792A, Ps4, "PowerA Fusion FightPad"),
        new(0x2C22, 0x2000, Ps4, "Qanba Drone"),
        new(0x2C22, 0x2300, Ps4, "Qanba Obsidian"),
        new(0x2C22, 0x2500, Ps4, "Qanba Dragon"),
        new(0x3285, 0x0D16, Ps4, "Nacon Revolution 5 Pro (PS4)"),
        new(0x3285, 0x0D17, Ps4, "Nacon Revolution 5 Pro (PS4)"),
        new(0x7545, 0x0104, Ps4, "Armor 3 / Level Up Cobra"),
        new(0x9886, 0x0025, Ps4, "Astro C40"),

        new(0x0E6F, 0x0209, Ps5, "Victrix Pro FS (PS5)"),
        new(0x0F0D, 0x0163, Ps5, "HORI Fighting Commander OCTA (PS5)"),
        new(0x0F0D, 0x0184, Ps5, "HORI Fighting Stick α (PS5)"),
        new(0x0F0D, 0x01B0, Ps5, "HORI Taiko Controller (PS5)"),
        new(0x1532, 0x100B, Ps5, "Razer Wolverine V2 Pro"),
        new(0x1532, 0x100C, Ps5, "Razer Wolverine V2 Pro"),
        new(0x1532, 0x1012, Ps5, "Razer Kitsune"),
        new(0x1532, 0x1024, Ps5, "Razer Raiju V3 Pro"),
        new(0x1532, 0x1026, Ps5, "Razer Raiju V3 Pro"),
        new(0x3285, 0x0D18, Ps5, "Nacon Revolution 5 Pro (PS5)"),
        new(0x3285, 0x0D19, Ps5, "Nacon Revolution 5 Pro (PS5)"),
        new(0x358A, 0x0104, Ps5, "Backbone One PlayStation Edition"),
    ];

    private static readonly Dictionary<(ushort, ushort), PlayStationModel> ById = Known.ToDictionary(m => (m.Vendor, m.Product));

    public static PlayStationModel? Find(ushort vendor, ushort product) => ById.GetValueOrDefault((vendor, product));

    /// <summary>Modell aus einem HID-Gerätepfad bzw. einer HID-Instanz-ID, sonst null.</summary>
    public static PlayStationModel? FromHidPath(string path) =>
        HidPath.TryParse(path, out var id) ? Find(id.Vendor, id.Product) : null;
}

/// <summary>Hersteller- und Produktkennung aus HID-Gerätepfaden von Windows.</summary>
public readonly record struct HidPath(ushort Vendor, ushort Product, bool Bluetooth)
{
    /// <summary>
    /// USB: …vid_054c&amp;pid_09cc…, Bluetooth: …vid&amp;0002054c_pid&amp;09cc… (vor der Herstellerkennung steht vierstellig,
    /// wer sie vergeben hat), Bluetooth LE: …vid&amp;02054c_pid&amp;0ce6… (davor zweistellig). Es zählt die erste Kennung im Pfad.
    /// </summary>
    public static bool TryParse(string path, out HidPath id)
    {
        id = default;
        for (int at = path.IndexOf("vid", StringComparison.OrdinalIgnoreCase); at >= 0;
             at = path.IndexOf("vid", at + 3, StringComparison.OrdinalIgnoreCase))
        {
            var rest = path.AsSpan(at + 3);
            if (rest.IsEmpty || rest[0] is not ('_' or '&'))
                continue;
            bool bluetooth = rest[0] == '&';
            int vendorAt = !bluetooth ? 1 : rest.Length > 7 && rest[7] == '_' ? 3 : 5;
            var separator = rest.Length >= vendorAt + 13 ? rest.Slice(vendorAt + 4, 5) : default;
            if (!separator.Equals(bluetooth ? "_pid&" : "&pid_", StringComparison.OrdinalIgnoreCase)
                || !Hex(rest.Slice(vendorAt, 4), out ushort vendor) || !Hex(rest.Slice(vendorAt + 9, 4), out ushort product))
                return false;
            id = new HidPath(vendor, product, bluetooth);
            return true;
        }
        return false;

        static bool Hex(ReadOnlySpan<char> text, out ushort value) =>
            ushort.TryParse(text, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out value);
    }
}

/// <summary>
/// Was ein PlayStation-Controller kann und wie seine Berichte zu lesen sind. Sony-Controller können alles; Geräte
/// anderer Hersteller nennen es in Feature-Bericht 0x03, für einige ohne Antwort ist es bekannt (nach SDL).
/// </summary>
public sealed record PlayStationFeatures
{
    /// <summary>Feature-Bericht mit den Fähigkeiten (nur Geräte anderer Hersteller).</summary>
    public const byte ReportId = 0x03;

    public static PlayStationFeatures Sony { get; } = new()
    {
        Motion = true, Touchpad = true, Rumble = true, Lightbar = true, PlayerLeds = true, Battery = true,
    };

    public bool Licensed { get; init; }
    public bool Motion { get; init; }
    public bool Touchpad { get; init; }
    public bool Rumble { get; init; }
    public bool Lightbar { get; init; }
    public bool PlayerLeds { get; init; }
    public bool Battery { get; init; }
    /// <summary>Gyro-Rohwert → °/s mal 16 (Sony: 16 Schritte je °/s, also 1).</summary>
    public float GyroScale { get; init; } = 1f;
    /// <summary>Beschleunigungs-Rohwert → 4096 je g (Sony: 8192 je g, also 0,5).</summary>
    public float AccelScale { get; init; } = 0.5f;
    /// <summary>Nie Ausgabeberichte senden: Das Gerät hängt sich daran auf.</summary>
    public bool NoOutput { get; init; }

    /// <summary>Gibt es etwas zu senden (Vibration, Licht)?</summary>
    public bool HasOutput => !NoOutput && (Rumble || Lightbar || PlayerLeds);

    /// <summary>Fähigkeiten eines Modells. <paramref name="report"/>: Feature-Bericht 0x03 (leer = keine Antwort).</summary>
    public static PlayStationFeatures For(PlayStationModel model, ReadOnlySpan<byte> report)
    {
        if (!model.Licensed)
            return model.Product == PlayStationPad.StrikePadPid ? Sony with { GyroScale = 2f, AccelScale = -1f } : Sony;

        bool ps5 = model.Kind == ControllerKind.DualSense;
        var features = new PlayStationFeatures { Licensed = true };
        if (report.Length >= 21 && report[0] == ReportId && report[2] == (ps5 ? 0x28 : 0x27))
        {
            byte flags = report[4];
            features = features with
            {
                Motion = (flags & 0x02) != 0,
                Lightbar = (flags & 0x04) != 0,
                Rumble = (flags & 0x08) != 0,
                Touchpad = (flags & 0x40) != 0,
                PlayerLeds = ps5 && (report[20] & 0x80) != 0,
                Battery = ps5, // die PS4-Geräte melden dort nichts Verlässliches
            };
            if (!ps5)
            {
                float gyro = Ratio(report, 10), accel = Ratio(report, 14);
                features = features with
                {
                    GyroScale = gyro > 0 ? gyro * 16f : features.GyroScale,
                    AccelScale = accel > 0 ? accel * 4096f : features.AccelScale,
                };
            }
        }
        else
        {
            features = (model.Vendor, model.Product) switch
            {
                (0x1532, 0x100B or 0x100C) => features with { Motion = true, Touchpad = true }, // Wolverine V2 Pro
                (0x1532, 0x1012 or 0x1024 or 0x1026) => features with { Touchpad = true },      // Kitsune, Raiju V3 Pro
                (0x1532, _) when !ps5 => features with { Rumble = true, Touchpad = true },      // Raiju
                _ => features,
            };
        }
        return (model.Vendor, model.Product) switch
        {
            (0x3285, 0x0D18 or 0x0D19) => features with { Rumble = true }, // Revolution 5 Pro: meldet seine Vibration nicht
            (0x0E6F, 0x0203 or 0x0207) => features with { NoOutput = true }, // Victrix Pro FS
            _ => features,
        };

        static float Ratio(ReadOnlySpan<byte> r, int at)
        {
            int numerator = BinaryPrimitives.ReadUInt16LittleEndian(r[at..]), denominator = BinaryPrimitives.ReadUInt16LittleEndian(r[(at + 2)..]);
            return denominator == 0 ? 0f : (float)numerator / denominator;
        }
    }
}

/// <summary>
/// Funkempfänger anderer Hersteller: Er sendet weiter Berichte, auch wenn der Controller aus ist. Dann bleibt der Zähler
/// darin stehen (nach SDL). Eine Instanz je Verbindung.
/// </summary>
public sealed class PlayStationDongleWatch(ControllerKind kind)
{
    /// <summary>So lange darf der Zähler stehen, bevor der Controller als ausgeschaltet gilt.</summary>
    public const int TimeoutMs = 1000;

    private uint? _counter;
    private long _changedAt;

    /// <summary>Der Zähler hat sich seit dem ersten Bericht bewegt – am Empfänger hängt ein Controller.</summary>
    public bool Seen { get; private set; }

    /// <summary>Bericht (mit Report-ID) auswerten; true, solange ein Controller verbunden ist.</summary>
    public bool Update(ReadOnlySpan<byte> report, long nowMs)
    {
        if (report.Length >= 16 && report[0] == 0x01)
        {
            uint counter = kind == ControllerKind.DualSense
                ? BinaryPrimitives.ReadUInt32LittleEndian(report[12..])
                : BinaryPrimitives.ReadUInt16LittleEndian(report[10..]);
            if (_counter is { } last && counter != last)
            {
                Seen = true;
                _changedAt = nowMs;
            }
            _counter = counter;
        }
        return Seen && nowMs - _changedAt < TimeoutMs;
    }

    /// <summary>Funkempfänger, der sich so verhält? (Der Sony-USB-Adapter meldet es ausdrücklich.)</summary>
    public static bool IsDongle(PlayStationModel model) => (model.Vendor, model.Product) is
        (0x3285, 0x0D16 or 0x0D18) or (0x1532, 0x100C or 0x1026);
}

/// <summary>
/// DualSense über Bluetooth: Nach dem Verbinden spielt der Controller eine eigene LED-Animation und nimmt so lange keine
/// Farben an. Erst danach die LEDs einmal zurücksetzen, dann Lichtleiste und Spieler-LEDs setzen (nach SDL).
/// </summary>
public sealed class DualSenseLedReset
{
    /// <summary>Ende der Animation in Einheiten des Sensor-Zeitstempels (⅓ µs, ab dem Einschalten): 3,4 s.</summary>
    public const uint AnimationEnd = 10_200_000;
    /// <summary>Rückfall, falls der Zeitstempel nicht hilft: so lange nach dem ersten vollen Bericht.</summary>
    public const int FallbackMs = 5000;

    private long? _firstAt;

    /// <summary>Darf jetzt zurückgesetzt werden? Bleibt nach dem ersten Mal true.</summary>
    public bool Due { get; private set; }

    /// <summary>Gültigen Bluetooth-Bericht (mit Report-ID) auswerten; true genau einmal, wenn es so weit ist.</summary>
    public bool Update(ReadOnlySpan<byte> report, long nowMs)
    {
        if (Due || report.Length < 34 || report[0] != 0x31)
            return false;
        _firstAt ??= nowMs;
        Due = BinaryPrimitives.ReadUInt32LittleEndian(report[29..]) >= AnimationEnd || nowMs - _firstAt >= FallbackMs;
        return Due;
    }
}
