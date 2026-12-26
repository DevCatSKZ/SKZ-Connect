using System.Runtime.CompilerServices;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Tests;

/// <summary>Spieler mit nachgebildetem Controller und virtuellem Pad – ohne ViGEmBus, Tastatur- oder Mauseingaben.</summary>
public sealed class PlayerTests
{
    /// <summary>Protokoll der Tests neben die Tests schreiben (portabler Betrieb), nicht in das des Benutzers.</summary>
    [ModuleInitializer]
    internal static void KeepLogLocal()
    {
        if (Path.GetDirectoryName(Environment.ProcessPath) is { } dir
            && string.Equals(dir, AppContext.BaseDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
            Directory.CreateDirectory(Path.Combine(dir, "data"));
    }

    private sealed class FakeLink(ControllerKind kind, string id = "TEST", Transport transport = Transport.Bluetooth, string? serial = null,
        string? instance = null) : IControllerLink
    {
        public ControllerKind Kind => kind;
        public Transport Transport => transport;
        public string Id => id;
        public string? HidInstanceId => instance;
        public (byte, byte) Rumble;
        public volatile bool Closed;
        public string? Address => null;
        public DeviceCalibration Calibration => DeviceCalibration.Default;
        public ControllerInfo Info { get; } = new() { SerialNumber = serial };
        public ControllerState? LastState => null;
        public double ReportRate => 0;
        public bool IsLost => false;
        public event Action<IControllerLink, ControllerState>? StateReceived;
        public event Action<IControllerLink>? Lost { add { } remove { } }
        public void Send(ProButtons buttons) => StateReceived?.Invoke(this, new ControllerState { Kind = kind, Buttons = buttons });
        public void SetRumble(byte large, byte small, float strength) => Rumble = (large, small);
        public Task SetPlayerAsync(int playerIndex) => Task.CompletedTask;
        public ValueTask DisposeAsync()
        {
            Closed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class FakePad : IVirtualPad
    {
        public volatile bool Broken;
        public int? Slot;
        public volatile int Updates;
        public long Buttons;
        public event Action<byte, byte>? Rumble;
        public void Vibrate(byte large, byte small) => Rumble?.Invoke(large, small);
        public event Action<byte, byte, byte>? Lightbar { add { } remove { } }
        /// <summary>Wie <see cref="Xbox360Pad"/>: ein schon bekannter Platz kommt sofort beim Anmelden.</summary>
        public event Action<int>? PlayerIndexAssigned { add { if (Slot is { } s) value?.Invoke(s); } remove { } }
        public void Update(GamepadState gamepad, PadInput input)
        {
            Updates++;
            if (Broken)
                throw new InvalidOperationException("Pad weg");
            Interlocked.Exchange(ref Buttons, (long)gamepad.Buttons);
        }
        public void Dispose() { }
    }

    /// <summary>Scheitert die ersten Male wie ViGEmBus unter Volllast.</summary>
    private sealed class FailingFactory(int failures, FakePad pad) : IPadFactory
    {
        private int _tries;
        public IVirtualPad Create(OutputMode mode) =>
            Interlocked.Increment(ref _tries) <= failures ? throw new System.ComponentModel.Win32Exception(0) : pad;
    }

    /// <summary>Lässt sich der virtuelle Controller nicht anlegen, bleibt die Verbindung, und es wird weiter versucht.</summary>
    [Fact]
    public async Task VirtuellerControllerNichtAnlegbar_BleibtVerbundenUndVersuchtEsWeiter()
    {
        var settings = new Settings();
        var pad = new FakePad();
        await using var manager = new ControllerManager(() => settings, new FailingFactory(3, pad));
        var notices = new System.Collections.Concurrent.ConcurrentQueue<string>();
        manager.Notify += notices.Enqueue;
        var link = new FakeLink(ControllerKind.Pro2);
        Assert.True(manager.Attach(link));
        Assert.Single(manager.Players);
        Assert.False(link.Closed);
        Assert.True(await Until(() =>
        {
            link.Send(ProButtons.A);
            return pad.Buttons != 0;
        }, 15_000));
        Assert.Single(notices, Player.PadFailedText);
    }

    [Theory]
    [InlineData(ControllerKind.Pro2, "Switch 2 Pro Controller")]
    [InlineData(ControllerKind.GameCube2, "GameCube Controller")]
    [InlineData(ControllerKind.JoyCon1Left, "Switch Joy-Con (L)")]
    [InlineData(ControllerKind.N64Controller, "Nintendo 64 Controller")]
    [InlineData(ControllerKind.DualSense, "DualSense")]
    [InlineData(ControllerKind.WiiUPro, "Wii U Pro Controller")]
    public async Task KurzerName_LaesstHerstellerWeg(ControllerKind kind, string name)
    {
        var settings = new Settings();
        await using var manager = new ControllerManager(() => settings, new FakeFactory(new FakePad()));
        Assert.True(manager.Attach(new FakeLink(kind)));
        Assert.Equal(name, manager.Players[0].ShortName(settings));
    }

    private sealed class FakeFactory(params FakePad[] pads) : IPadFactory
    {
        private int _next;
        public int Created => _next;
        public IVirtualPad Create(OutputMode mode) => pads[Math.Min(_next++, pads.Length - 1)];
    }

    private static async Task<bool> Until(Func<bool> done, int timeoutMs = 5000)
    {
        for (long end = Environment.TickCount64 + timeoutMs; Environment.TickCount64 < end; await Task.Delay(5))
            if (done())
                return true;
        return done();
    }

    private static Settings With(ControllerKind kind, string action) =>
        new() { Profiles = new() { [kind] = new() { [ProButtons.A] = action } } };

    private static XButtons Pressed(FakePad pad) => (XButtons)Interlocked.Read(ref pad.Buttons);

    /// <summary>Kabel angesteckt: gleicher Spieler, gleicher virtueller Controller, das Spiel merkt nichts.</summary>
    [Fact]
    public async Task KabelUebernimmt_OhneVirtuellenControllerNeuAnzulegen()
    {
        var settings = new Settings();
        var pad = new FakePad();
        var factory = new FakeFactory(pad);
        await using var manager = new ControllerManager(() => settings, factory);
        var bluetooth = new FakeLink(ControllerKind.Pro2, "BT", Transport.BluetoothLE, "TEST-1");
        var cable = new FakeLink(ControllerKind.Pro2, "USB", Transport.Usb, "TEST-1");
        Assert.True(manager.Attach(bluetooth));
        var player = Assert.Single(manager.Players);
        bluetooth.Send(ProButtons.A);
        pad.Vibrate(200, 100);
        long pressed = pad.Buttons;
        Assert.NotEqual(0, pressed);

        Assert.True(manager.Attach(cable));

        Assert.Same(player, Assert.Single(manager.Players));
        Assert.Equal(1, factory.Created);
        Assert.Equal([cable], player.Links);
        Assert.Equal(pressed, pad.Buttons);        // gehaltene Taste bleibt gedrückt
        Assert.Equal((200, 100), cable.Rumble);    // laufende Vibration geht über das Kabel weiter
        Assert.Equal((0, 0), bluetooth.Rumble);
        Assert.True(await Until(() => bluetooth.Closed));
        bluetooth.Send(ProButtons.None);           // später Bericht der alten Verbindung zählt nicht mehr
        Assert.Equal(pressed, pad.Buttons);
        cable.Send(ProButtons.None);
        Assert.Equal(0, pad.Buttons);
    }

    [Fact]
    public async Task AndererControllerAmKabel_WirdEigenerSpieler()
    {
        var settings = new Settings();
        await using var manager = new ControllerManager(() => settings, new FakeFactory(new FakePad(), new FakePad()));
        Assert.True(manager.Attach(new FakeLink(ControllerKind.Pro2, "BT", Transport.BluetoothLE, "TEST-1")));
        Assert.True(manager.Attach(new FakeLink(ControllerKind.Pro2, "USB", Transport.Usb, "TEST-2")));
        Assert.Equal(2, manager.Players.Count);
    }

    /// <summary>Karte → Extras: „Verstecken“, solange noch etwas sichtbar ist, sonst „Wieder sichtbar machen“.</summary>
    [Fact]
    public void Verstecken_ZeigtDenPassendenKnopf()
    {
        var settings = new Settings { HiddenDevices = ["HID\\A"] };
        FakeLink a = new(ControllerKind.JoyCon1Left, instance: "HID\\A"), b = new(ControllerKind.JoyCon1Right, instance: "HID\\B");
        Assert.Equal(ControllerOverview.HideState.NotPossible, ControllerOverview.HideStateOf([new FakeLink(ControllerKind.Pro2)], settings));
        Assert.Equal(ControllerOverview.HideState.Hidden, ControllerOverview.HideStateOf([a], settings));
        Assert.Equal(ControllerOverview.HideState.Visible, ControllerOverview.HideStateOf([a, b], settings));
    }

    /// <summary>Wii U Pro und Xbox melden nur Änderungen: Ein Makro muss trotzdem weiterlaufen und wieder loslassen.</summary>
    [Fact]
    public async Task Makro_LaeuftOhneNeueBerichteZuEnde()
    {
        var link = new FakeLink(ControllerKind.WiiUPro);
        var pad = new FakePad();
        var settings = With(ControllerKind.WiiUPro, "Macro:X 60, Y 120");
        using var player = new Player(0, link, () => settings, new FakeFactory(pad));
        link.Send(ProButtons.A);
        link.Send(ProButtons.None); // losgelassen, danach Stille
        Assert.True(Pressed(pad).HasFlag(XButtons.X));
        Assert.True(await Until(() => Pressed(pad).HasFlag(XButtons.Y)), "Schritt 2 kam nicht");
        Assert.True(await Until(() => Pressed(pad) == XButtons.None), "Taste hängt");
        // In Ruhe wird nicht weiter wiederholt.
        await Task.Delay(100);
        int before = pad.Updates;
        await Task.Delay(150);
        Assert.Equal(before, pad.Updates);
    }

    [Fact]
    public async Task Dauerfeuer_WechseltBeimHaltenOhneNeueBerichte()
    {
        var link = new FakeLink(ControllerKind.WiiUPro);
        var pad = new FakePad();
        var settings = With(ControllerKind.WiiUPro, "Turbo:X");
        using var player = new Player(0, link, () => settings, new FakeFactory(pad));
        link.Send(ProButtons.A);
        for (int i = 0; i < 3; i++)
        {
            Assert.True(await Until(() => Pressed(pad).HasFlag(XButtons.X)));
            Assert.True(await Until(() => Pressed(pad) == XButtons.None));
        }
    }

    /// <summary>Controller mit laufenden Berichten brauchen keinen eigenen Takt (bei Funkabriss nichts wiederholen).</summary>
    [Fact]
    public async Task LaufendeBerichte_WerdenNichtWiederholt()
    {
        var link = new FakeLink(ControllerKind.Pro1);
        var pad = new FakePad();
        using var player = new Player(0, link, () => new Settings(), new FakeFactory(pad));
        link.Send(ProButtons.A);
        await Task.Delay(150);
        Assert.Equal(1, pad.Updates);
    }

    /// <summary>Bleibt der Controller im Original, entsteht kein virtueller – erst nach der Umstellung.</summary>
    [Fact]
    public void Original_BekommtKeinVirtuellesPad()
    {
        var link = new FakeLink(ControllerKind.DualSense);
        var pad = new FakePad();
        var factory = new FakeFactory(pad);
        bool original = true;
        using var player = new Player(0, link, () => new Settings(), factory, _ => original);
        link.Send(ProButtons.A);
        Assert.True(player.Original);
        Assert.Equal(0, factory.Created);
        original = false;
        player.SyncPad();
        link.Send(ProButtons.B);
        Assert.Equal(1, factory.Created);
        Assert.True(pad.Updates > 0);
    }

    /// <summary>„Kurz“ mit belegtem „Doppelt“ kommt erst nach der Wartezeit – auch ohne weitere Berichte, und lässt wieder los.</summary>
    [Fact]
    public async Task KurzeAktion_KommtOhneNeueBerichte()
    {
        var link = new FakeLink(ControllerKind.WiiUPro);
        var pad = new FakePad();
        var settings = With(ControllerKind.WiiUPro, "Multi:Short=X|Long=B|Double=Y");
        using var player = new Player(0, link, () => settings, new FakeFactory(pad));
        link.Send(ProButtons.A);
        link.Send(ProButtons.None);
        Assert.True(await Until(() => Pressed(pad).HasFlag(XButtons.X)), "kurze Aktion kam nicht");
        Assert.True(await Until(() => Pressed(pad) == XButtons.None), "Taste hängt");
    }

    [Fact]
    public void BekannterXboxPlatz_BleibtErhalten()
    {
        var link = new FakeLink(ControllerKind.Pro1);
        using var player = new Player(0, link, () => new Settings(), new FakeFactory(new FakePad { Slot = 2 }));
        Assert.Equal(2, player.GameSlot);
    }

    [Fact]
    public async Task AusgefallenesPad_WirdNeuAngelegt()
    {
        var link = new FakeLink(ControllerKind.Pro1);
        var broken = new FakePad { Broken = true };
        var fresh = new FakePad();
        var factory = new FakeFactory(broken, fresh);
        using var player = new Player(0, link, () => new Settings(), factory);
        Assert.True(await Until(() => { link.Send(ProButtons.A); return fresh.Updates > 0; }, 8000));
        Assert.Equal(2, factory.Created);
    }

    /// <summary>Ein einzelner Fehler ist kein Ausfall: das Spiel soll kein Trennen sehen.</summary>
    [Fact]
    public async Task KurzerAussetzer_BehaeltDasPad()
    {
        var link = new FakeLink(ControllerKind.Pro1);
        var pad = new FakePad { Broken = true };
        var factory = new FakeFactory(pad);
        using var player = new Player(0, link, () => new Settings(), factory);
        link.Send(ProButtons.A);
        pad.Broken = false;
        link.Send(ProButtons.A);
        await Task.Delay(1100);
        pad.Broken = true;
        link.Send(ProButtons.A);
        await Task.Delay(1200);
        Assert.Equal(1, factory.Created);
    }
}
