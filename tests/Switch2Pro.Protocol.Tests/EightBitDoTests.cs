using System.Buffers.Binary;
using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

/// <summary>8BitDo-Controller mit eigenem Berichtsformat und Vibration der Logitech-Gamepads.</summary>
public sealed class EightBitDoTests
{
    private const ushort Sn30Pro = 0x6001, Pro2 = 0x6003, Ultimate2 = 0x6012, Ultimate2Bt = 0x6011, Ultimate3 = 0x202F, Ultimate3CPlus = 0x2067;
    private static readonly EightBitDoFeatures All = new(true, true, true);

    private static byte[] Report(int length = 34, Action<byte[]>? change = null)
    {
        var r = new byte[length];
        r[0] = 0x04;
        r[1] = 0x0F;
        r[2] = r[3] = r[4] = r[5] = 0x7F;
        change?.Invoke(r);
        return r;
    }

    private static ControllerState Parse(ushort product, byte[] report, EightBitDoFeatures? features = null)
    {
        Assert.True(EightBitDo.TryParse(report, EightBitDo.Mapping(product), features ?? All, out var state));
        return state;
    }

    [Fact]
    public void Ruhelage()
    {
        var s = Parse(Pro2, Report());
        Assert.Equal((ControllerKind.Gamepad, ProButtons.None), (s.Kind, s.Buttons));
        Assert.Equal((2048, 2048, 2048, 2048), (s.LeftX, s.LeftY, s.RightX, s.RightY));
        Assert.Equal((0, 0), (s.LeftTrigger, s.RightTrigger));
        Assert.Equal(-1, s.BatteryPercent);
    }

    [Theory]
    [InlineData(Pro2, 8, 0x01, ProButtons.A)] // A liegt rechts
    [InlineData(Pro2, 8, 0x02, ProButtons.B)]
    [InlineData(Ultimate2, 8, 0x01, ProButtons.B)] // A liegt unten
    [InlineData(Ultimate2, 8, 0x02, ProButtons.A)]
    [InlineData(Ultimate2, 8, 0x08, ProButtons.Y)]
    [InlineData(Ultimate2, 8, 0x10, ProButtons.X)]
    [InlineData(Pro2, 8, 0x40, ProButtons.L)]
    [InlineData(Pro2, 8, 0x80, ProButtons.R)]
    [InlineData(Pro2, 9, 0x04, ProButtons.Minus)]
    [InlineData(Pro2, 9, 0x08, ProButtons.Plus)]
    [InlineData(Pro2, 9, 0x10, ProButtons.Home)]
    [InlineData(Pro2, 9, 0x20, ProButtons.LeftStick)]
    [InlineData(Pro2, 9, 0x40, ProButtons.RightStick)]
    [InlineData(Pro2, 8, 0x20, ProButtons.GL)]
    [InlineData(Pro2, 8, 0x04, ProButtons.GR)]
    [InlineData(Ultimate2, 10, 0x01, ProButtons.GL)]
    [InlineData(Ultimate2, 10, 0x02, ProButtons.GR)]
    [InlineData(Ultimate3, 9, 0x80, ProButtons.Capture)]
    [InlineData(Sn30Pro, 1, 0, ProButtons.Up)]
    [InlineData(Sn30Pro, 1, 3, ProButtons.Down | ProButtons.Right)]
    [InlineData(Sn30Pro, 1, 7, ProButtons.Up | ProButtons.Left)]
    public void Tasten(ushort product, int at, byte value, ProButtons expected) =>
        Assert.Equal(expected, Parse(product, Report(change: r => r[at] = value)).Buttons);

    /// <summary>Volles Format und Datenbank dürfen sich nicht widersprechen: dieselbe Taste, dieselbe Nummer.</summary>
    [Theory]
    [InlineData((ushort)0x6000)]
    [InlineData((ushort)0x6100)]
    [InlineData((ushort)0x6001)]
    [InlineData((ushort)0x6101)]
    [InlineData((ushort)0x6003)]
    [InlineData((ushort)0x6006)]
    [InlineData((ushort)0x6009)]
    [InlineData((ushort)0x6012)]
    public void Tastennummern_WieInDerDatenbank(ushort product)
    {
        var known = GamepadDatabase.Find(GamepadPlatform.Windows, new GamepadId(3, EightBitDo.VendorId, product, 0));
        Assert.NotNull(known);
        var own = EightBitDo.Mapping(product).Bindings.ToDictionary(b => b.Element, b => b.Source);
        // Home meldet das volle Format bei allen Modellen an derselben Stelle; Trigger und Achsen zählen anders.
        foreach (var b in known.Bindings.Where(b => b.Source.Kind == PadSourceKind.Button && b.Element is not (PadElement.Guide or PadElement.LeftTrigger or PadElement.RightTrigger)))
            Assert.Equal(b.Source, own[b.Element]);
    }

