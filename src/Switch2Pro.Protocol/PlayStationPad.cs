// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

using System.Buffers.Binary;

namespace Switch2Pro.Protocol;

/// <summary>
/// Sony-Controller (DualShock 4, DualSense/DualSense Edge) über USB-HID oder Bluetooth-Classic-HID:
/// Zerlegen der Eingabeberichte und Bauen der Ausgabeberichte (Vibration,
/// Lichtleiste, Spieler-LEDs). Controller anderer Hersteller weichen etwas ab (<see cref="PlayStationFeatures"/>).
/// Formate nach SDL (SDL_hidapi_ps4/ps5) und hid-playstation (Linux).
///
/// Tasten kommen positionsgetreu im Pro-Controller-Schema an: Kreuz (unten) = B, Kreis (rechts) = A,
/// Viereck (links) = Y, Dreieck (oben) = X – wie die Xbox-Positionen, die Spiele erwarten.
/// </summary>
public static class PlayStationPad
{
    public const ushort VendorId = 0x054C;

    // Produkt-IDs (USB und Bluetooth gleich; Bluetooth-HID-Pfade: vid&0002054c_pid&xxxx).
    public const ushort DualShock4Pid = 0x05C4;        // DualShock 4 (erste Generation)
    public const ushort DualShock4V2Pid = 0x09CC;      // DualShock 4 v2 / Slim
    public const ushort DualShock4DonglePid = 0x0BA0;  // Sony USB-Adapter
    public const ushort DualSensePid = 0x0CE6;         // DualSense
    public const ushort DualSenseEdgePid = 0x0DF2;     // DualSense Edge

    public const ushort StrikePadPid = 0x05C5;         // Aufsatz für den DualShock 4, eigene Sensorwerte
    public const ushort AccessControllerPid = 0x0E5F;  // PS5 Access Controller

    /// <summary>
    /// Controller-Art aus einem HID-Gerätepfad, sonst null. Bluetooth: …vid&amp;0002054c_pid&amp;09cc…,
    /// USB: …vid_054c&amp;pid_09cc… . Auch Controller anderer Hersteller (<see cref="PlayStationDevices"/>).
    /// </summary>
    public static ControllerKind? KindFromHidPath(string path) => PlayStationDevices.FromHidPath(path)?.Kind;

    /// <summary>Bluetooth-HID-Gerät (vid&amp;0002054c) statt USB (vid_054c)?</summary>
    public static bool IsBluetoothHidPath(string path) => HidPath.TryParse(path, out var id) && id.Bluetooth;

    /// <summary>8-Bit-Sticks auf den 12-Bit-Bereich wie bei den lizenzierten Kabel-Gamepads.</summary>
    public static DeviceCalibration Calibration => WiredSwitchPad.Calibration;

    // ---------- CRC32 (zlib, Polynom 0xEDB88320) – Bluetooth-Berichte sind damit abgesichert ----------

