using System.Text.Json.Nodes;
using SkzConnect.Linux.Core;
using SkzConnect.Linux.Evdev;
using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Tests;

/// <summary>Controller des Kernels (PlayStation, Xbox, Wii …): Spielerplatz, Status und was aus /sys kommt.</summary>
public class EvdevTakeOverTests
{
    private sealed class FakePad(string address, ControllerKind kind, string? name = null) : IPadDevice
    {
        public ControllerKind Kind => kind;
        public string Name => name ?? kind.DisplayName();
        public string Address => address;
        public DeviceCalibration Calibration => GamepadMapping.Calibration;
        public string? SerialNumber => null;
        public string? Firmware => null;
        public ControllerState? LastState { get; private set; }
        public double ReportRate => 250;
        public bool IsLost { get; private set; }
        public bool Closed { get; private set; }

        public event Action<IPadDevice, ControllerState>? StateReceived;
        public event Action<IPadDevice>? Lost;

        public void Send(ControllerState state)
        {
            LastState = state;
            StateReceived?.Invoke(this, state);
        }

        public void Lose()
        {
            IsLost = true;
            Lost?.Invoke(this);
        }

        public Task SetPlayerAsync(int playerIndex) => Task.CompletedTask;
        public Task PlayConnectFeedbackAsync() => Task.CompletedTask;
        public void SetRumble(byte large, byte small, float strength) { }

        public ValueTask DisposeAsync()
        {
            Closed = true;
            return ValueTask.CompletedTask;
        }
    }

    [Fact]
    public async Task Status_NenntArtUndName_UndGehtNachDemTrennenWiederWeg()
    {
        using var data = new TempData();
        await using var daemon = data.NewDaemon();
        var pad = new FakePad("AA:BB:CC:DD:EE:01", ControllerKind.Gamepad, "8BitDo SN30 Pro");

        await daemon.TakeOverAsync(pad);
        pad.Send(new ControllerState { Kind = ControllerKind.Gamepad, BatteryPercent = 80 });

        var player = (JsonObject)Assert.Single(await data.PlayersAsync(daemon, expected: 1))!;
        Assert.Equal("8BitDo SN30 Pro", (string?)player["name"]);
        Assert.Equal(80, (int?)player["battery"]);
        Assert.Equal("Gamepad", (string?)player["devices"]![0]!["kind"]);
        Assert.Empty(data.Status(daemon)["known"]!.AsArray()); // die Liste bekannter Controller ist für Switch 2

        pad.Lose();
        Assert.Empty(await data.PlayersAsync(daemon, expected: 0));
        Assert.True(pad.Closed);
    }

    [Fact]
    public async Task DienstEnde_GibtControllerFrei()
    {
        using var data = new TempData();
        var daemon = data.NewDaemon();
        var pad = new FakePad("054C:0CE6@usb-1", ControllerKind.DualSense);
        await daemon.TakeOverAsync(pad);

        await daemon.DisposeAsync();

        Assert.True(pad.Closed);
    }

    [Theory]
    [InlineData(ControllerKind.DualSense, 0)] // Touchpad-Klick ist keine Aufnahme-Taste
    [InlineData(ControllerKind.Pro1, 1)]
    public async Task AufnahmeTaste_NurWoEsEineIst(ControllerKind kind, int expected)
    {
        var settings = new Settings();
        var pad = new FakePad("AA:BB:CC:DD:EE:01", kind);
        await using var player = new Player(0, () => settings);
        int pressed = 0;
        player.KodiButtonPressed += (_, _) => pressed++;
        player.Add(pad);

        player.OnState(pad, new ControllerState { Kind = kind, Buttons = ProButtons.Capture });

        Assert.Equal(expected, pressed);
    }

    [Fact]
    public void Akku_AusSys()
    {
        using var data = new TempData();
        string supply = Path.Combine(data.Dir, "power_supply", "ps-controller-battery-aa");
        Assert.Equal((-1, false), EvdevDevice.ReadBattery(data.Dir));
        Directory.CreateDirectory(supply);
        File.WriteAllText(Path.Combine(supply, "capacity"), "65\n");
        File.WriteAllText(Path.Combine(supply, "status"), "Charging\n");
        Assert.Equal((65, true), EvdevDevice.ReadBattery(data.Dir));

        File.Delete(Path.Combine(supply, "capacity")); // hid-nintendo nennt nur Stufen
        File.WriteAllText(Path.Combine(supply, "capacity_level"), "Low\n");
        File.WriteAllText(Path.Combine(supply, "status"), "Discharging\n");
        Assert.Equal((20, false), EvdevDevice.ReadBattery(data.Dir));
        Assert.Equal((-1, false), EvdevDevice.ReadBattery(""));
    }

    [Theory]
    [InlineData("0005:057E:0306.0003:blue:p1", 1, ControllerKind.WiiRemote, true)]
    [InlineData("0005:057E:0306.0003:blue:p0", 1, ControllerKind.WiiRemote, false)]
    [InlineData("0005:057E:2009.0004:green:player-1", 0, ControllerKind.Pro1, true)]
    [InlineData("0005:057E:2009.0004:green:player-1", 4, ControllerKind.Pro1, true)] // Spieler 5 wie Spieler 1
    [InlineData("input12:white:player-3", 0, ControllerKind.DualSense, true)]
    [InlineData("input12:white:player-1", 0, ControllerKind.DualSense, false)]
    [InlineData("input12:white:player-5", 7, ControllerKind.DualSense, true)]
    [InlineData("input12:rgb:indicator", 0, ControllerKind.DualSense, null)]
    [InlineData("0005:057E:2009.0004:blue:player-5", 0, ControllerKind.Pro1, false)]
    public void SpielerLeds(string led, int player, ControllerKind kind, bool? on) => Assert.Equal(on, EvdevDevice.PlayerLed(led, player, kind));

    [Fact]
    public void SysPfad_LoestVerknuepfungenInDerMitteAuf()
    {
        const string pad = "/sys/devices/0005:054C:0CE6.0001";
        var links = new Dictionary<string, string>
        {
            ["/sys/class/input/event3"] = "../../devices/0005:054C:0CE6.0001/input/input7/event3",
            [$"{pad}/input/input7/event3/device"] = "../../input7",
            [$"{pad}/input/input7/device"] = "../..",
            ["/sys/class/input/event5"] = "/sys/class/input/event5",
        };
        string[] folders = ["/sys", "/sys/class", "/sys/class/input", "/sys/devices", pad, $"{pad}/input", $"{pad}/input/input7", $"{pad}/input/input7/event3"];
        string? Resolve(string path) => EvdevScanner.RealPath(path, p => (folders.Contains(p) || links.ContainsKey(p), links.GetValueOrDefault(p)));

        Assert.Equal($"{pad}/input/input7", Resolve("/sys/class/input/event3/device"));
        Assert.Equal(pad, Resolve("/sys/class/input/event3/device/device"));
        Assert.Null(Resolve("/sys/class/input/event4/device"));
        Assert.Null(Resolve("/sys/class/input/event5/device")); // Verknüpfung auf sich selbst
    }
}
