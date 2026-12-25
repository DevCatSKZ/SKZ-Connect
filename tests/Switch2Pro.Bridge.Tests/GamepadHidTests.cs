using System.Buffers.Binary;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Bridge.Usb;

namespace Switch2Pro.Bridge.Tests;

/// <summary>Weitere Gamepads: welche HID-Geräte in Frage kommen und wie die HID-Beschreibung von Windows gelesen wird.</summary>
public sealed class GamepadHidTests
{
    [Theory]
    [InlineData(@"\\?\hid#vid_18d1&pid_9400&mi_00#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // Stadia am Kabel
    [InlineData(@"\\?\hid#{00001812-0000-1000-8000-00805f9b34fb}_dev_vid&0218d1_pid&9400_rev&0100_001122334455#9&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")]
    [InlineData(@"\\?\hid#vid_046d&pid_c216#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // Logitech F310 (Schalter auf D)
    [InlineData(@"\\?\hid#vid_2dc8&pid_6001#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // 8BitDo SN30 Pro
    [InlineData(@"\\?\hid#vid_2dc8&pid_2067#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // 8BitDo Ultimate 3C+ (nicht in der Datenbank)
    public void BekannteGamepads(string path) => Assert.True(GamepadHidLink.IsCandidate(path, out _));

    [Theory]
    [InlineData(@"\\?\hid#vid_045e&pid_028e&ig_00#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // läuft über XInput
    [InlineData(@"\\?\hid#vid_057e&pid_2009#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // eigenes Protokoll
    [InlineData(@"\\?\hid#vid_054c&pid_0ce6&mi_03#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")]
    [InlineData(@"\\?\hid#vid_046d&pid_c52b&mi_00#7&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}")] // Tastatur-Empfänger
    public void AndereGeraete_BleibenUnberuehrt(string path) => Assert.False(GamepadHidLink.IsCandidate(path, out _));

    [Theory]
    [InlineData(@"HID\VID_18D1&PID_9400&MI_00\7&1&0&0000")]
    [InlineData(@"HID\{00001812-0000-1000-8000-00805F9B34FB}_DEV_VID&0218D1_PID&9400_REV&0100_001122334455\9&1&0&0000")]
    [InlineData(@"HID\VID_2DC8&PID_6001\7&1&0&0000")]
    public void VersteckteGamepads_DuerfenFreigegebenWerden(string id) => Assert.True(HidHide.IsReleasable(id));

    private static byte[] Caps(ushort page, byte report, ushort min, ushort? max = null, int logicalMin = 0, int logicalMax = 1, ushort bits = 1, bool alias = false)
    {
        var c = new byte[72];
        BinaryPrimitives.WriteUInt16LittleEndian(c, page);
        c[2] = report;
        c[3] = alias ? (byte)1 : (byte)0;
        c[12] = max is null ? (byte)0 : (byte)1;
        BinaryPrimitives.WriteUInt16LittleEndian(c.AsSpan(18), bits);
        BinaryPrimitives.WriteInt32LittleEndian(c.AsSpan(40), logicalMin);
        BinaryPrimitives.WriteInt32LittleEndian(c.AsSpan(44), logicalMax);
        BinaryPrimitives.WriteUInt16LittleEndian(c.AsSpan(56), min);
        BinaryPrimitives.WriteUInt16LittleEndian(c.AsSpan(58), max ?? 0xFFFF); // ohne Bereich steht dort etwas anderes
        return c;
    }

    [Fact]
    public void Beschreibung_WirdGelesen()
    {
        var caps = HidGamepadReader.Parse([.. Caps(1, 3, 0x30, logicalMin: 1, logicalMax: 255, bits: 8), .. Caps(1, 3, 0x31, alias: true), .. Caps(9, 3, 1, 10)], 3);
        Assert.Equal(2, caps.Count);
        Assert.Equal((ushort)0x30, caps[0].UsageMax);
        Assert.Equal((byte)3, caps[0].ReportId);
        Assert.Equal((1, 255, 8), (caps[0].Value.LogicalMin, caps[0].Value.LogicalMax, caps[0].Value.BitSize));
        Assert.Equal((ushort)10, caps[1].UsageMax);
    }

    [Fact]
    public void Tasten_ZaehlenInDerReihenfolgeDerBeschreibung()
    {
        var order = HidGamepadReader.ButtonOrder(HidGamepadReader.Parse([.. Caps(9, 1, 17), .. Caps(9, 1, 1, 3), .. Caps(9, 1, 2)], 3));
        Assert.Equal([(ushort)17, (ushort)1, (ushort)2, (ushort)3], order.OrderBy(o => o.Value).Select(o => o.Key));
    }

    [Fact]
    public void StadiaVibration_GrosserMotorZuerst() =>
        Assert.Equal([0x05, 0xFF, 0xFF, 0x40, 0x40], GamepadHidLink.StadiaRumble(0xFF, 0x40, 5));
}
