using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

public class GameVisibilityTests
{
    private const string Address = "AA:BB:CC:00:00:01";

    private static GameViewDecision Decide(Settings s, ControllerKind kind, bool lowEnergy = false, bool steam = true) =>
        GameVisibility.Decide(s, kind, Address, lowEnergy, steam);

    private static Settings Automatic() => new() { GamesSee = GameView.Automatic };

    [Fact]
    public void Vorhandene_Einstellungen_behalten_den_virtuellen_Controller_neue_beginnen_automatisch()
    {
        string path = Path.Combine(Path.GetTempPath(), $"skz-{Guid.NewGuid():N}.json");
        try
        {
            Assert.Equal(GameView.Automatic, Settings.Load(path).GamesSee);
            File.WriteAllText(path, """{ "StickDeadzone": 0.1 }""");
            Assert.Equal(GameView.Virtual, Settings.Load(path).GamesSee);
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".bak");
        }
    }

    [Theory]
    [InlineData(ControllerKind.Pro1)]
    [InlineData(ControllerKind.JoyCon1Left)]
    [InlineData(ControllerKind.DualShock4)]
    [InlineData(ControllerKind.DualSense)]
    [InlineData(ControllerKind.SnesController)]
    [InlineData(ControllerKind.Gamepad)]
    public void Automatisch_bleibt_im_Original_was_Steam_kennt(ControllerKind kind)
    {
        Assert.Equal(new(true, GameViewReason.SteamSupports), Decide(Automatic(), kind));
        Assert.Equal(new(false, GameViewReason.NoSteam), Decide(Automatic(), kind, steam: false));
        Assert.Equal(new(false, GameViewReason.Chosen), Decide(new Settings(), kind));
    }

    [Fact]
    public void Switch_2_und_Wii_brauchen_den_virtuellen_Controller()
    {
        Assert.Equal(new(false, GameViewReason.NotSupported), Decide(Automatic(), ControllerKind.Pro2, lowEnergy: true));
        Assert.Equal(new(false, GameViewReason.Switch2Cable), Decide(Automatic(), ControllerKind.Pro2));
        Assert.Equal(new(false, GameViewReason.NotSupported), Decide(new Settings { GamesSee = GameView.Original }, ControllerKind.WiiRemote));
        // Am Kabel ausdrücklich gewünscht: geht.
        Assert.True(Decide(new Settings { GamesSee = GameView.Original }, ControllerKind.Pro2).Original);
    }

    [Fact]
    public void Eigene_Belegung_und_Werte_brauchen_den_virtuellen_Controller()
    {
        var expected = new GameViewDecision(false, GameViewReason.OwnSettings);
        var s = Automatic();
        s.Profiles = new() { [ControllerKind.DualSense] = new() { [ProButtons.A] = "Key:F5" } };
        Assert.Equal(expected, Decide(s, ControllerKind.DualSense));
        Assert.True(Decide(s, ControllerKind.Pro1).Original); // andere Art

        s = Automatic();
        s.NamedProfiles = [new NamedProfile { Name = "Spiel", Values = new ProfileValues { StickDeadzone = 0.2f } }];
        Assert.Equal(expected, Decide(s, ControllerKind.DualSense));

        s = Automatic();
        s.Deadzones = new() { [ControllerKind.JoyConPair] = 0.2f };
        Assert.Equal(expected, Decide(s, ControllerKind.JoyCon1Left));
        Assert.Equal(expected, Decide(s, ControllerKind.JoyCon1Right));

        s = Automatic();
        s.GyroStick = GyroStickMode.Always;
        Assert.Equal(expected, Decide(s, ControllerKind.DualSense));
        Assert.True(Decide(s, ControllerKind.SnesController).Original); // hat keinen Gyro
    }

    [Fact]
    public void Kuerzel_auf_Zusatztasten_und_Standardbelegung_stoeren_das_Original_nicht()
    {
        var s = Automatic();
        s.Profiles = new() { [ControllerKind.Pro1] = new() { [ProButtons.Capture] = "Key:Win+G" } };
        Assert.True(Decide(s, ControllerKind.Pro1).Original);
        string standard = Mapping.DefaultTarget(ProButtons.A, s.Layout, ControllerKind.Pro1).ToString();
        s.Profiles = new() { [ControllerKind.Pro1] = new() { [ProButtons.A] = standard } };
        Assert.True(Decide(s, ControllerKind.Pro1).Original);
        s.Profiles = new() { [ControllerKind.Pro1] = new() { [ProButtons.Capture] = "Multi:Short=Key:Win+G|Long=A" } };
        Assert.False(Decide(s, ControllerKind.Pro1).Original);
    }

    [Fact]
    public void Wahl_je_Controller_und_Profil_gehen_vor()
    {
        var s = Automatic();
        s.SetOutput(Address, OutputMode.Xbox360);
        Assert.Equal(new(false, GameViewReason.Chosen), Decide(s, ControllerKind.DualSense));
        s.SetView(Address, GameView.Original);
        Assert.Equal(new(true, GameViewReason.Chosen), Decide(s, ControllerKind.DualSense));

        s.NamedProfiles = [new NamedProfile { Name = "Spiel", Values = new ProfileValues { Output = ProfileOutput.DualShock4 } }];
        s.DetectedProfile = "Spiel"; // nur im Vordergrund erkannt, gilt erst mit RunningProfile
        Assert.True(Decide(s, ControllerKind.DualSense).Original);
        s.RunningProfile = "Spiel";
        Assert.False(Decide(s, ControllerKind.DualSense).Original);
        s.ForcedProfile = ""; // Standard fest gewählt
        Assert.True(Decide(s, ControllerKind.DualSense).Original);
    }

    [Fact]
    public void Neue_Einstellungen_ueberstehen_Speichern_und_Kopieren()
    {
        var s = Automatic();
        s.SetView(Address, GameView.Original);
        s.SetConnectsAutomatically(Address, "Mein Controller", automatic: false);
        s.NamedProfiles = [new NamedProfile { Name = "Spiel", Values = new ProfileValues { RumbleStrength = 7f, GyroStick = GyroStickMode.WhileAiming } }];
        string path = Path.Combine(Path.GetTempPath(), $"skz-{Guid.NewGuid():N}.json");
        try
        {
            s.Save(path);
            var copy = new Settings();
            copy.CopyFrom(Settings.Load(path));
            Assert.Equal(GameView.Automatic, copy.GamesSee);
            Assert.Equal(GameView.Original, copy.ViewFor(Address.ToLowerInvariant()));
            Assert.False(copy.ConnectsAutomatically(Address.ToLowerInvariant()));
            Assert.True(copy.ConnectsAutomatically("AA:BB:CC:00:00:02"));
            var values = Assert.Single(copy.NamedProfiles).Values!;
            Assert.Equal((1f, GyroStickMode.WhileAiming), (values.RumbleStrength, values.GyroStick)); // 7 auf 1 begrenzt
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".bak");
        }
    }

    [Fact]
    public void Werte_des_Profils_gehen_vor_solange_es_gilt()
    {
        var s = new Settings { StickDeadzone = 0.05f, RumbleStrength = 0.5f, GyroStick = GyroStickMode.Always };
        s.Deadzones = new() { [ControllerKind.Pro2] = 0.1f };
        s.NamedProfiles =
        [
            new NamedProfile { Name = "Spiel", Values = new ProfileValues { StickDeadzone = 0.3f, RumbleStrength = 0f, GyroStick = GyroStickMode.Off } },
        ];
        Assert.Equal((0.1f, 0.5f, GyroStickMode.Always), (s.DeadzoneFor(ControllerKind.Pro2), s.RumbleStrengthFor(ControllerKind.Pro2), s.GyroStickNow));
        s.DetectedProfile = "Spiel";
        Assert.Equal((0.3f, 0f, GyroStickMode.Off), (s.DeadzoneFor(ControllerKind.Pro2), s.RumbleStrengthFor(ControllerKind.Pro2), s.GyroStickNow));
    }

    [Fact]
    public void Profil_mit_Werten_uebersteht_Export_und_Import()
    {
        var profile = new NamedProfile { Name = "Spiel", Values = new ProfileValues { Output = ProfileOutput.Original, StickCurve = 1.5f } };
        Assert.Equal(profile.Values, NamedProfile.FromJson(profile.ToJson())!.Values);
        Assert.Null(NamedProfile.FromJson(new NamedProfile { Name = "Leer", Values = new ProfileValues() }.ToJson())!.Values);
    }
}

