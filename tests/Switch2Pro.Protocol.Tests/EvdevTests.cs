using Switch2Pro.Protocol;
using Xunit;

namespace Switch2Pro.Protocol.Tests;

/// <summary>Controller an den Eingabegeräten des Linux-Kernels (Kodi/Linux, Android).</summary>
public class EvdevTests
{
    private const int Key = 1, Abs = 3;
    private static readonly int[] DriverKeys = [0x130, 0x131, 0x133, 0x134, 0x136, 0x137, 0x138, 0x139, 0x13A, 0x13B, 0x13C, 0x13D, 0x13E];
    private static readonly int[] XpadKeys = [0x130, 0x131, 0x133, 0x134, 0x136, 0x137, 0x13A, 0x13B, 0x13C, 0x13D, 0x13E];
    private static readonly int[] PlainKeys = [.. Enumerable.Range(0x130, 15)];

    private static Dictionary<int, EvdevAxis> Axes(int min, int max, params int[] codes) =>
        codes.ToDictionary(c => c, c => c is 0x10 or 0x11 ? new EvdevAxis(-1, 1) : new EvdevAxis(min, max, (min + max + 1) / 2));

    private static EvdevInfo Info(int number, string name, ushort vendor = 0, ushort product = 0, int[]? keys = null, Dictionary<int, EvdevAxis>? axes = null,
        string uniq = "", string parent = "", string phys = "", ushort bus = 3, ushort version = 0) => new()
    {
        Path = $"/dev/input/event{number}", Name = name, Vendor = vendor, Product = product, Bus = bus, Version = version,
        Keys = (keys ?? []).ToHashSet(), Axes = axes ?? [], Uniq = uniq, Parent = parent, Phys = phys,
    };

    private static EvdevInfo DualSense(int number, string uniq = "aa:bb:cc:00:00:01", string name = "Sony Interactive Entertainment DualSense Wireless Controller", ushort product = 0x0CE6) =>
        Info(number, name, 0x054C, product, DriverKeys, new(Axes(0, 255, 0, 1, 3, 4, 0x10, 0x11)) { [2] = new(0, 255), [5] = new(0, 255) }, uniq);

    private static EvdevInfo Motion(int number, string uniq = "aa:bb:cc:00:00:01") =>
        Info(number, "DualSense Wireless Controller Motion Sensors", 0x054C, 0x0CE6, uniq: uniq,
            axes: new() { [0] = new(-32768, 32768, 0, 8192), [1] = new(-32768, 32768, 0, 8192), [2] = new(-32768, 32768, 0, 8192),
                [3] = new(-2097152, 2097152, 0, 1024), [4] = new(-2097152, 2097152, 0, 1024), [5] = new(-2097152, 2097152, 0, 1024) });

    private static EvdevInfo Touchpad(int number, string uniq = "aa:bb:cc:00:00:01") =>
        Info(number, "DualSense Wireless Controller Touchpad", 0x054C, 0x0CE6, [0x110, 0x14A], new() { [0] = new(0, 1919), [1] = new(0, 1079),
            [0x2F] = new(0, 1), [0x35] = new(0, 1919), [0x36] = new(0, 1079), [0x39] = new(0, 65535) }, uniq);

    private static ControllerState Press(EvdevDecoder d, string path, params (int Type, int Code, int Value)[] events)
    {
        foreach (var (type, code, value) in events)
            Assert.False(d.Process(path, type, code, value));
        Assert.True(d.Process(path, 0, 0, 0));
        return d.State;
    }

    [Fact]
    public void DualSense_mit_Sensoren_und_Touchpad_ist_ein_Controller()
    {
        var found = EvdevControllers.Find([DualSense(5), Motion(6), Touchpad(7), DualSense(9, "aa:bb:cc:00:00:02"), Motion(10, "aa:bb:cc:00:00:02")]);
        Assert.Equal(2, found.Count);
        Assert.Equal((ControllerKind.DualSense, "AA:BB:CC:00:00:01", 3), (found[0].Kind, found[0].Address, found[0].Nodes.Count));
        Assert.Equal("/dev/input/event10", found[1].Nodes[1].Info.Path);
    }