    [Fact]
    public void SticksUndTrigger()
    {
        var s = Parse(Pro2, Report(change: r => (r[2], r[3], r[4], r[5], r[6], r[7]) = (0xFF, 0x00, 0x00, 0xFF, 0x40, 0xFF)));
        Assert.Equal((4095, 4095, 1, 1), (s.LeftX, s.LeftY, s.RightX, s.RightY)); // oben ist der kleinste Rohwert
        Assert.Equal((255, 0x40), (s.LeftTrigger, s.RightTrigger));
        Assert.Equal(ProButtons.ZL | ProButtons.ZR, s.Buttons);
    }

    [Fact]
    public void NurTriggerTaste_GiltAlsGanzGedrueckt()
    {
        var s = Parse(Sn30Pro, Report(change: r => r[9] = 0x01));
        Assert.Equal((255, 0, ProButtons.ZL), (s.LeftTrigger, s.RightTrigger, s.Buttons));
    }

    [Fact]
    public void Bewegung()
    {
        var s = Parse(Pro2, Report(change: r =>
        {
            short[] values = [100, 200, 4096, 10, -20, 30];
            for (int i = 0; i < values.Length; i++)
                BinaryPrimitives.WriteInt16LittleEndian(r.AsSpan(15 + i * 2), values[i]);
        }));
        Assert.Equal(new Motion(-200, 100, 4096, 20, 10, 30), s.Motion);
        Assert.Null(Parse(Pro2, Report(), All with { Motion = false }).Motion);
        Assert.Null(Parse(Pro2, Report(length: 26)).Motion); // zu kurz
        // Kleinster Rohwert läuft beim Umkehren nicht über.
        Assert.Equal(short.MaxValue, Parse(Pro2, Report(change: r => r[18] = 0x80)).Motion!.Value.AccelX);
    }

    [Theory]
    [InlineData(0x32, 50, false)]
    [InlineData(0xB2, 50, true)]
    [InlineData(0xE4, 100, false)] // voll, Kabel steckt
    [InlineData(0x00, -1, false)]
    [InlineData(0x7F, -1, false)]
    public void Akku(byte raw, int percent, bool charging)
    {
        var s = Parse(Pro2, Report(change: r => r[14] = raw));
        Assert.Equal((percent, charging), (s.BatteryPercent, s.Charging));
        Assert.Equal(-1, Parse(Pro2, Report(change: r => r[14] = raw), All with { Battery = false }).BatteryPercent);
    }

    [Fact]
    public void FremdeUndKurzeBerichte_WerdenAbgelehnt()
    {
        var mapping = EightBitDo.Mapping(Pro2);
        for (int n = 0; n < 10; n++)
            Assert.False(EightBitDo.TryParse(new byte[n], mapping, All, out _));
        Assert.False(EightBitDo.TryParse(Report(change: r => r[0] = 0x02), mapping, All, out _));
        Assert.True(EightBitDo.TryParse(Report(length: 10), mapping, All, out _));
    }

    [Fact]
    public void Faehigkeiten_JeNachModellUndFirmware()
    {
        Assert.Equal(All, EightBitDo.Features(Pro2, new byte[64], 64));
        Assert.False(EightBitDo.Features(Pro2, [], 64).Any); // alte Firmware antwortet nicht
        Assert.Equal(All, EightBitDo.Features(Ultimate2, [], 34));
        Assert.False(EightBitDo.Features(Ultimate2, [], 12).Any);
        Assert.Equal(All, EightBitDo.Features(Ultimate2Bt, [], 34));
        Assert.Equal(All with { Motion = false }, EightBitDo.Features(Ultimate3CPlus, [], 64));
        Assert.Equal(All with { Rumble = false }, EightBitDo.Features(Ultimate3, [0x30, 0, 0, 0, 1], 64));
        Assert.Equal(All with { Motion = false }, EightBitDo.Features(Ultimate3, [0x30, 0, 0, 1, 0], 64));
        Assert.Equal((byte?)0x06, EightBitDo.FeatureReport(Pro2));
        Assert.Null(EightBitDo.FeatureReport(Ultimate2));
        Assert.Null(EightBitDo.Name(EightBitDo.VendorId, 0x301D)); // Ultimate 2C: keine Zusatzfunktionen
        Assert.Null(EightBitDo.Name(0x046D, Pro2));
    }

    [Fact]
    public void Vibration()
    {
        Assert.Equal([0x05, 0xC0, 0x40, 0x00, 0x00], EightBitDo.Rumble(0xC0, 0x40));
        Assert.Equal([0x00, 0x51, 0x00, 0x40, 0x00, 0xC0, 0x00, 0x00], LogitechRumble.Report(0xC0, 0x40));
        Assert.Equal([0x00, 0xF3, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00], LogitechRumble.Report(0, 0));
        Assert.Equal(LogitechRumble.Length, LogitechRumble.Report(1, 1).Length);
        Assert.True(LogitechRumble.Supports(0x046D, 0xC219));
        Assert.False(LogitechRumble.Supports(0x046D, 0xC216)); // F310 hat keine Motoren
        Assert.False(LogitechRumble.Supports(0x2DC8, 0xC219));
    }
}
