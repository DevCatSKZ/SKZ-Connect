using System.Drawing;
using System.Reflection;
using System.Runtime.CompilerServices;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Tests;

/// <summary>
/// Einstellungsfenster und Reihenfolge-Leiste ohne Anzeige: Die Steuerelemente werden nur erzeugt, nie gezeigt.
/// Private Felder per Reflection, weil es dafür keinen anderen Zugang ohne Fenster und Controller gibt.
/// </summary>
[Collection(LanguageCollection.Name)]
public sealed class SettingsWindowTests
{
    private const BindingFlags Any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    private static T Get<T>(object target, string field) => (T)target.GetType().GetField(field, Any)!.GetValue(target)!;

    private static void Set(object target, string field, object value) => target.GetType().GetField(field, Any)!.SetValue(target, value);

    /// <summary>WinForms verlangt einen STA-Thread; Fehler von dort an den Test weitergeben.</summary>
    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception e) { error = e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(error);
    }

    /// <summary>Spieler nur mit dem, was die Leiste liest (Platz, Controller) – ohne virtuellen Controller.</summary>
    private static Player FakePlayer(int index, int number)
    {
        var player = (Player)RuntimeHelpers.GetUninitializedObject(typeof(Player));
        Set(player, "_gate", new object());
        Set(player, "_links", new List<IControllerLink> { new DemoLink(ControllerKind.Pro2, number) });
        SetIndex(player, index);
        return player;
    }

    private static void SetIndex(Player player, int index) => Set(player, "<Index>k__BackingField", index);

    /// <summary>Im Hintergrund seltener zeichnen – dort läuft meist gerade ein Spiel.</summary>
    [Fact]
    public void LiveAnzeige_ImHintergrundGedrosselt()
    {
        Assert.Equal(16, SettingsForm.LiveInterval(active: true, covered: true));
        Assert.Equal(100, SettingsForm.LiveInterval(active: false, covered: false));
        Assert.Equal(1000, SettingsForm.LiveInterval(active: false, covered: true));
    }

    [Fact]
    public void OrderBarFollowsSwapOfControllersWithTheSameName() => Sta(() =>
    {
        var settings = new Settings();
        Player a = FakePlayer(0, 1), b = FakePlayer(1, 2);
        using var bar = new PlayerOrderBar((_, _) => { }) { Width = 900, Visible = false };
        bar.SetPlayers([a, b], settings);
        SetIndex(a, 1);
        SetIndex(b, 0);
        bar.SetPlayers([b, a], settings);
        Assert.Equal([b, a], Get<List<(Player Player, string Name)>>(bar, "_players").Select(p => p.Player));
    });

    [Fact]
    public void OrderBarWorksWithKeyboardAndScreenReader() => Sta(() =>
    {
        var moves = new List<(Player, int)>();
        Player a = FakePlayer(0, 1), b = FakePlayer(1, 2), c = FakePlayer(2, 3);
        using var bar = new PlayerOrderBar((p, target) => moves.Add((p, target))) { Width = 900, Visible = false };
        bar.SetPlayers([a, b, c], new Settings());
        void Key(Keys key) => typeof(PlayerOrderBar).GetMethod("OnKeyDown", Any)!.Invoke(bar, [new KeyEventArgs(key)]);
        Key(Keys.Enter);                            // › beim ersten
        Key(Keys.Right);
        Key(Keys.Space);                            // ‹ beim zweiten
        Assert.Equal([(a, 1), (b, 0)], moves);
        var access = bar.AccessibilityObject;
        Assert.Equal(4, access.GetChildCount());    // zwei Pfeile in der Mitte, je einer außen
        Assert.EndsWith(": " + Tr.T("Spieler 2"), access.GetChild(3)!.Name);
        access.GetChild(3)!.DoDefaultAction();
        Assert.Equal((c, 1), moves[^1]);
    });

    [Fact]
    public void OrderBarReturnsAfterSingleControllerView() => Sta(() =>
    {
        var settings = new Settings();
        Player a = FakePlayer(0, 1), b = FakePlayer(1, 2);
        using var bar = new PlayerOrderBar((_, _) => { }) { Width = 900, Visible = false };
        bar.SetPlayers([a, b], settings);
        Assert.True(bar.Visible);
        bar.Filtered = true;
        bar.SetPlayers([a, b], settings);
        Assert.False(bar.Visible);
        bar.Filtered = false;
        Assert.True(bar.Visible);
        bar.SetPlayers([a], settings);
        Assert.False(bar.Visible);
    });

    [Fact]
    public void ResetKeepsControllersAndMeasuredValues()
    {
        var axis = new AxisCalibration(2000, 1500, 1500);
        var current = new Settings
        {
            StickDeadzone = 0.2f, HidHideVersion = "1.5.230", RumbleEnabled = false,
            ControllerNames = new() { ["AA"] = "Lena" }, PlayerSlots = new() { ["AA"] = 1 },
            ControllerKinds = new() { ["AA"] = ControllerKind.Pro2 },
            ImportedPairings = [new PairingNote("AA", null, null, "Switch")],
            StickCalibrations = new() { ["AA|L"] = new StickCalibration(axis, axis) },
            ControllerOutputs = new() { ["AA"] = OutputMode.DualShock4 },
        };
        current.CopyFrom(SettingsForm.DefaultsKeeping(current));
        Assert.Equal("Lena", current.NameFor("AA"));
        Assert.Equal(1, current.SlotFor("AA"));
        Assert.Equal(ControllerKind.Pro2, current.ControllerKinds["AA"]);
        Assert.Single(current.ImportedPairings);
        Assert.NotNull(current.StickCalibrationFor("AA", left: true));
        Assert.Equal("1.5.230", current.HidHideVersion);
        // Der Rest steht wieder auf Standard.
        Assert.Equal(new Settings().StickDeadzone, current.StickDeadzone);
        Assert.True(current.RumbleEnabled);
        Assert.Empty(current.ControllerOutputs);
    }

    [Fact]
    public void ProfileMayChangeOnlyTheCaseOfItsName()
    {
        NamedProfile[] profiles = [new() { Name = "zelda" }, new() { Name = "Mario" }];
        Assert.False(SettingsForm.NameTaken(profiles, "Zelda", self: "zelda"));
        Assert.True(SettingsForm.NameTaken(profiles, "mario", self: "zelda"));
        Assert.True(SettingsForm.NameTaken(profiles, "Zelda"));
        Assert.True(SettingsForm.NameTaken(profiles, "Standard", self: "zelda"));
    }

    [Theory]
    [InlineData(ConnectNotifications.SkzConnect, true)]
    [InlineData(ConnectNotifications.None, true)]
    [InlineData(ConnectNotifications.Windows, false)]
    [InlineData(ConnectNotifications.Both, false)]
    public void WindowsToastsAreOffOnlyWhenSkzConnectTakesOver(ConnectNotifications mode, bool suppress) =>
        Assert.Equal(suppress, ToastSenders.Suppress(mode));

    [Fact]
    public void PagesShowValuesChangedInTheOverview() => Sta(() =>
    {
        var settings = new Settings();
        using var form = new SettingsForm(settings, _ => { }, null);
        settings.GyroStick = GyroStickMode.Always;
        settings.GyroStickFullSpeed = 550; // Gyro-Assistent geht bis 600
        Get<Action>(form.Overview, "_save")();
        form.ShowPage(SettingsForm.PageGyro);
        Assert.Equal((int)GyroStickMode.Always, Get<ComboBox>(form, "_gyroStickMode").SelectedIndex);
        Assert.Equal(550, Get<Slider>(form, "_gyroStickSpeed").Value);
        Assert.Equal(550, settings.GyroStickFullSpeed);
    });

    [Fact]
    public void ProfileValuesAreEditedOnlyInOwnProfiles() => Sta(() =>
    {
        var settings = new Settings { NamedProfiles = [new NamedProfile { Name = "Spiel" }] };
        using var form = new SettingsForm(settings, _ => { }, null);
        var output = Get<ComboBox>(form, "_profileOutput");
        var gyro = Get<ComboBox>(form, "_profileGyro");
        Assert.False(output.Enabled);
        Get<MappingContext>(form, "_mapping").SelectProfile("Spiel");
        Assert.True(output.Enabled);
        output.SelectedIndex = 1;
        gyro.SelectedIndex = 3;
        Assert.Equal(new ProfileValues { Output = ProfileOutput.Original, GyroStick = GyroStickMode.WhileAiming }, settings.NamedProfiles[0].Values);
        Get<MappingContext>(form, "_mapping").SelectProfile(null);
        Assert.Equal((0, 0), (output.SelectedIndex, gyro.SelectedIndex));
        Get<MappingContext>(form, "_mapping").SelectProfile("Spiel");
        Assert.Equal((1, 3), (output.SelectedIndex, gyro.SelectedIndex));
        output.SelectedIndex = gyro.SelectedIndex = 0;
        Assert.Null(settings.NamedProfiles[0].Values);
    });

    [Fact]
    public void GamesPageMarksDuplicates() => Sta(() =>
    {
        var settings = new Settings();
        using var form = new SettingsForm(settings, _ => { }, null);
        form.ShowPage(SettingsForm.PageGames);
        var page = (GameViewPage)form.Pages[SettingsForm.PageGames].Page;
        var fix = Get<GlyphButton>(page, "_fix");
        page.ShowSeen([new("Lena", SeenAs.Virtual, 0, OutputMode.Xbox360), new("Lena", SeenAs.Duplicate, 0)], new Dictionary<int, GameViewReason>());
        Assert.True(fix.Enabled);
        Assert.Equal(3, Get<SettingsGroup>(page, "_seen").Controls.Count);
        page.ShowSeen([new("Lena", SeenAs.Virtual, 0, OutputMode.Xbox360)], new Dictionary<int, GameViewReason>());
        Assert.False(fix.Enabled);
        Get<Segmented>(page, "_view").SelectedIndex = 0;
        Assert.Equal(GameView.Automatic, settings.GamesSee);
    });

    [Fact]
    public void LinkToMappingPageShowsTheWholePage() => Sta(() =>
    {
        using var form = new SettingsForm(new Settings(), _ => { }, null);
        var page = (ScrollPage)form.Pages[SettingsForm.PageMapping].Page;
        page.ShowOnly("Tasten");
        Assert.Contains(page.Content.Controls.Cast<Control>(), c => !page.Content.IsShown(c));
        Get<Action<int>>(form.Overview, "_showPage")(SettingsForm.PageMapping);
        Assert.All(page.Content.Controls.Cast<Control>(), c => Assert.True(page.Content.IsShown(c)));
    });

    [Fact]
    public void ReloadKeepsProgramsBeingTyped() => Sta(() =>
    {
        var settings = new Settings { NamedProfiles = [new NamedProfile { Name = "Spiel" }] };
        using var form = new SettingsForm(settings, _ => { }, null);
        Get<MappingContext>(form, "_mapping").SelectProfile("Spiel");
        var box = Get<TextBox>(form, "_programs");
        box.Text = "Cemu.exe";
        box.Modified = true;
        settings.RumbleEnabled = false;
        form.ReloadValues();
        Assert.Equal("Cemu.exe", box.Text);
        Assert.False(Get<ToggleSwitch>(form, "_rumble").Checked);
    });
}