    private static readonly uint[] CrcTable = BuildCrcTable();

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }
        return table;
    }

    /// <summary>CRC32 über die Bytesequence <paramref name="seed"/> + <paramref name="data"/> (zlib-Standard, wie SDL).</summary>
    public static uint Crc32(byte seed, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        crc = CrcTable[(crc ^ seed) & 0xFF] ^ (crc >> 8);
        foreach (byte b in data)
            crc = CrcTable[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }

    /// <summary>Bluetooth-Eingabebericht prüfen: CRC32 über 0xA1 + Bericht ohne die letzten 4 Byte.</summary>
    public static bool VerifyBluetoothCrc(ReadOnlySpan<byte> report)
    {
        if (report.Length < 8)
            return false;
        uint expected = BinaryPrimitives.ReadUInt32LittleEndian(report[^4..]);
        return Crc32(0xA1, report[..^4]) == expected;
    }

    /// <summary>Länge der Bluetooth-Berichte 0x11 (DualShock 4) und 0x31 (DualSense) samt CRC.</summary>
    private const int BluetoothReportLength = 78;

    /// <summary>
    /// Windows füllt jeden Bericht auf die größte Berichtslänge des Geräts auf (DualShock 4 über Bluetooth: 547 Byte).
    /// Die CRC steht am Ende des eigentlichen Berichts, nicht am Ende des Puffers – daher auf 78 Byte kürzen.
    /// </summary>
    private static ReadOnlySpan<byte> TrimBluetooth(ReadOnlySpan<byte> report) =>
        report.Length > BluetoothReportLength ? report[..BluetoothReportLength] : report;

    // ---------- gemeinsames Zerlegen ----------

    /// <summary>Steuerkreuz als Hat-Wert 0–7 (oben, im Uhrzeigersinn), ≥8 = losgelassen.</summary>
    private static ProButtons Hat(int hat) => hat switch
    {
        0 => ProButtons.Up,
        1 => ProButtons.Up | ProButtons.Right,
        2 => ProButtons.Right,
        3 => ProButtons.Down | ProButtons.Right,
        4 => ProButtons.Down,
        5 => ProButtons.Down | ProButtons.Left,
        6 => ProButtons.Left,
        7 => ProButtons.Up | ProButtons.Left,
        _ => ProButtons.None,
    };

    /// <summary>
    /// Drei Tasten-Bytes (Positionen wie im Sony-Bericht: [0] = Gesichtstasten+Hat, [1] = Schultern/Auswahl,
    /// [2] = PS/Sondertasten). Positionsschema: Kreuz = unten (B), Kreis = rechts (A), Viereck = links (Y),
    /// Dreieck = oben (X). Byte 2 Bit: PS → Home, Touchpad-Klick → Aufnahme, Mikro (DualSense) → Headset,
    /// linke Funktionstaste (Edge) → C, rechte (0x20) → FnRight, hintere Tasten (Edge) → GL/GR.
    /// <paramref name="dualSense"/> nur beim vollen DualSense-Bericht: Im DualShock-4- und im Bluetooth-Grundbericht
    /// stehen in den oberen 6 Bit von Byte 2 ein Zähler, keine Tasten.
    /// </summary>
    private static ProButtons Buttons(byte b0, byte b1, byte b2, bool dualSense)
    {
        var buttons = Hat(b0 & 0x0F);
        if ((b0 & 0x10) != 0) buttons |= ProButtons.Y;          // Viereck
        if ((b0 & 0x20) != 0) buttons |= ProButtons.B;          // Kreuz
        if ((b0 & 0x40) != 0) buttons |= ProButtons.A;          // Kreis
        if ((b0 & 0x80) != 0) buttons |= ProButtons.X;          // Dreieck
        if ((b1 & 0x01) != 0) buttons |= ProButtons.L;          // L1
        if ((b1 & 0x02) != 0) buttons |= ProButtons.R;          // R1
        if ((b1 & 0x04) != 0) buttons |= ProButtons.ZL;         // L2 digital
        if ((b1 & 0x08) != 0) buttons |= ProButtons.ZR;         // R2 digital
        if ((b1 & 0x10) != 0) buttons |= ProButtons.Minus;      // Teilen/Create
        if ((b1 & 0x20) != 0) buttons |= ProButtons.Plus;       // Options
        if ((b1 & 0x40) != 0) buttons |= ProButtons.LeftStick;  // L3
        if ((b1 & 0x80) != 0) buttons |= ProButtons.RightStick; // R3
        if ((b2 & 0x01) != 0) buttons |= ProButtons.Home;       // PS
        if ((b2 & 0x02) != 0) buttons |= ProButtons.Capture;    // Touchpad-Klick
        if (dualSense)
        {
            if ((b2 & 0x04) != 0) buttons |= ProButtons.Headset; // Mikro stumm
            // DualSense Edge (dasselbe Byte): Fn-Tasten und hintere Paddles.
            if ((b2 & 0x10) != 0) buttons |= ProButtons.C;       // Fn links
            if ((b2 & 0x20) != 0) buttons |= ProButtons.FnRight; // Fn rechts
            if ((b2 & 0x40) != 0) buttons |= ProButtons.GL;      // Rücktaste links
            if ((b2 & 0x80) != 0) buttons |= ProButtons.GR;      // Rücktaste rechts
        }
        return buttons;
    }

    // ---------- DualShock 4 ----------

    /// <summary>
    /// DualShock-4-Eingabebericht zerlegen (mit Report-ID als erstes Byte, wie Windows ihn liefert).
    /// USB: ID 0x01, Daten ab Byte 1. Bluetooth: ID 0x11–0x19, Daten ab Byte 3, mit CRC32 am Ende; bis dahin der
    /// Grundbericht (ID 0x01, 9 Byte Daten). Den füllt Windows auf – <paramref name="bluetooth"/> verhindert, dass die
    /// Füllbytes als Bewegung und leerer Akku gelten. Controller anderer Hersteller senden auch über Bluetooth den vollen
    /// Bericht 0x01; steht hinter den Tasten nichts, ist es doch der Grundbericht.
    /// </summary>
    public static bool TryParseDualShock4(ReadOnlySpan<byte> report, out ControllerState state, bool bluetooth = false,
        PlayStationFeatures? features = null)
    {
        features ??= PlayStationFeatures.Sony;
        state = new ControllerState { Kind = ControllerKind.DualShock4 };
        ReadOnlySpan<byte> p;
        if (report.Length >= 10 && report[0] == 0x01)
        {
            bool basic = bluetooth && (!features.Licensed || report[10..].IndexOfAnyExcept((byte)0) < 0);
            p = basic ? report.Slice(1, 9) : report[1..];
        }
        else if (report.Length >= 13 && report[0] is >= 0x11 and <= 0x19)
        {
            if (report[0] == 0x11)
                report = TrimBluetooth(report);
            // Bluetooth: CRC prüfen, wenn der volle 78-Byte-Bericht ankommt (kürzere ohne CRC ebenfalls annehmen).
            if (report.Length >= 78 && !VerifyBluetoothCrc(report))
                return false;
            p = report[3..];
        }
        else
        {
            return false;
        }
        if (p.Length < 9)
            return false;

        var buttons = Buttons(p[4], p[5], p[6], dualSense: false);
        byte lt = p[7], rt = p[8];
        // Analoger Wert 0 + digitales Bit gesetzt → der Trigger ist ganz gedrückt (SDL-Verhalten).
        if (lt == 0 && (p[5] & 0x04) != 0) lt = 255;
        if (rt == 0 && (p[5] & 0x08) != 0) rt = 255;

        Motion? motion = null;
        if (features.Motion && p.Length >= 24)
            motion = ReadMotion(p.Slice(12, 12), features);
        TouchState? touch = features.Touchpad && p.Length >= 42 ? TouchState.Parse(p[34..], TouchState.DualShock4Height) : null;

        int percent = -1;
        bool charging = false;
        if (features.Battery && p.Length >= 30)
        {
            int level = p[29] & 0x0F;
            charging = (p[29] & 0x10) != 0;
            percent = level >= 11 ? 100 : Math.Min(level * 10 + 5, 100);
        }

        state = new ControllerState
        {
            Kind = ControllerKind.DualShock4,
            Buttons = buttons,
            LeftX = X(p[0]), LeftY = Y(p[1]), RightX = X(p[2]), RightY = Y(p[3]),
            LeftTrigger = lt, RightTrigger = rt,
            Motion = motion,
            Touch = touch,
            BatteryPercent = percent,
            Charging = charging,
        };
        return true;
    }

    /// <summary>
    /// Bewegungsdaten (Gyro X/Y/Z, Beschleunigung X/Y/Z, je 16 Bit): Sony-Achsen → Nintendo-Rohachsen (Umkehrung von
    /// <see cref="Mapping.ToDs4Report"/>): X bleibt, Z wird Y, Y wird −Z. Gyro: ±2000 °/s auf ±32767 (wie Nintendo,
    /// ~16 LSB/°/s); Beschl.: 8192 LSB/g → 4096 ≙ 1 g. Andere Hersteller können andere Schritte melden.
    /// </summary>
    private static Motion ReadMotion(ReadOnlySpan<byte> d, PlayStationFeatures features)
    {
        short gx = Read(d, 0, features.GyroScale), gy = Read(d, 2, features.GyroScale), gz = Read(d, 4, features.GyroScale);
        short ax = Read(d, 6, features.AccelScale), ay = Read(d, 8, features.AccelScale), az = Read(d, 10, features.AccelScale);
        return new Motion(ax, Neg(az), ay, gx, Neg(gz), gy);

        static short Read(ReadOnlySpan<byte> d, int at, float scale) =>
            (short)Math.Clamp(BinaryPrimitives.ReadInt16LittleEndian(d[at..]) * scale, short.MinValue, short.MaxValue);
    }

    /// <summary>
    /// Bericht des Sony-USB-Adapters (0BA0), an dem gerade kein Controller verbunden ist (Byte 31 Bit 2, wie SDL und
    /// hid-playstation). Der Adapter sendet auch dann weiter Berichte.
    /// </summary>
    public static bool IsEmptyAdapterReport(ReadOnlySpan<byte> report) =>
        report.Length >= 32 && report[0] == 0x01 && (report[31] & 0x04) != 0;

    /// <summary>Sony-USB-Adapter für den DualShock 4 (kein Controller, sondern ein Funkempfänger)?</summary>
    public static bool IsAdapterPath(string path) =>
        PlayStationDevices.FromHidPath(path) is { Licensed: false, Product: DualShock4DonglePid };

    /// <summary>
    /// DualShock-4-Ausgabebericht: Vibration (kleiner/großer Motor) und Lichtleiste (RGB, Blinken).
    /// USB: 32 Byte, ID 0x05, Effekte ab Byte 4, Maske Byte 1. Bluetooth: 78 Byte, ID 0x11,
    /// Byte 1 = 0xC4 (HID+CRC, Rate 4 ms), Maske Byte 3, Effekte ab Byte 6, CRC32 über 0xA2+Daten am Ende.
    /// Controller anderer Hersteller (<paramref name="licensed"/>) erwarten auch über Bluetooth den USB-Bericht, dort
    /// mit CRC in den letzten 4 Byte.
    /// </summary>
    public static byte[] BuildDualShock4Output(bool bluetooth, byte small, byte large, byte red, byte green, byte blue, bool licensed = false)
    {
        bool bluetoothFormat = bluetooth && !licensed;
        var report = new byte[bluetoothFormat ? 78 : 32];
        int offset;
        if (bluetoothFormat)
        {
            report[0] = 0x11;
            report[1] = 0xC4; // 0xC0 | Berichtsintervall 4
            report[3] = 0x07; // Vibration + Lichtleiste + Blinken
            offset = 6;
        }
        else
        {
            report[0] = 0x05;
            report[1] = 0x07;
            offset = 4;
        }
        report[offset] = small;
        report[offset + 1] = large;
        report[offset + 2] = red;
        report[offset + 3] = green;
        report[offset + 4] = blue;
        // offset+5/+6: Blinkdauer (0 = dauerhaft an)
        if (bluetooth)
            BinaryPrimitives.WriteUInt32LittleEndian(report.AsSpan(report.Length - 4), Crc32(0xA2, report.AsSpan(0, report.Length - 4)));
        return report;
    }

    // ---------- DualSense ----------

    /// <summary>
    /// DualSense-Eingabebericht zerlegen. USB: ID 0x01 mit dem vollen Bericht ab Byte 1.
    /// Bluetooth verbessert: ID 0x31 (CRC geprüft), Daten ab Byte 2. Bluetooth einfach: ID 0x01
    /// mit dem 9-Byte-Grundbericht ab Byte 1 (Sticks, Tasten, digitale Trigger – kein Gyro/Akku); Windows füllt ihn auf
    /// 78 Byte auf, daher zählt zusätzlich <paramref name="bluetooth"/> (USB-Berichte haben 64 Byte).
    /// Controller anderer Hersteller: Akku in Byte 29 und Touchpad ab Byte 31 statt 52 und 32.
    /// </summary>
    public static bool TryParseDualSense(ReadOnlySpan<byte> report, out ControllerState state, bool bluetooth = false,
        PlayStationFeatures? features = null)
    {
        features ??= PlayStationFeatures.Sony;
        state = new ControllerState { Kind = ControllerKind.DualSense };
        ReadOnlySpan<byte> p;
        if (report.Length >= 34 && report[0] == 0x31)
        {
            report = TrimBluetooth(report);
            if (!VerifyBluetoothCrc(report))
                return false;
            p = report[2..];
        }
        else if (report.Length >= 10 && report[0] == 0x01)
        {
            p = bluetooth || report.Length == BluetoothReportLength ? report.Slice(1, 9) : report[1..];
        }
        else
        {
            return false;
        }

        if (p.Length < 54)
        {
            // Grundbericht (Bluetooth vor dem verbesserten Modus): Sticks, 3 Tasten-Bytes, Trigger.
            if (p.Length < 9)
                return false;
            var buttons = Buttons(p[4], p[5], p[6], dualSense: false);
            byte lt = p[7], rt = p[8];
            if (lt == 0 && (p[5] & 0x04) != 0) lt = 255;
            if (rt == 0 && (p[5] & 0x08) != 0) rt = 255;
            state = new ControllerState
            {
                Kind = ControllerKind.DualSense,
                Buttons = buttons,
                LeftX = X(p[0]), LeftY = Y(p[1]), RightX = X(p[2]), RightY = Y(p[3]),
                LeftTrigger = lt, RightTrigger = rt,
            };
            return true;
        }

        // Voller Bericht: Trigger bei 4/5, Tasten bei 7–9 (Fn- und Rücktasten der DualSense Edge in Byte 9).
        var full = Buttons(p[7], p[8], p[9], dualSense: true);
        byte ltFull = p[4], rtFull = p[5];
        if (ltFull == 0 && (p[8] & 0x04) != 0) ltFull = 255;
        if (rtFull == 0 && (p[8] & 0x08) != 0) rtFull = 255;

        Motion? motionFull = features.Motion ? ReadMotion(p.Slice(15, 12), features) : null;
        TouchState? touch = features.Touchpad ? TouchState.Parse(p[(features.Licensed ? 31 : 32)..], TouchState.DualSenseHeight) : null;

        // Akku-Byte: untere 4 Bit = Stufe 0–10, obere 4 Bit = Status: 0x0 entlädt, 0x1 lädt, 0x2 voll,
        // 0xA/0xB Spannung bzw. Temperatur außerhalb des Bereichs und 0xF Fehler (jeweils lädt nicht) – auch per USB.
        // Stufe 0xC bei anderen Herstellern: kein Akkustand.
        byte battery = p[features.Licensed ? 29 : 52];
        int levelFull = battery & 0x0F;
        int chargeStatus = battery >> 4;
        bool batteryKnown = features.Battery && !(features.Licensed && levelFull == 0x0C);
        bool chargingFull = batteryKnown && chargeStatus == 0x1;
        int percentFull = !batteryKnown ? -1 : levelFull >= 10 || chargeStatus == 0x2 ? 100 : Math.Min(levelFull * 10 + 5, 100);

        state = new ControllerState
        {
            Kind = ControllerKind.DualSense,
            Buttons = full,
            LeftX = X(p[0]), LeftY = Y(p[1]), RightX = X(p[2]), RightY = Y(p[3]),
            LeftTrigger = ltFull, RightTrigger = rtFull,
            Motion = motionFull,
            Touch = touch,
            BatteryPercent = percentFull,
            Charging = chargingFull,
        };
        return true;
    }

    /// <summary>
    /// DualSense-Ausgabebericht (DS5EffectsState_t, 47 Byte Effekte).
    /// USB: 48 Byte, ID 0x02, Effekte ab Byte 1. Bluetooth: 78 Byte, ID 0x31, Byte 1 = 0x02,
    /// Effekte ab Byte 2, CRC32 über 0xA2+Daten am Ende.
    /// Vibration: Firmware ≥ 2.24 braucht EnableBits3 0x04, ältere EnableBits1 0x01 mit halben Werten. Gesetzt wird
    /// immer nur eines davon, je nach <paramref name="firmwareHasImprovedRumble"/> (Firmware ≥ 0x0224, siehe
    /// <see cref="DualSenseFirmware"/>). <paramref name="resetLeds"/>: LEDs zurücksetzen, siehe <see cref="DualSenseLedReset"/>.
    /// </summary>
    public static byte[] BuildDualSenseOutput(bool bluetooth, byte small, byte large,
        (byte R, byte G, byte B)? lightbar, int playerIndex, bool firmwareHasImprovedRumble, bool resetLeds = false)
    {
        var report = new byte[bluetooth ? 78 : 48];
        int offset;
        if (bluetooth)
        {
            report[0] = 0x31;
            report[1] = 0x02;
            offset = 2;
        }
        else
        {
            report[0] = 0x02;
            offset = 1;
        }
        // Effekt-Bytes (Offset relativ zum Effektblock, siehe DS5EffectsState_t):
        if (small != 0 || large != 0)
        {
            if (firmwareHasImprovedRumble)
            {
                report[offset + 38] |= 0x04; // EnableBits3: verbesserte Vibration (Firmware ≥ 2.24)
                report[offset + 3] = large;
                report[offset + 2] = small;
            }
            else
            {
                report[offset + 0] |= 0x01; // EnableBits1: Vibration-Emulation
                report[offset + 3] = (byte)(large >> 1);
                report[offset + 2] = (byte)(small >> 1);
            }
            report[offset + 0] |= 0x02; // Audio-Haptik aus, solange vibriert wird
        }
        if (resetLeds)
            report[offset + 1] |= 0x08; // EnableBits2: LEDs zurücksetzen
        if (lightbar is { } color)
        {
            report[offset + 1] |= 0x04; // EnableBits2: Lichtleiste
            report[offset + 44] = color.R;
            report[offset + 45] = color.G;
            report[offset + 46] = color.B;
        }
        if (playerIndex >= 0)
        {
            report[offset + 1] |= 0x10; // EnableBits2: Spieler-LEDs (unter dem Touchpad)
            byte[] lights = [0x04, 0x0A, 0x15, 0x1B, 0x1F];
            report[offset + 43] = (byte)(lights[playerIndex % lights.Length] | 0x20); // 0x20 = sofort statt weiches Einblenden
        }
        if (bluetooth)
            BinaryPrimitives.WriteUInt32LittleEndian(report.AsSpan(74), Crc32(0xA2, report.AsSpan(0, 74)));
        return report;
    }

    // ---------- Feature-Berichte ----------

    /// <summary>Seriennummer (eigene Bluetooth-Adresse) aus Feature-Bericht 0x09: Bytes 1–6, umgedreht.</summary>
    public static string? DualSenseSerial(ReadOnlySpan<byte> report)
    {
        if (report.Length < 7 || report[0] != 0x09 || report.Slice(1, 6).IndexOfAnyExcept((byte)0) < 0)
            return null;
        return string.Join(':', report.Slice(1, 6).ToArray().Reverse().Select(b => $"{b:X2}"));
    }

    /// <summary>Firmware-Version aus Feature-Bericht 0x20: Bytes 44/45 (little-endian), z. B. 0x0224.</summary>
    public static ushort? DualSenseFirmware(ReadOnlySpan<byte> report)
    {
        if (report.Length < 46 || report[0] != 0x20)
            return null;
        return BinaryPrimitives.ReadUInt16LittleEndian(report[44..]);
    }

    /// <summary>Seriennummer (Bluetooth-Adresse) des DualShock 4 aus Feature-Bericht 0x12: Bytes 1–6 umgedreht.</summary>
    public static string? DualShock4Serial(ReadOnlySpan<byte> report)
    {
        if (report.Length < 7 || report[0] != 0x12 || report.Slice(1, 6).IndexOfAnyExcept((byte)0) < 0)
            return null;
        return string.Join(':', report.Slice(1, 6).ToArray().Reverse().Select(b => $"{b:X2}"));
    }

    /// <summary>Lichtleistenfarben je Spielernummer (wie PS4/PS5: Blau, Rot, Grün, Pink …).</summary>
    public static (byte R, byte G, byte B) LightbarColor(int playerIndex)
    {
        (byte, byte, byte)[] colors = [(0, 0, 0x40), (0x40, 0, 0), (0, 0x40, 0), (0x20, 0, 0x20), (0x20, 0x10, 0), (0, 0x10, 0x10), (0x10, 0x10, 0x10)];
        return colors[(playerIndex < 0 ? 0 : playerIndex) % colors.Length];
    }

    private static short Neg(short v) => v == short.MinValue ? short.MaxValue : (short)-v;

    private static int X(byte v) => v * 4095 / 255;
    private static int Y(byte v) => (255 - v) * 4095 / 255; // Sony: 0 = oben → nach oben wachsend
}
