using Switch2Pro.Protocol;
using Xunit;

namespace Switch2Pro.Protocol.Tests;

public class GamepadDatabaseTests
{
    private static GamepadId Windows(ushort vendor, ushort product) => new(3, vendor, product, 0);

    [Fact]
    public void Mitgelieferte_Datei_ist_vollständig_lesbar()
    {
        Assert.True(GamepadDatabase.Count > 1000);
        foreach (string line in GamepadDatabase.Lines)
            Assert.NotNull(GamepadDatabase.Parse(line));
    }

    [Theory]
    [InlineData(0x18D1, 0x9400)] // Google Stadia
    [InlineData(0x046D, 0xC216)] // Logitech F310 (DirectInput)
    [InlineData(0x046D, 0xC219)] // Logitech F710 (DirectInput)
    [InlineData(0x2DC8, 0x6000)] // 8BitDo SF30 Pro
    public void Gewünschte_Gamepads_sind_bekannt(int vendor, int product)
    {
        var mapping = GamepadDatabase.Find(GamepadPlatform.Windows, Windows((ushort)vendor, (ushort)product));
        Assert.NotNull(mapping);
        foreach (var element in (PadElement[])[PadElement.A, PadElement.B, PadElement.X, PadElement.Y, PadElement.Start, PadElement.LeftX, PadElement.RightY])
            Assert.True(mapping.Has(element), element.ToString());
        Assert.True(GamepadDatabase.Knows(GamepadPlatform.Linux, (ushort)vendor, (ushort)product));
    }

    [Fact]
    public void Unbekanntes_Gerät() => Assert.Null(GamepadDatabase.Find(GamepadPlatform.Windows, Windows(0x1234, 0xFFF0)));

    [Fact]
    public void Kennung_wird_gelesen()
    {
        Assert.True(GamepadDatabase.TryReadId("050000005e040000130b000017050000,Xbox", out var id));
        Assert.Equal(new GamepadId(5, 0x045E, 0x0B13, 0x0517), id);
        Assert.False(GamepadDatabase.TryReadId("xinput,*", out _));
        Assert.False(GamepadDatabase.TryReadId("03000000ffff00000000000000000000,", out _) && id.Vendor == 0);
    }

    [Fact]
    public void Genaue_Kennung_hat_Vorrang_und_unpassende_Einträge_werden_übergangen()
    {
        // PS3-Controller: je nach Treiber (Version 0x8111 bzw. 0x0111) ganz andere Tastennummern.
        var driver = GamepadDatabase.Find(GamepadPlatform.Linux, new GamepadId(3, 0x054C, 0x0268, 0x8111));
        var plain = GamepadDatabase.Find(GamepadPlatform.Linux, new GamepadId(3, 0x054C, 0x0268, 0x0111));
        Assert.Contains(new PadBinding(PadElement.A, new PadSource(PadSourceKind.Button, 0)), driver!.Bindings);
        Assert.Contains(new PadBinding(PadElement.A, new PadSource(PadSourceKind.Button, 14)), plain!.Bindings);
        Assert.Null(GamepadDatabase.Find(GamepadPlatform.Linux, new GamepadId(3, 0x054C, 0x0268, 0x8111), _ => false));
    }

    [Theory]
    [InlineData("b3", PadSourceKind.Button, 3, 0, false, 0)]
    [InlineData("a2", PadSourceKind.Axis, 2, 0, false, 0)]
    [InlineData("+a2", PadSourceKind.Axis, 2, 1, false, 0)]
    [InlineData("-a5~", PadSourceKind.Axis, 5, -1, true, 0)]
    [InlineData("h0.4", PadSourceKind.Hat, 0, 0, false, 4)]
    public void Quellen(string text, PadSourceKind kind, int index, int half, bool inverted, int mask)
    {
        Assert.True(PadSource.TryParse(text, out var source));
        Assert.Equal(new PadSource(kind, index, half, inverted, mask), source);
    }

    [Theory]
    [InlineData("")]
    [InlineData("b")]
    [InlineData("x1")]
    [InlineData("h0")]
    [InlineData("h.1")]
    [InlineData("b99999")]
    public void Ungültige_Quellen(string text) => Assert.False(PadSource.TryParse(text, out _));

    private static readonly GamepadMapping Mapping = GamepadDatabase.Parse(
        "03000000341200000100000000000000,Test,a:b0,b:b1,x:b2,y:b3,leftx:a0,lefty:a1,rightx:a2~,lefttrigger:a3,righttrigger:+a4," +
        "dpup:h0.1,dpleft:-a5,paddle1:b4,misc1:b5,-righty:b6,+righty:b7,platform:Windows,")!;

    private static ControllerState Decode(int button = -1, params float[] axes)
    {
        var buttons = new bool[8];
        if (button >= 0)
            buttons[button] = true;
        return Mapping.Decode(buttons, axes, [0]);
    }

    [Theory]
    [InlineData(0, ProButtons.B)]
    [InlineData(1, ProButtons.A)]
    [InlineData(2, ProButtons.Y)]
    [InlineData(3, ProButtons.X)]
    [InlineData(4, ProButtons.GR)]
    [InlineData(5, ProButtons.Capture)]
    public void Tasten_nach_Lage(int button, ProButtons expected) => Assert.Equal(expected, Decode(button, 0, 0, 0, -1, 0, 0).Buttons);