    [Fact]
    public void DualSense_Tasten_Sticks_Trigger()
    {
        var d = new EvdevDecoder(EvdevControllers.Find([DualSense(5)])[0]);
        const string p = "/dev/input/event5";
        Assert.Equal(ProButtons.B, Press(d, p, (Key, 0x130, 1)).Buttons);                       // Kreuz unten
        Assert.Equal(ProButtons.X, Press(d, p, (Key, 0x130, 0), (Key, 0x133, 1)).Buttons);      // Dreieck oben
        Assert.Equal(ProButtons.Y, Press(d, p, (Key, 0x133, 0), (Key, 0x134, 1)).Buttons);      // Viereck links
        var s = Press(d, p, (Key, 0x134, 0), (Abs, 0, 255), (Abs, 1, 0), (Abs, 2, 100), (Abs, 0x10, -1), (Abs, 0x11, 1));
        Assert.Equal((4095, 4095), (s.LeftX, s.LeftY));
        Assert.Equal(100, s.LeftTrigger);
        Assert.Equal(ProButtons.ZL | ProButtons.Left | ProButtons.Down, s.Buttons);
        Assert.Equal(ProButtons.ZL, Press(d, p, (Abs, 0x10, 0), (Abs, 0x11, 0)).Buttons);
    }

    [Fact]
    public void Bewegung_und_Touchpad_wie_im_Sony_Bericht()
    {
        var d = new EvdevDecoder(EvdevControllers.Find([DualSense(5), Motion(6), Touchpad(7)])[0]);
        var s = Press(d, "/dev/input/event6", (Abs, 1, 8192), (Abs, 3, 1024 * 100), (Abs, 5, 1024 * 10));
        Assert.Equal(4096, s.Motion!.Value.AccelZ);                    // flach: 1 g nach oben
        Assert.InRange(s.Motion.Value.GyroX, 1638, 1639);              // 100 °/s Nicken
        Assert.InRange(s.Motion.Value.GyroY, -164, -163);              // Sony Z → −Y
        s = Press(d, "/dev/input/event7", (Abs, 0x2F, 1), (Abs, 0x39, 3), (Abs, 0x35, 700), (Abs, 0x36, 500), (Key, 0x110, 1));
        Assert.Equal(new TouchPoint(true, 3, 700, 500), s.Touch!.Value.Second);
        Assert.False(s.Touch.Value.First.Down);
        Assert.Equal(TouchState.DualSenseHeight, s.Touch.Value.Height);
        Assert.True(s.Has(ProButtons.Capture));
        Assert.False(Press(d, "/dev/input/event7", (Abs, 0x39, -1)).Touch!.Value.Any);
    }

    [Fact]
    public void Xbox_am_Kabel_und_über_Bluetooth()
    {
        var wired = new EvdevInfo { Path = "/dev/input/event3", Name = "Microsoft X-Box One S pad", Vendor = 0x045E, Product = 0x02EA, Bus = 3, Phys = "usb-1/input0",
            Keys = XpadKeys.ToHashSet(), Axes = new Dictionary<int, EvdevAxis> { [0] = new(-32768, 32767), [1] = new(-32768, 32767), [3] = new(-32768, 32767), [4] = new(-32768, 32767),
                [2] = new(0, 1023), [5] = new(0, 1023), [0x10] = new(-1, 1), [0x11] = new(-1, 1) } };
        var ble = new EvdevInfo { Path = "/dev/input/event4", Name = "Xbox Wireless Controller", Vendor = 0x045E, Product = 0x0B13, Bus = 5, Version = 0x9999, Uniq = "aa:bb:cc:dd:ee:01",
            Keys = PlainKeys.Append(0xA7).ToHashSet(), Axes = new Dictionary<int, EvdevAxis> { [0] = new(0, 65535, 32768), [1] = new(0, 65535, 32768), [2] = new(0, 65535, 32768), [5] = new(0, 65535, 32768),
                [9] = new(0, 1023), [10] = new(0, 1023), [0x10] = new(-1, 1), [0x11] = new(-1, 1) } };
        var found = EvdevControllers.Find([wired, ble]);
        Assert.Equal([ControllerKind.XboxController, ControllerKind.XboxController], found.Select(f => f.Kind));
        Assert.Equal(["045E:02EA@usb-1/input0", "AA:BB:CC:DD:EE:01"], found.Select(f => f.Address));

        var d = new EvdevDecoder(found[0]);
        Assert.Equal((0, 2048), (d.State.LeftTrigger, d.State.LeftX));
        Assert.Equal(ProButtons.Y, Press(d, wired.Path, (Key, 0x133, 1)).Buttons); // BTN_X: links
        Assert.Equal((255, 1), (Press(d, wired.Path, (Abs, 5, 1023), (Abs, 4, 32767)).RightTrigger, d.State.RightY));

        d = new EvdevDecoder(found[1]);
        Assert.Equal(ProButtons.X, Press(d, ble.Path, (Key, 0x134, 1)).Buttons);
        var s = Press(d, ble.Path, (Key, 0x134, 0), (Abs, 2, 65535), (Abs, 10, 1023), (Key, 0xA7, 1));
        Assert.Equal((4095, 255, 0), (s.RightX, s.LeftTrigger, s.RightTrigger));
        Assert.True(s.Has(ProButtons.Capture));
    }

