// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

using System.Buffers.Binary;

namespace Switch2Pro.Protocol;

/// <summary>Was ein 8BitDo-Controller über die normalen Eingaben hinaus kann.</summary>
public readonly record struct EightBitDoFeatures(bool Rumble, bool Motion, bool Battery)
{
    public bool Any => Rumble || Motion || Battery;
}

/// <summary>
/// 8BitDo-Controller mit eigenem Berichtsformat (nicht im Switch- oder XInput-Modus): Vibration, Bewegungssensoren und
/// Akku. Ob ein Modell das kann, hängt von der Firmware ab – ältere bleiben bei der <see cref="GamepadDatabase"/>.
/// </summary>
public static class EightBitDo
{
    public const ushort VendorId = 0x2DC8;

    private const ushort Sf30Pro = 0x6000, Sf30ProBt = 0x6100, Sn30Pro = 0x6001, Sn30ProBt = 0x6101, Pro2 = 0x6003, Pro2Bt = 0x6006,
        Pro3 = 0x6009, Ultimate2Bt = 0x6011, Ultimate2 = 0x6012, Ultimate3 = 0x202F, Ultimate3CPlus = 0x2067;

    /// <summary>Feature-Bericht, dessen Abfrage bei den älteren Modellen das volle Format einschaltet.</summary>
    private const byte EnableReport = 0x06;
    /// <summary>Feature-Bericht mit den Fähigkeiten (Ultimate 3).</summary>
    private const byte CapabilityReport = 0x30;

    /// <summary>Kürzester Bericht mit Akku (bis Byte 14) bzw. Bewegungssensoren (bis Byte 26).</summary>
    private const int BatteryLength = 15, MotionLength = 27;
    /// <summary>Ultimate 2: ab Firmware 1.03 ist der Bericht 34 statt 12 Byte lang und enthält alles.</summary>
    private const int Ultimate2FullLength = 34;

    /// <summary>Modellname; null, wenn das Format dieses Geräts nicht bekannt ist.</summary>
    public static string? Name(ushort vendor, ushort product) => vendor != VendorId ? null : product switch
    {
        Sf30Pro or Sf30ProBt => "8BitDo SF30 Pro",
        Sn30Pro or Sn30ProBt => "8BitDo SN30 Pro",
        Pro2 or Pro2Bt => "8BitDo Pro 2",
        Pro3 => "8BitDo Pro 3",
        Ultimate2 or Ultimate2Bt => "8BitDo Ultimate 2",
        Ultimate3 => "8BitDo Ultimate 3",
        Ultimate3CPlus => "8BitDo Ultimate 3C+",
        _ => null,
    };

    /// <summary>Feature-Bericht, der vor <see cref="Features"/> zu lesen ist; null = keiner.</summary>
    public static byte? FeatureReport(ushort product) => product switch
    {
        Ultimate2 or Ultimate2Bt or Ultimate3CPlus => null,
        Ultimate3 => CapabilityReport,
        _ => EnableReport,
    };

    /// <summary>
    /// Fähigkeiten eines Modells. <paramref name="feature"/>: Antwort auf <see cref="FeatureReport"/> (leer = keine),
    /// <paramref name="inputLength"/>: Länge der Eingabeberichte. Ohne Fähigkeiten gilt das Format von <see cref="TryParse"/> nicht.
    /// </summary>
    public static EightBitDoFeatures Features(ushort product, ReadOnlySpan<byte> feature, int inputLength)
    {
        var all = new EightBitDoFeatures(Rumble: true, Motion: true, Battery: true);
        var features = product switch
        {
            Ultimate2 or Ultimate2Bt => inputLength >= Ultimate2FullLength ? all : default,
            Ultimate3CPlus => all with { Motion = false },
            Ultimate3 => feature.Length > 4 ? all with { Rumble = feature[3] != 0, Motion = feature[4] != 0 } : all,
            _ => feature.IsEmpty ? default : all,
        };
        return features with
        {
            Motion = features.Motion && inputLength >= MotionLength,
            Battery = features.Battery && inputLength >= BatteryLength,
        };
    }

    /// <summary>
    /// Zuordnung der Tasten-Bits (Byte 8 ab 0, Byte 9 ab 8, Byte 10 ab 16) nach ihrer Lage – die Nummern sind dieselben wie in
    /// der <see cref="GamepadDatabase"/>. Bei den Modellen mit Nintendo-Beschriftung liegt A rechts, sonst unten.
    /// </summary>
    public static GamepadMapping Mapping(ushort product)
    {
        bool nintendo = product is Sf30Pro or Sf30ProBt or Sn30Pro or Sn30ProBt or Pro2 or Pro2Bt or Pro3 or Ultimate2Bt;
        string line = $"0,{Name(VendorId, product)}," + (nintendo ? "a:b1,b:b0,x:b4,y:b3," : "a:b0,b:b1,x:b3,y:b4,")
            + "back:b10,start:b11,leftstick:b13,rightstick:b14,leftshoulder:b6,rightshoulder:b7,"
            + "dpup:h0.1,dpright:h0.2,dpdown:h0.4,dpleft:h0.8,leftx:a0,lefty:a1,rightx:a2,righty:a3,lefttrigger:a4,righttrigger:a5,"
            + product switch
            {
                Sf30Pro => "", // am Kabel ohne Home-Taste
                Sf30ProBt or Sn30Pro or Sn30ProBt => "guide:b12,",
                Pro2 or Pro2Bt => "guide:b12,paddle1:b2,paddle2:b5,",
                Ultimate3 => "guide:b12,paddle1:b17,paddle2:b16,paddle3:b2,paddle4:b5,misc1:b15,",
                _ => "guide:b12,paddle1:b17,paddle2:b16,paddle3:b2,paddle4:b5,",
            };
        return GamepadDatabase.Parse(line)!;
    }