    [Fact]
    public void Achsen_und_Trigger()
    {
        var rest = Decode(-1, 0, 0, 0, -1, 0, 0);
        Assert.Equal((2048, 2048, 2048, 2048, 0, 0), (rest.LeftX, rest.LeftY, rest.RightX, rest.RightY, rest.LeftTrigger, rest.RightTrigger));
        var s = Decode(-1, 1, 1, 1, 1, 0.5f, -1);
        Assert.Equal((4095, 1, 1), (s.LeftX, s.LeftY, s.RightX)); // Y unten = klein, RightX umgekehrt
        Assert.Equal((255, 128), (s.LeftTrigger, s.RightTrigger));
        Assert.Equal(ProButtons.ZL | ProButtons.ZR | ProButtons.Left, s.Buttons);
        Assert.Equal(4095, Decode(6, 0, 0, 0, -1, 0, 0).RightY); // Taste lenkt den Stick aus
        Assert.Equal(1, Decode(7, 0, 0, 0, -1, 0, 0).RightY);
        Assert.Equal(ProButtons.Up, Mapping.Decode([], [0, 0, 0, -1, 0, 0], [1 | 2]).Buttons);
    }

    [Fact]
    public void Nur_digitale_Trigger_liefern_keinen_Analogwert()
    {
        var m = GamepadDatabase.Parse("03000000341200000100000000000000,Test,a:b0,lefttrigger:b1,righttrigger:b2,platform:Windows,")!;
        var s = m.Decode([false, true, false], [], []);
        Assert.Equal((-1, ProButtons.ZL), (s.LeftTrigger, s.Buttons));
        Assert.Equal(255, Switch2Pro.Protocol.Mapping.Evaluate(Switch2Pro.Protocol.Mapping.Normalize(s, GamepadMapping.Calibration), new Settings()).Gamepad.LeftTrigger);
    }

    // ---------- Windows: Reihenfolge der HID-Felder ----------

    private static HidPadValue Axis(ushort usage, int max = 255, ushort page = 1) => new(page, usage, 0, max, 8);

    [Fact]
    public void Stadia_zählt_Gaspedal_und_Bremse_mit()
    {
        // Reihenfolge im Bericht: Steuerkreuz, X, Y, Z, Rz, Bremse, Gaspedal – SDL zählt X, Y, Gas, Z, Rz, Bremse.
        var layout = new HidGamepadLayout([new(1, 0x39, 0, 7, 4), Axis(0x30), Axis(0x31), Axis(0x32), Axis(0x35), Axis(0xC5, page: 2), Axis(0xC4, page: 2)]);
        Assert.Equal((6, 1), (layout.AxisCount, layout.HatCount));
        var mapping = GamepadDatabase.Find(GamepadPlatform.Windows, Windows(0x18D1, 0x9400), m => layout.Fits(m, 15))!;
        Assert.False(mapping.HasAnalogTriggers);
        mapping = layout.WithAnalogTriggers(mapping);
        var axes = new float[6];
        var hats = new byte[1];
        foreach (var (index, raw) in ((int, uint)[])[(0, 2), (1, 128), (2, 128), (3, 255), (4, 0), (5, 255), (6, 0)])
            layout.Set(index, raw, axes, hats);
        var s = mapping.Decode(new bool[15], axes, hats);
        Assert.Equal((4095, 4095, 255, 0), (s.RightX, s.RightY, s.LeftTrigger, s.RightTrigger));
        Assert.Equal(ProButtons.Right | ProButtons.ZL, s.Buttons);
    }

    [Fact]
    public void HID_Rohwerte()
    {
        Assert.Equal(-1f, HidGamepadLayout.Normalize(0x8000, new(1, 0x30, -32768, 32767, 16)));
        Assert.Equal(1f, HidGamepadLayout.Normalize(0x7FFF, new(1, 0x30, -32768, 32767, 16)));
        Assert.Equal(1f, HidGamepadLayout.Normalize(0xFFFF, new(1, 0x30, 0, -1, 16))); // FF FF als −1 gelesen
        var hat = new HidPadValue(1, 0x39, 0, 7, 4);
        Assert.Equal([1, 3, 2, 6, 4, 12, 8, 9, 0, 0], Enumerable.Range(0, 10).Select(i => (int)HidGamepadLayout.Hat((uint)i, hat)));
        Assert.Equal((0, 1), (HidGamepadLayout.Hat(0, hat with { LogicalMin = 1, LogicalMax = 8 }), HidGamepadLayout.Hat(1, hat with { LogicalMin = 1, LogicalMax = 8 })));
        Assert.Equal(2, HidGamepadLayout.Hat(1, hat with { LogicalMax = 3 }));
    }

    // ---------- Belegung wirkt auf Trigger (Xbox und andere) ----------

    [Theory]
    [InlineData(ControllerKind.XboxController)]
    [InlineData(ControllerKind.Gamepad)]
    public void Trigger_lassen_sich_umbelegen(ControllerKind kind)
    {
        var settings = new Settings();
        var state = XboxPad.FromXInput(0, 200, 0, 0, 0, 0, 0) with { Kind = kind };
        var input = Switch2Pro.Protocol.Mapping.Normalize(state, XboxPad.Calibration);
        Assert.InRange(Switch2Pro.Protocol.Mapping.Evaluate(input, settings).Gamepad.LeftTrigger, 180, 220); // dosiert, nicht voll
        settings.Profiles[kind] = new() { [ProButtons.ZL] = "A" };
        var g = Switch2Pro.Protocol.Mapping.Evaluate(input, settings).Gamepad;
        Assert.Equal((XButtons.A, 0), (g.Buttons, g.LeftTrigger));
    }
}
