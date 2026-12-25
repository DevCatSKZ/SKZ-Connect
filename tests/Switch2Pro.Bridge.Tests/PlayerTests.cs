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

    private sealed class FakeLink(ControllerKind kind) : IControllerLink
    {
        public ControllerKind Kind => kind;
        public Transport Transport => Transport.Bluetooth;
        public string Id => "TEST";
        public string? Address => null;
        public DeviceCalibration Calibration => DeviceCalibration.Default;
        public ControllerInfo Info { get; } = new();
        public ControllerState? LastState => null;
        public double ReportRate => 0;
        public bool IsLost => false;
        public event Action<IControllerLink, ControllerState>? StateReceived;
        public event Action<IControllerLink>? Lost { add { } remove { } }
        public void Send(ProButtons buttons) => StateReceived?.Invoke(this, new ControllerState { Kind = kind, Buttons = buttons });
        public void SetRumble(byte large, byte small, float strength) { }
        public Task SetPlayerAsync(int playerIndex) => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakePad : IVirtualPad
    {
        public volatile bool Broken;
        public int? Slot;
        public volatile int Updates;
        public long Buttons;
        public event Action<byte, byte>? Rumble { add { } remove { } }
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