public class PressActionsTests
{
    private readonly Settings _settings = new();
    private readonly TurboClock _clock = new();

    private Mapping.Output At(long ms, ProButtons buttons) =>
        Mapping.Evaluate(new PadInput { Kind = ControllerKind.Pro2, Buttons = buttons }, _settings, 10_000 + ms, _clock);

    private void Assign(string action) => _settings.Profiles = new() { [ControllerKind.Pro2] = new() { [ProButtons.GL] = action } };

    [Theory]
    [InlineData("Multi:Short=A|Long=Key:Ctrl+Esc|Double=Guide")]
    [InlineData("Multi:Short=None|Long=Macro:A 80, Pause 40, A 80")]
    [InlineData("Multi:Short=Turbo:A|Double=MouseLeft")]
    [InlineData("Multi:Short=Key:|=x|Long=B")]
    public void Text_bleibt_erhalten(string text) => Assert.Equal(text, ButtonAction.Parse(text).ToString());

    [Theory]
    [InlineData("Multi:Short=A")] // nur kurz: dafür gibt es die einfache Belegung
    [InlineData("Multi:Long=A")]
    [InlineData("Multi:Short=A|Long=Shift")] // Shift muss sofort gelten
    [InlineData("Multi:Short=A|Long=Multi:Short=B|Double=X")]
    [InlineData("Turbo:Multi:Short=A|Long=B")]
    public void Ungueltiges_wird_nicht_zur_Mehrfachbelegung(string text) =>
        Assert.Null(ButtonAction.Parse(text).Presses?.Long.Presses);

