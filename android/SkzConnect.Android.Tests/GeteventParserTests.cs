using SkzConnect.Android.Evdev;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Tests;

/// <summary>Geräteliste von <c>getevent -i</c> und Sprache des Helfers, der übernommene Controller liest.</summary>
public class GeteventParserTests
{
    private const string Xbox = """
        add device 1: /dev/input/event4
          bus:      0003
          vendor    045e
          product   02ea
          version   0301
          name:     "Microsoft X-Box One S pad"
          location: "usb-xhci-hcd.1.auto-1/input0"
          id:       ""
          version:  1.0.1
          events:
            KEY (0001): 0130* 0131  0133  0134  0136  0137  013a  013b 
                        013c  013d  013e 
            ABS (0003): 0000  : value -120, min -32768, max 32767, fuzz 16, flat 128, resolution 0
                        0001  : value 0, min -32768, max 32767, fuzz 16, flat 128, resolution 0
                        0002  : value 0, min 0, max 1023, fuzz 0, flat 0, resolution 0
                        0003  : value 0, min -32768, max 32767, fuzz 16, flat 128, resolution 0
                        0004  : value 0, min -32768, max 32767, fuzz 16, flat 128, resolution 0
                        0005  : value 0, min 0, max 1023, fuzz 0, flat 0, resolution 0
                        0010  : value 0, min -1, max 1, fuzz 0, flat 0, resolution 0
                        0011  : value 0, min -1, max 1, fuzz 0, flat 0, resolution 0
            FF  (0015): 0050  0051  0058  0059  005a  0060 
          input props:
            <none>

        """;

    private static string DualSense(int first) => $"""
        add device 2: /dev/input/event{first}
          bus:      0005
          vendor    054c
          product   0ce6
          version   8100
          name:     "DualSense Wireless Controller"
          location: "00:00:00:00:00:01"
          id:       "02:00:00:00:00:0a"
          version:  1.0.1
          events:
            KEY (0001): 0130  0131  0133  0134  0136  0137  0138  0139 
                        013a  013b  013c  013d  013e 
            ABS (0003): 0000  : value 128, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0001  : value 128, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0002  : value 0, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0003  : value 128, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0004  : value 128, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0005  : value 0, min 0, max 255, fuzz 0, flat 0, resolution 0
                        0010  : value 0, min -1, max 1, fuzz 0, flat 0, resolution 0
                        0011  : value 0, min -1, max 1, fuzz 0, flat 0, resolution 0
            FF  (0015): 0050 
          input props:
            <none>
        add device 3: /dev/input/event{first + 1}
          bus:      0005
          vendor    054c
          product   0ce6
          version   8100
          name:     "DualSense Wireless Controller Motion Sensors"
          location: "00:00:00:00:00:01"
          id:       "02:00:00:00:00:0a"
          version:  1.0.1
          events:
            ABS (0003): 0000  : value 0, min -32768, max 32767, fuzz 16, flat 0, resolution 8192
                        0001  : value 8192, min -32768, max 32767, fuzz 16, flat 0, resolution 8192
                        0002  : value 0, min -32768, max 32767, fuzz 16, flat 0, resolution 8192
                        0003  : value 0, min -2097152, max 2097152, fuzz 16, flat 0, resolution 1024
                        0004  : value 0, min -2097152, max 2097152, fuzz 16, flat 0, resolution 1024
                        0005  : value 0, min -2097152, max 2097152, fuzz 16, flat 0, resolution 1024
            MSC (0004): 0005 
          input props:
            INPUT_PROP_ACCELEROMETER
        """;

    private const string OwnPad = """
        add device 4: /dev/input/event9
          bus:      0005
          vendor    045e
          product   02fd
          version   0903
          name:     "SKZ Connect Spieler 1"
          location: ""
          id:       ""
          version:  1.0.1
          events:
            KEY (0001): 0130  0131  0133  0134  0136  0137  013a  013b 
                        013c  013d  013e 
            ABS (0003): 0000  : value 0, min 0, max 65535, fuzz 255, flat 4095, resolution 0
                        0001  : value 0, min 0, max 65535, fuzz 255, flat 4095, resolution 0
        """;

    [Fact]
    public void Geraeteliste_LiestAlleAngaben()
    {
        var d = Assert.Single(GeteventParser.Parse(Xbox.ReplaceLineEndings("\r\n")));
        Assert.Equal("/dev/input/event4", d.Info.Path);
        Assert.Equal((0x0003, 0x045E, 0x02EA, 0x0301), (d.Info.Bus, d.Info.Vendor, d.Info.Product, d.Info.Version));
        Assert.Equal("Microsoft X-Box One S pad", d.Info.Name);
        Assert.Equal("usb-xhci-hcd.1.auto-1/input0", d.Info.Phys);
        Assert.Equal("", d.Info.Uniq);
        Assert.Equal(11, d.Info.Keys.Count);
        Assert.Contains(0x13E, d.Info.Keys);
        Assert.Equal([0x130], d.Pressed);
        Assert.Equal(8, d.Info.Axes.Count);
        Assert.Equal(new EvdevAxis(-32768, 32767, -120), d.Info.Axes[0]);
        Assert.True(d.Info.Rumble);
    }