    [Fact]
    public void Andere_Gamepads_über_die_Datenbank()
    {
        // Google Stadia über Bluetooth: Bremse = LT (a5), Gaspedal = RT (a4), rechter Stick Z/RZ.
        var stadia = new EvdevInfo { Path = "/dev/input/event8", Name = "Stadia Controller", Vendor = 0x18D1, Product = 0x9400, Bus = 5, Version = 0x0100, Uniq = "aa:bb:cc:dd:ee:02",
            Keys = XpadKeys.Concat([0x2C0, 0x2C1, 0x2C2, 0x2C3, 0x72, 0x73]).ToHashSet(), Axes = new Dictionary<int, EvdevAxis> { [0] = new(1, 255, 128), [1] = new(1, 255, 128), [2] = new(1, 255, 128), [5] = new(1, 255, 128),
                [9] = new(0, 255), [10] = new(0, 255), [0x10] = new(-1, 1), [0x11] = new(-1, 1) } };
        var found = Assert.Single(EvdevControllers.Find([stadia]));
        Assert.Equal((ControllerKind.Gamepad, "Stadia Controller"), (found.Kind, found.Name));
        var d = new EvdevDecoder(found);
        var s = Press(d, stadia.Path, (Key, 0x133, 1), (Abs, 10, 255), (Abs, 5, 255));
        Assert.Equal(ProButtons.Y | ProButtons.ZL, s.Buttons);
        Assert.Equal((255, 1), (s.LeftTrigger, s.RightY));
        // Unbekanntes Gamepad und Nicht-Controller: nicht anfassen.
        Assert.Empty(EvdevControllers.Find([stadia with { Product = 0x1111 }, Info(1, "Tastatur", 0x046D, 0xC31C, [30, 31, 32]),
            Info(2, "Maus", 0x046D, 0xC077, [0x110, 0x111])]));
    }

    [Fact]
    public void Virtuelle_Controller_werden_nie_übernommen()
    {
        var xbox = Info(3, "Microsoft X-Box 360 pad", 0x045E, 0x028E, XpadKeys, Axes(-32768, 32767, 0, 1, 2, 3, 4, 5, 0x10, 0x11));
        Assert.Single(EvdevControllers.Find([xbox]));
        Assert.Empty(EvdevControllers.Find([
            xbox with { Phys = "skzconnect/player1" }, xbox with { Name = "SKZ Connect Spieler 1" }, xbox with { Bus = 6 },
            xbox with { Parent = "/sys/devices/virtual/input/input12" }, xbox with { Vendor = 0x28DE, Product = 0x11FF },
            xbox with { Vendor = 0x28DE, Product = 0x1205 }])); // Tasten des Steam Deck: Sache von Steam
        // Bluetooth LE läuft über uhid – das ist ein echtes Gerät.
        Assert.Single(EvdevControllers.Find([xbox with { Parent = "/sys/devices/virtual/misc/uhid/0005:045E:0B13.0001" }]));
    }

    // ---------- Wii ----------

    private static readonly int[] WiiKeys = [103, 105, 106, 108, 0x197, 0x19C, 0x101, 0x102, 0x130, 0x131, 0x13C];