    /// <summary>
    /// Eingabebericht zerlegen (Byte 0 = Report-ID 01, 03 oder 04): Steuerkreuz in Byte 1, Sticks in 2–5, Trigger R/L in 6/7,
    /// Tasten in 8–10, Akku in 14, Beschleunigung ab 15 und Gyro ab 21. false bei anderen Berichten.
    /// </summary>
    public static bool TryParse(ReadOnlySpan<byte> report, GamepadMapping mapping, EightBitDoFeatures features, out ControllerState state)
    {
        state = new ControllerState { Kind = ControllerKind.Gamepad };
        if (report.Length < 10 || report[0] is not (0x01 or 0x03 or 0x04))
            return false;
        int bits = report[8] | report[9] << 8 | (report.Length > 10 ? report[10] << 16 : 0);
        Span<bool> buttons = stackalloc bool[24];
        for (int i = 0; i < buttons.Length; i++)
            buttons[i] = (bits >> i & 1) != 0;
        // Meldet das Modell nur die Trigger-Taste (Bit 8 bzw. 9) und keinen Weg, gilt der Trigger als ganz gedrückt.
        ReadOnlySpan<float> axes =
        [
            Stick(report[2]), Stick(report[3]), Stick(report[4]), Stick(report[5]),
            Trigger(report[7], buttons[8]), Trigger(report[6], buttons[9]),
        ];
        state = mapping.Decode(buttons, axes, [Hat(report[1])]);

        if (features.Motion && report.Length >= MotionLength)
        {
            var (ax, ay, az) = Axes(report[15..]);
            var (gx, gy, gz) = Axes(report[21..]);
            state = state with { Motion = new Motion(ax, ay, az, gx, gy, gz) };
        }
        if (features.Battery && report.Length >= BatteryLength)
        {
            int level = report[14] & 0x7F;
            bool charging = (report[14] & 0x80) != 0 && level < 100;
            // 0 % ohne Kabel gibt es bei einem laufenden Controller nicht – dann fehlt die Angabe.
            if (level <= 100 && (level > 0 || charging))
                state = state with { BatteryPercent = level, Charging = charging };
        }
        return true;
    }

    /// <summary>Vibration: Bericht 05 mit großem und kleinem Motor; die letzten beiden Byte sind die Trigger-Motoren.</summary>
    public static byte[] Rumble(byte large, byte small) => [0x05, large, small, 0x00, 0x00];

    private static float Stick(byte v) => v <= 0x7F ? (v - 0x7F) / 127f : (v - 0x7F) / 128f;

    private static float Trigger(byte v, bool pressed) => v == 0 && pressed ? 1f : v / 255f * 2f - 1f;

    private static byte Hat(byte v) => v switch
    {
        0 => 1, 1 => 3, 2 => 2, 3 => 6, 4 => 4, 5 => 12, 6 => 8, 7 => 9, _ => 0,
    };

    /// <summary>
    /// Sensorachsen des Geräts → Nintendo-Rohachsen: X wird Y, Y wird −X, Z bleibt. Die Schritte sind schon dieselben
    /// (Gyro ±2000 °/s auf ±32767, Beschleunigung 4096 je g).
    /// </summary>
    private static (short X, short Y, short Z) Axes(ReadOnlySpan<byte> d)
    {
        short x = BinaryPrimitives.ReadInt16LittleEndian(d), y = BinaryPrimitives.ReadInt16LittleEndian(d[2..]);
        return ((short)Math.Min(-y, short.MaxValue), x, BinaryPrimitives.ReadInt16LittleEndian(d[4..]));
    }
}

/// <summary>Logitech-Gamepads im DirectInput-Modus (Schalter „D“) mit Vibration: RumblePad 2, F510 und F710.</summary>
public static class LogitechRumble
{
    /// <summary>Länge des Ausgabeberichts samt Report-ID.</summary>
    public const int Length = 8;

    public static bool Supports(ushort vendor, ushort product) => vendor == 0x046D && product is 0xC218 or 0xC219;

    /// <summary>Ausgabebericht (Byte 0 = Report-ID 0): Befehl 51 mit kleinem und großem Motor, F3 = aus.</summary>
    public static byte[] Report(byte large, byte small) =>
        (large | small) != 0 ? [0x00, 0x51, 0x00, small, 0x00, large, 0x00, 0x00] : [0x00, 0xF3, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
}
