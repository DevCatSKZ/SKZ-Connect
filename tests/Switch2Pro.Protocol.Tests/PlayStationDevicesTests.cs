using System.Buffers.Binary;
using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

/// <summary>PlayStation-Controller anderer Hersteller: Erkennung, Fähigkeiten, abweichende Berichte; LED-Reset der DualSense.</summary>
public class PlayStationDevicesTests
{
    private static PlayStationModel Model(ushort vid, ushort pid) => PlayStationDevices.Find(vid, pid)!;

    /// <summary>Feature-Bericht 0x03 (48 Byte).</summary>
    private static byte[] Capabilities(byte type, byte flags, byte flags2 = 0, ushort gyroNum = 0, ushort gyroDen = 0, ushort accNum = 0, ushort accDen = 0)
    {
        var r = new byte[48];
        r[0] = 0x03; r[2] = type; r[4] = flags; r[20] = flags2;
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(10), gyroNum);
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(12), gyroDen);
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(14), accNum);
        BinaryPrimitives.WriteUInt16LittleEndian(r.AsSpan(16), accDen);
        return r;
    }

    // ---------- Erkennung ----------

    [Theory]
    [InlineData(@"\\?\hid#vid_0f0d&pid_0066#7&1&0&0000#{4d1e55b2}", ControllerKind.DualShock4)]
    [InlineData(@"\\?\HID#VID_1532&PID_1007&MI_03#7&1&0&0000#{4d1e55b2}", ControllerKind.DualShock4)]
    [InlineData(@"\\?\hid#{00001124-0000-1000-8000-00805f9b34fb}_vid&00021532_pid&1009#9&1&0&0000#{4d1e55b2}", ControllerKind.DualShock4)]
    [InlineData(@"\\?\hid#vid_3285&pid_0d19#7&1&0&0000#{4d1e55b2}", ControllerKind.DualSense)]
    [InlineData(@"HID\VID_054C&PID_0E5F\7&1&0&0000", ControllerKind.DualSense)]
    public void Erkennung(string path, ControllerKind kind) => Assert.Equal(kind, PlayStationPad.KindFromHidPath(path));

    [Theory]
    [InlineData(@"\\?\hid#vid_1532&pid_0084#x")]  // Razer-Maus
    [InlineData(@"\\?\hid#vid_146b&pid_0603#x")]  // meldet sich als Xbox-Controller
    [InlineData(@"\\?\hid#vid_0f0d&pid_00c1#x")]  // HORIPAD für die Switch
    [InlineData(@"HID\VID_046D&PID_C52B&vid_054c&pid_05c4\8&1&0&0000")] // nur die erste Kennung zählt
    [InlineData("vid")]
    [InlineData("vid_")]
    [InlineData("vid&0002054c_pid&05c")]
    [InlineData("vid_zzzz&pid_zzzz")]
    public void AndereGeraete_Unbekannt(string path) => Assert.Null(PlayStationDevices.FromHidPath(path));

    [Fact]
    public void Liste_EindeutigUndFremdeModelleBenannt()
    {
        Assert.Equal(PlayStationDevices.Known.Count, PlayStationDevices.Known.Select(m => (m.Vendor, m.Product)).Distinct().Count());
        Assert.All(PlayStationDevices.Known, m => Assert.True(m.Kind.IsPlayStation()));
        Assert.All(PlayStationDevices.Known.Where(m => m.Licensed), m => Assert.False(string.IsNullOrWhiteSpace(m.Name)));
        // Kein Gerät darf zugleich als Kabel-Pad für die Switch gelten.
        Assert.Empty(PlayStationDevices.Known.Select(m => (m.Vendor, m.Product)).Intersect(WiredSwitchPad.Known.Select(k => (k.Vendor, k.Product))));
    }

    // ---------- Fähigkeiten ----------

    [Fact]
    public void Faehigkeiten_AusDemBericht()
    {
        var f = PlayStationFeatures.For(Model(0x146B, 0x0D01), Capabilities(0x27, 0x02 | 0x08, gyroNum: 1, gyroDen: 32, accNum: 1, accDen: 4096));
        Assert.True(f is { Licensed: true, Motion: true, Rumble: true, Lightbar: false, Touchpad: false, PlayerLeds: false, Battery: false, HasOutput: true });
        Assert.Equal(0.5f, f.GyroScale);
        Assert.Equal(1f, f.AccelScale);

        var ps5 = PlayStationFeatures.For(Model(0x0F0D, 0x0184), Capabilities(0x28, 0x40, 0x80));
        Assert.True(ps5 is { Touchpad: true, PlayerLeds: true, Motion: false, Rumble: false, HasOutput: true });
        // Bericht der falschen Generation zählt nicht.
        Assert.False(PlayStationFeatures.For(Model(0x0F0D, 0x0184), Capabilities(0x27, 0xFF)).HasOutput);
        // Nenner 0: Standardwerte.
        Assert.Equal(1f, PlayStationFeatures.For(Model(0x146B, 0x0D01), Capabilities(0x27, 0x02, gyroNum: 1)).GyroScale);
    }

    [Fact]
    public void Faehigkeiten_OhneAntwortUndSonderfaelle()
    {
        Assert.Same(PlayStationFeatures.Sony, PlayStationFeatures.For(Model(0x054C, 0x0CE6), []));
        Assert.True(PlayStationFeatures.For(Model(0x1532, 0x1000), []) is { Rumble: true, Touchpad: true, Motion: false });
        Assert.True(PlayStationFeatures.For(Model(0x1532, 0x100B), []) is { Rumble: false, Touchpad: true, Motion: true });
        Assert.True(PlayStationFeatures.For(Model(0x1532, 0x1012), []) is { Touchpad: true, HasOutput: false });
        Assert.False(PlayStationFeatures.For(Model(0x0F0D, 0x0055), []).HasOutput);
        // Victrix Pro FS hängt sich an Ausgabeberichten auf, auch wenn er Licht meldet.
        Assert.False(PlayStationFeatures.For(Model(0x0E6F, 0x0207), Capabilities(0x27, 0x4C)).HasOutput);
        Assert.True(PlayStationFeatures.For(Model(0x3285, 0x0D19), Capabilities(0x28, 0x02)).Rumble);
    }

    // ---------- Berichte ----------

    private static byte[] Report(params (int At, byte Value)[] payload)
    {
        var r = new byte[64];
        r[0] = 0x01;
        r[1] = r[2] = r[3] = r[4] = 128;
        foreach (var (at, value) in payload)
            r[1 + at] = value;
        return r;
    }

    [Fact]
    public void Ps4_NurWasDerControllerKann()
    {
        var r = Report((4, 0x28), (13, 0x10), (29, 0x05), (34, 0x03), (35, 0x10));
        var none = new PlayStationFeatures { Licensed = true };
        Assert.True(PlayStationPad.TryParseDualShock4(r, out var s, features: none));
        Assert.Equal(ProButtons.B, s.Buttons);
        Assert.Null(s.Motion);
        Assert.Null(s.Touch);
        Assert.Equal(-1, s.BatteryPercent);
        Assert.True(PlayStationPad.TryParseDualShock4(r, out s, features: none with { Motion = true, Touchpad = true, GyroScale = 0.5f }));
        Assert.Equal(0x800, s.Motion!.Value.GyroX);
        Assert.True(s.Touch!.Value.First.Down);
    }

    [Fact]
    public void Ps4_Bluetooth_VollerBericht0x01()
    {
        var licensed = new PlayStationFeatures { Licensed = true, Motion = true };
        var r = Report((4, 0x08), (13, 0x10));
        Assert.True(PlayStationPad.TryParseDualShock4(r, out var s, bluetooth: true, licensed));
        Assert.Equal(0x1000, s.Motion!.Value.GyroX);
        // Nur der Grundbericht, von Windows mit Nullen aufgefüllt.
        Assert.True(PlayStationPad.TryParseDualShock4(Report((4, 0x08)), out s, bluetooth: true, licensed));
        Assert.Null(s.Motion);
    }

    [Fact]
    public void Ps5_AkkuUndTouchpadAnAndererStelle()
    {
        var f = PlayStationFeatures.For(Model(0x3285, 0x0D19), Capabilities(0x28, 0x42));
        var r = Report((7, 0x08), (29, 0x14), (31, 0x05), (32, 0x34), (33, 0x12), (34, 0x01), (35, 0x80));
        Assert.True(PlayStationPad.TryParseDualSense(r, out var s, features: f));
        Assert.Equal(45, s.BatteryPercent);
        Assert.True(s.Charging);
        Assert.Equal(new TouchPoint(true, 5, 0x234, 0x011), s.Touch!.Value.First);
        Assert.False(s.Touch.Value.Second.Down);
        r[1 + 29] = 0x1C; // meldet keinen Akku
        Assert.True(PlayStationPad.TryParseDualSense(r, out s, features: f));
        Assert.Equal(-1, s.BatteryPercent);
        Assert.False(s.Charging);
    }

    [Fact]
    public void Ps4_Ausgabe_AndererHersteller()
    {
        var usb = PlayStationPad.BuildDualShock4Output(bluetooth: false, 1, 2, 3, 4, 5, licensed: true);
        Assert.Equal(PlayStationPad.BuildDualShock4Output(bluetooth: false, 1, 2, 3, 4, 5), usb);
        var bt = PlayStationPad.BuildDualShock4Output(bluetooth: true, 1, 2, 3, 4, 5, licensed: true);
        Assert.Equal(32, bt.Length);
        Assert.Equal(usb[..28], bt[..28]);
        Assert.Equal(PlayStationPad.Crc32(0xA2, bt.AsSpan(0, 28)), BitConverter.ToUInt32(bt, 28));
    }

    // ---------- Funkempfänger ----------

    [Theory]
    [InlineData(ControllerKind.DualShock4, 9)]
    [InlineData(ControllerKind.DualSense, 11)]
    public void Funkempfaenger_StehenderZaehler_KeinController(ControllerKind kind, int counterAt)
    {
        var watch = new PlayStationDongleWatch(kind);
        for (int t = 0; t < 5000; t += 100)
            Assert.False(watch.Update(Report((counterAt, 7)), t)); // steht
        Assert.True(watch.Update(Report((counterAt, 8)), 5000));
        Assert.True(watch.Update(Report((counterAt, 8)), 5500));   // kurzer Stillstand zählt nicht
        Assert.False(watch.Update(Report((counterAt, 8)), 6000));
        Assert.True(watch.Update(Report((counterAt, 9)), 6100));   // wieder an
    }

    // ---------- DualSense: LEDs nach dem Verbinden ----------

    private static byte[] Enhanced(uint timestamp)
    {
        var r = new byte[78];
        r[0] = 0x31;
        BinaryPrimitives.WriteUInt32LittleEndian(r.AsSpan(2 + 27), timestamp);
        return r;
    }

    [Fact]
    public void LedReset_ErstNachDerAnimation_UndNurEinmal()
    {
        var reset = new DualSenseLedReset();
        Assert.False(reset.Update(Report(), 0)); // Grundbericht
        Assert.False(reset.Update(Enhanced(1_000_000), 10_000));
        Assert.False(reset.Update(Enhanced(10_199_999), 13_000));
        Assert.True(reset.Update(Enhanced(10_200_000), 13_100));
        Assert.False(reset.Update(Enhanced(10_300_000), 13_200));
    }

    [Fact]
    public void LedReset_OhneBrauchbarenZeitstempel_NachWartezeit()
    {
        var reset = new DualSenseLedReset();
        Assert.False(reset.Update(Enhanced(0), 1000));
        Assert.False(reset.Update(Enhanced(0), 5999));
        Assert.True(reset.Update(Enhanced(0), 6000));
    }

    [Fact]
    public void LedReset_Bericht()
    {
        var r = PlayStationPad.BuildDualSenseOutput(bluetooth: true, 0, 0, null, -1, firmwareHasImprovedRumble: true, resetLeds: true);
        Assert.Equal(0x08, r[2 + 1]);
        Assert.Equal(PlayStationPad.Crc32(0xA2, r.AsSpan(0, 74)), BitConverter.ToUInt32(r, 74));
    }
}