    private static EvdevInfo Wii(int number, string part = "", string parent = "") => Info(number, "Nintendo Wii Remote" + part, 0x057E, 0x0306,
        part switch { "" => WiiKeys, " Nunchuk" => [0x132, 0x135], " Classic Controller" => [0x130, 0x131, 0x133, 0x134, 0x136, 0x137, 0x138, 0x139], _ => [] },
        part switch
        {
            " Nunchuk" => Axes(-120, 120, 0x10, 0x11),
            " Accelerometer" => Axes(-500, 500, 3, 4, 5),
            _ => [],
        }, parent: parent, bus: 5);

    [Theory]
    [InlineData("/sys/a", "/sys/b")]
    [InlineData("", "")] // Android: /sys nicht lesbar – nach Reihenfolge
    public void Wii_Teile_werden_der_richtigen_Fernbedienung_zugeordnet(string first, string second)
    {
        var found = EvdevControllers.Find([Wii(3, "", first), Wii(4, " Accelerometer", first), Wii(5, " IR", first), Wii(6, " Nunchuk", first),
            Wii(7, "", second), Wii(8, " Accelerometer", second)]);
        Assert.Equal(2, found.Count);
        Assert.Equal([3, 4, 6], found[0].Nodes.Select(n => n.Info.Number));
        Assert.Equal([7, 8], found[1].Nodes.Select(n => n.Info.Number));
        Assert.NotEqual("", found[0].Address);
    }

    [Fact]
    public void Wii_quer_und_mit_Nunchuk()
    {
        var core = Wii(3, "", "/sys/a");
        var d = new EvdevDecoder(EvdevControllers.Find([core, Wii(4, " Accelerometer", "/sys/a")])[0]);
        Assert.Equal(ProButtons.Left | ProButtons.B, Press(d, core.Path, (Key, 103, 1), (Key, 0x102, 1)).Buttons); // quer: hoch → links, 2 → unten
        Assert.Equal(new Motion(0, 0, 4096, 0, 0, 0), Press(d, "/dev/input/event4", (Abs, 5, 104)).Motion);

        d.Add(Wii(6, " Nunchuk", "/sys/a"), EvdevRole.WiiNunchuk);
        Assert.Equal(WiiExtension.Nunchuk, d.Extension);
        var s = Press(d, "/dev/input/event6", (Key, 0x135, 1), (Abs, 0x10, 100), (Abs, 0x11, -100));
        Assert.Equal(ProButtons.Up | ProButtons.B | ProButtons.ZL, s.Buttons);
        Assert.Equal((3648, 448), (s.LeftX, s.LeftY));
        Assert.Equal(1f, d.Calibration.Left.X.Normalize(s.LeftX));

        d.Remove("/dev/input/event6"); // abgezogen: nichts bleibt hängen
        Assert.Equal((WiiExtension.None, 2048), (d.Extension, d.State.LeftX));
        Assert.False(d.State.Has(ProButtons.ZL));
    }

    [Fact]
    public void Wii_U_Pro()
    {
        var pro = Info(3, "Nintendo Wii Remote Pro Controller", 0x057E, 0x0330, [.. DriverKeys, 0x220, 0x221, 0x222, 0x223], Axes(-1024, 1023, 0, 1, 3, 4), parent: "/sys/a");
        var found = Assert.Single(EvdevControllers.Find([pro]));
        Assert.Equal(ControllerKind.WiiUPro, found.Kind);
        var s = Press(new EvdevDecoder(found), pro.Path, (Key, 0x131, 1), (Key, 0x220, 1), (Abs, 1, -1000));
        Assert.Equal((ProButtons.A | ProButtons.Up, 3048), (s.Buttons, s.LeftY)); // oben
    }

    [Fact]
    public void Verlorene_Ereignisse_lassen_keine_Taste_hängen()
    {
        var d = new EvdevDecoder(EvdevControllers.Find([DualSense(5)])[0]);
        const string p = "/dev/input/event5";
        Press(d, p, (Key, 0x130, 1));
        d.Process(p, 0, 3, 0);           // SYN_DROPPED
        d.Process(p, Key, 0x131, 1);     // unvollständiger Bericht
        Assert.Equal(ProButtons.None, Press(d, p).Buttons);
        Assert.Equal(ProButtons.X, Press(d, p, (Key, 0x133, 1)).Buttons);
        Assert.False(d.Process("/dev/input/event99", Key, 0x130, 1));
    }
}
