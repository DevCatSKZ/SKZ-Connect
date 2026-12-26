using Switch2Pro.Protocol;
using static Switch2Pro.Bridge.GameControllers;

namespace Switch2Pro.Bridge.Tests;

public class GameControllersTests
{
    private const string Pro = @"HID\VID_057E&PID_2009\7&1&0&0000", Sony = @"HID\VID_054C&PID_0CE6&MI_03\8&2&0&0000";
    private static readonly HashSet<string> None = [];

    private static HashSet<string> Hidden(params string[] ids) => new(ids, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Verstecktes_Original_erscheint_nur_als_virtueller_Controller()
    {
        var scan = new Scan([new("Pro Controller", [Pro])], VirtualXbox: 1, VirtualPlayStation: 0);
        var seen = Build([new(0, "Lena", OutputMode.Xbox360, [Pro])], scan, Hidden(Pro.ToLowerInvariant()));
        Assert.Equal([new SeenController("Lena", SeenAs.Virtual, 0, OutputMode.Xbox360)], seen);
    }

    [Fact]
    public void Sichtbares_Original_neben_dem_virtuellen_ist_doppelt()
    {
        var scan = new Scan([new("Pro Controller", [Pro]), new("DualSense", [Sony])], 1, 0);
        var seen = Build([new(0, "Lena", OutputMode.Xbox360, [Pro.ToLowerInvariant()]), new(1, "Max", null, [Sony])], scan, None);
        Assert.Equal([SeenAs.Virtual, SeenAs.Duplicate, SeenAs.Original], seen.Select(s => s.As));
        Assert.Equal([0, 0, 1], seen.Select(s => s.Player));
    }

    [Fact]
    public void Fremde_Controller_werden_erkannt()
    {
        var scan = new Scan([new("DualSense", [Sony])], VirtualXbox: 2, VirtualPlayStation: 1);
        var seen = Build([new(0, "Lena", OutputMode.Xbox360, [])], scan, None);
        Assert.Equal([SeenAs.Virtual, SeenAs.Unmanaged, SeenAs.OtherProgram, SeenAs.OtherProgram], seen.Select(s => s.As));
    }

    [Fact]
    public void Xbox_ueber_XInput_erscheint_einmal()
    {
        const string xbox = @"USB\VID_045E&PID_0B12&IG_00\6&3&0&00";
        var scan = new Scan([new("Xbox Wireless Controller", [xbox])], 0, 0);
        var seen = Build([new(0, "Xbox", null, [], Native: true)], scan, None);
        Assert.Equal([new SeenController("Xbox", SeenAs.Original, 0)], seen);
    }

    [Fact]
    public void Teilweise_versteckt_ist_weiter_sichtbar()
    {
        var scan = new Scan([new("Xbox", ["A", "B"])], 0, 0);
        Assert.Single(Build([], scan, Hidden("A")));
        Assert.Empty(Build([], scan, Hidden("A", "B")));
    }

    [Fact]
    public void Aehnliche_Programme_werden_je_einmal_genannt() =>
        Assert.Equal(["BetterJoy", "DS4Windows"], SimilarPrograms.Find(["explorer", "ds4windows", "BetterJoyForCemu", "BetterJoy", "steam"]));

    [Fact]
    public void Liste_der_bekannten_Controller()
    {
        const string a = "AA:BB:CC:00:00:01", b = "AA:BB:CC:00:00:02", c = "AA:BB:CC:00:00:03", usb = @"HID:HID\VID_2DC8&PID_6012\1";
        var settings = new Settings
        {
            KnownControllers = [a, b],
            ControllerKinds = new() { [a] = ControllerKind.Pro2, [c] = ControllerKind.XboxController },
            ControllerNames = new() { [a] = "Lena" },
        };
        settings.SetConnectsAutomatically(usb, "8BitDo", automatic: false);
        var known = GameViewPage.KnownFor(settings, [(b.ToLowerInvariant(), "Pro Controller")]);
        Assert.Equal(["Pro Controller", "8BitDo", "Lena"], known.Select(k => k.Name)); // verbundene zuerst, Xbox gar nicht
        Assert.Equal([true, false, false], known.Select(k => k.Connected));
        Assert.Equal([true, false, true], known.Select(k => k.Automatic));
    }

    [Fact]
    public void Drei_Aktionen_werden_zusammengesetzt()
    {
        var (a, b) = (ButtonAction.Parse("A"), ButtonAction.Parse("Key:F5"));
        Assert.Equal("A", PressDialog.Combine(a, ButtonAction.Nothing, ButtonAction.Nothing));
        Assert.Equal("Multi:Short=A|Long=Key:F5", PressDialog.Combine(a, b, ButtonAction.Nothing));
    }

    [Fact]
    public void Texte_sind_in_jeder_Sprache_uebersetzt()
    {
        var texts = Enum.GetValues<SeenAs>().Select(a => GameViewPage.Describe(new SeenController("", a, null, OutputMode.DualShock4), null))
            .Concat(Enum.GetValues<GameViewReason>().Select(r => GameViewPage.Describe(new SeenController("", SeenAs.Virtual, 0, OutputMode.Xbox360), r)))
            .Concat(Enumerable.Range(0, 3).Select(n => GameViewPage.Summary(n, n))).Append(GameViewPage.Summary(1, 0)).ToList();
        foreach (string lang in Tr.Supported.Where(l => l != "de"))
            Assert.All(texts, text => Assert.True(Tr.HasOwnTranslation(text, lang), $"{lang}: {text}"));
    }
}