    [Fact]
    public void Controller_WerdenErkanntUndZusammengefasst_EigenerNicht()
    {
        var devices = GeteventParser.Parse(string.Join("\n", Xbox, DualSense(5), OwnPad));
        Assert.Equal(4, devices.Count);
        var found = EvdevControllers.Find(devices.Select(d => d.Info));
        Assert.Equal([ControllerKind.XboxController, ControllerKind.DualSense], found.Select(c => c.Kind));
        Assert.Equal([EvdevRole.Gamepad, EvdevRole.Motion], found[1].Nodes.Select(n => n.Role));
        Assert.Equal("02:00:00:00:00:0A", found[1].Address, ignoreCase: true);
    }

    [Fact]
    public void UnbrauchbareAusgabe_LiefertNichts()
    {
        Assert.Empty(GeteventParser.Parse(""));
        Assert.Empty(GeteventParser.Parse("could not open /dev/input/event3, Permission denied\n  name:     \"x\"\n"));
    }

    [Fact]
    public void NameMitAnfuehrungszeichenUndHexziffern_BleibtText()
    {
        var d = Assert.Single(GeteventParser.Parse(Xbox.Replace("Microsoft X-Box One S pad", "Pad \"beef\" 0130")));
        Assert.Equal("Pad \"beef\" 0130", d.Info.Name);
        Assert.Equal(11, d.Info.Keys.Count);
    }

    /// <summary>Vom Helfer bis zum Spiel: Taste und Stick kommen mit der Belegung des aktiven Profils an.</summary>
    [Fact]
    public void Ereignisse_LaufenBisZurBelegung()
    {
        var controller = Assert.Single(EvdevControllers.Find(GeteventParser.Parse(Xbox).Select(d => d.Info)));
        var decoder = new EvdevDecoder(controller);
        Assert.False(Feed([0, 1, 0x30, 0x01, 1, 0, 0, 0]));       // BTN_SOUTH gedrückt
        Assert.False(Feed([0, 3, 0, 0, 0xFF, 0x7F, 0, 0]));       // ABS_X = 32767
        Assert.True(Feed([0, 0, 0, 0, 0, 0, 0, 0]));              // Bericht vollständig

        var settings = new Settings();
        var profile = ProfileEdit(settings);
        settings.NamedProfiles = [profile];
        settings.DetectedProfile = profile.Name;
        var gamepad = Mapping.Evaluate(Mapping.Normalize(decoder.State, decoder.Calibration), settings).Gamepad;
        Assert.Equal(XButtons.Y, gamepad.Buttons);
        Assert.True(gamepad.LeftX > 32000);

        bool Feed(byte[] block)
        {
            var r = EvdevHelperProtocol.Read(block);
            return decoder.Process(controller.Nodes[r.Device].Info.Path, r.Type, r.Code, r.Value);
        }

        static NamedProfile ProfileEdit(Settings s)
        {
            var copy = Profiles.ProfileEdit.CopyOfStandard(s, "Spiel", "com.example.game");
            var bottom = ControllerButtons.For(ControllerKind.XboxController)
                .First(b => Mapping.ActionFor(b, ControllerKind.XboxController, s, null, false).ToString() == "A");
            return Profiles.ProfileEdit.WithAction(copy, ControllerKind.XboxController, bottom, "Y");
        }
    }

    [Fact]
    public void Helferbefehle_NennenTastenUndPfad()
    {
        Assert.Equal("0 g 304,305 /dev/input/event4\n", EvdevHelperProtocol.Open(0, "/dev/input/event4", grab: true, [304, 305]));
        Assert.Equal("1 r - /dev/input/event5\n", EvdevHelperProtocol.Open(1, "/dev/input/event5", grab: false, []));
        Assert.Equal(new EvdevRecord(2, 3, 0x0102, -2), EvdevHelperProtocol.Read([2, 3, 0x02, 0x01, 0xFE, 0xFF, 0xFF, 0xFF]));
        Assert.Contains("CLASSPATH='/data/app/x/base.apk' exec app_process", EvdevHelperProtocol.Command("/data/app/x/base.apk")[2]);
    }

    /// <summary>Klasse, Paket und Meldungen stehen zweimal im Code – in Java und in C#.</summary>
    [Fact]
    public void HelferInJava_PasstZurAppSeite()
    {
        string java = File.ReadAllText(Path.Combine(RepoRoot(), "android", "SkzConnect.Android", "Evdev", "EvdevHelper.java"));
        Assert.Contains("package com.devcatskz.skzconnect;", java);
        Assert.Contains("class EvdevHelper ", java);
        Assert.EndsWith("com.devcatskz.skzconnect.EvdevHelper", EvdevHelperProtocol.Command("x")[2]);
        Assert.Contains($"STATUS = 0x{EvdevHelperProtocol.StatusType:X}, OPENED = {EvdevHelperProtocol.StatusOpened}, GRABBED = {EvdevHelperProtocol.StatusGrabbed}, "
            + $"GONE = {EvdevHelperProtocol.StatusGone}, OPEN_FAILED = {EvdevHelperProtocol.StatusOpenFailed}, GRAB_FAILED = {EvdevHelperProtocol.StatusGrabFailed};", java);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "THIRD-PARTY-NOTICES.md")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("Repository nicht gefunden");
    }
}