    [Fact]
    public void Lang_gilt_ab_der_Haltezeit_bis_zum_Loslassen()
    {
        Assign("Multi:Short=A|Long=B");
        Assert.Equal(XButtons.None, At(0, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.None, At(PressActions.LongMs - 1, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.B, At(PressActions.LongMs, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.B, At(5000, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.None, At(5001, ProButtons.None).Gamepad.Buttons);
        Assert.False(_clock.Pending);
    }

    [Fact]
    public void Kurz_kommt_beim_Loslassen_und_bleibt_sichtbar()
    {
        Assign("Multi:Short=A|Long=B");
        At(0, ProButtons.GL);
        Assert.Equal(XButtons.A, At(100, ProButtons.None).Gamepad.Buttons);
        Assert.True(_clock.Pending);
        Assert.Equal(XButtons.A, At(100 + PressActions.PulseMs - 1, ProButtons.None).Gamepad.Buttons);
        Assert.Equal(XButtons.None, At(100 + PressActions.PulseMs, ProButtons.None).Gamepad.Buttons);
        Assert.False(_clock.Pending);
    }

    [Fact]
    public void Doppelt_gilt_beim_zweiten_Druecken_ohne_die_kurze_Aktion()
    {
        Assign("Multi:Short=A|Double=X");
        At(0, ProButtons.GL);
        Assert.Equal(XButtons.None, At(80, ProButtons.None).Gamepad.Buttons);
        Assert.Equal(XButtons.X, At(200, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.X, At(900, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.None, At(901, ProButtons.None).Gamepad.Buttons);
    }

    [Fact]
    public void Mit_doppelt_wartet_kurz_auf_das_zweite_Tippen()
    {
        Assign("Multi:Short=A|Double=X");
        At(0, ProButtons.GL);
        At(80, ProButtons.None);
        Assert.Equal(XButtons.None, At(80 + PressActions.DoubleMs - 1, ProButtons.None).Gamepad.Buttons);
        Assert.Equal(XButtons.A, At(80 + PressActions.DoubleMs, ProButtons.None).Gamepad.Buttons);
    }

    [Fact]
    public void Ohne_lang_haelt_die_kurze_Aktion_beim_Halten()
    {
        Assign("Multi:Short=A|Double=X");
        At(0, ProButtons.GL);
        Assert.Equal(XButtons.A, At(PressActions.LongMs, ProButtons.GL).Gamepad.Buttons);
        Assert.Equal(XButtons.A, At(3000, ProButtons.GL).Gamepad.Buttons);
    }

    [Fact]
    public void Andere_Tasten_bleiben_ohne_Verzoegerung()
    {
        Assign("Multi:Short=A|Long=Key:F5");
        var output = At(0, ProButtons.GL | ProButtons.L);
        Assert.Equal(XButtons.LB, output.Gamepad.Buttons);
        output = At(PressActions.LongMs, ProButtons.GL | ProButtons.L);
        Assert.Equal(XButtons.LB, output.Gamepad.Buttons);
        Assert.Equal(["F5"], output.Keys);
    }

    /// <summary>Ein eigener Wert, der dem allgemeinen gleicht, ändert im Spiel nichts und erzwingt keinen virtuellen Controller.</summary>
    [Fact]
    public void EigenerWertGleichDemAllgemeinen_ZaehltNicht()
    {
        var s = new Settings();
        s.Deadzones = new() { [ControllerKind.Pro1] = s.StickDeadzone };
        s.SetTuning(ControllerKind.Pro1, t => t with { StickCurve = s.StickCurve, TriggerFullAt = s.TriggerFullAt });
        Assert.False(GameVisibility.NeedsVirtual(s, ControllerKind.Pro1, null));
        s.SetTuning(ControllerKind.Pro1, t => t with { StickCurve = s.StickCurve + 0.5f });
        Assert.True(GameVisibility.NeedsVirtual(s, ControllerKind.Pro1, null));
    }
}
