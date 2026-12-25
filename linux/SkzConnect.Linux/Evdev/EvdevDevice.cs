using System.Globalization;
using SkzConnect.Linux.Core;
using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Evdev;

/// <summary>
/// Controller, den ein Treiber des Linux-Kernels anbindet (PlayStation, Xbox, Wii, Switch 1 Pro, 8BitDo …), per USB oder
/// Bluetooth. SKZ Connect übernimmt ihn: Die Tasten gehen nur noch hierher, Spiele und Kodi bekommen sie mit Belegung,
/// Profil und Turbo über den virtuellen Controller. Berührungsfeld und Bewegungssensoren bleiben für andere lesbar.
/// </summary>
public sealed class EvdevDevice : IPadDevice
{
    private const int BatteryIntervalMs = 10_000;

    private readonly object _gate = new();
    private readonly EvdevDecoder _decoder;
    private readonly List<EvdevFile> _files = [];
    private readonly EvdevFile _main;
    private readonly string _parent;
    private readonly bool _canRumble;
    private readonly RateWindow _rate = new();
    private readonly Thread _reader;
    private (byte Large, byte Small) _rumble;
    private (int Percent, bool Charging) _battery = (-1, false);
    private long _nextBattery;
    private int _closed, _lostRaised, _rumbleFailed;

    public ControllerKind Kind { get; }
    public string Name { get; }
    public string Address { get; }
    public DeviceCalibration Calibration => _decoder.Calibration;
    public string? SerialNumber => null;
    public string? Firmware => null;
    public ControllerState? LastState { get; private set; }
    public double ReportRate => _rate.Rate;
    public bool IsLost => Volatile.Read(ref _lostRaised) == 1;
    /// <summary>Per Bluetooth verbunden – dann lässt er sich zum Akkusparen ausschalten.</summary>
    public bool IsBluetooth { get; }

    public event Action<IPadDevice, ControllerState>? StateReceived;
    public event Action<IPadDevice>? Lost;

    private EvdevDevice(EvdevController controller, List<EvdevFile> files)
    {
        (Kind, Name, Address) = (controller.Kind, controller.Name, controller.Address);
        IsBluetooth = controller.Main.Bus == 0x05;
        _parent = controller.Main.Parent;
        _canRumble = controller.Main.Rumble;
        _files = files;
        _main = files[0];
        _decoder = new EvdevDecoder(controller);
        ReadBattery();
        LastState = WithBattery(_decoder.State);
        _reader = new Thread(ReadLoop) { IsBackground = true, Name = $"evdev {Name}" };
    }

    /// <summary>Welche Geräte nur noch wir lesen: die mit Tasten und Sticks.</summary>
    private static bool Grabs(EvdevRole role) =>
        role is not (EvdevRole.Motion or EvdevRole.Touchpad or EvdevRole.WiiAccelerometer or EvdevRole.WiiMotionPlus);

    /// <summary>Öffnen und übernehmen; wirft <see cref="IOException"/>, wenn das nicht geht (Rechte, anderes Programm).</summary>
    public static async Task<EvdevDevice> OpenAsync(EvdevController controller, CancellationToken ct)
    {
        var files = new List<EvdevFile>();
        try
        {
            foreach (var (info, role) in controller.Nodes)
                files.Add(await OpenNodeAsync(info, role, files.Count == 0, ct).ConfigureAwait(false));
            var device = new EvdevDevice(controller, files);
            device._reader.Start();
            return device;
        }
        catch
        {
            foreach (var f in files)
                f.Dispose();
            throw;
        }
    }

    private static async Task<EvdevFile> OpenNodeAsync(EvdevInfo info, EvdevRole role, bool main, CancellationToken ct)
    {
        var file = EvdevFile.Open(info.Path, write: main);
        try
        {
            if (Grabs(role))
            {
                // Erst übernehmen, wenn nichts gedrückt ist – sonst bliebe die Taste für andere Programme hängen.
                for (int i = 0; i < 40 && file.AnyKeyDown(); i++)
                    await Task.Delay(50, ct).ConfigureAwait(false);
                file.Grab();
            }
            return file;
        }
        catch
        {
            file.Dispose();
            throw;
        }
    }

    /// <summary>Weitere Geräte desselben Controllers aufnehmen (Nunchuk angesteckt). Verschwundene bemerkt der Leser selbst.</summary>
    public async Task UpdateNodesAsync(EvdevController controller, CancellationToken ct)
    {
        foreach (var (info, role) in controller.Nodes)
        {
            lock (_gate)
                if (_files.Any(f => f.Path == info.Path))
                    continue;
            var file = await OpenNodeAsync(info, role, main: false, ct).ConfigureAwait(false);
            lock (_gate)
            {
                if (Volatile.Read(ref _closed) != 0)
                {
                    file.Dispose();
                    return;
                }
                _decoder.Add(info, role);
                _files.Add(file);
            }
            Log.Info($"{Name}: {info.Name} dazugekommen");
        }
    }

    private void ReadLoop()
    {
        while (Volatile.Read(ref _closed) == 0)
        {
            EvdevFile[] files;
            lock (_gate)
                files = [.. _files];
            EvdevFile.Wait(files, 250);
            if (Volatile.Read(ref _closed) != 0)
                break;
            if (Environment.TickCount64 >= _nextBattery)
                ReadBattery();
            foreach (var file in files)
            {
                if (file.ReadEvents((type, code, value) => OnEvent(file, type, code, value)))
                    continue;
                if (ReferenceEquals(file, _main))
                {
                    Log.Info($"{Name}: getrennt");
                    RaiseLost();
                    return;
                }
                ControllerState state;
                lock (_gate)
                {
                    _files.Remove(file);
                    _decoder.Remove(file.Path);
                    state = _decoder.State;
                }
                file.Dispose();
                Publish(state);
            }
        }
    }

    private void OnEvent(EvdevFile file, int type, int code, int value)
    {
        ControllerState state;
        lock (_gate)
        {
            if (!_decoder.Process(file.Path, type, code, value))
                return;
            state = _decoder.State;
        }
        if (ReferenceEquals(file, _main))
            _rate.Tick();
        Publish(state);
    }

    private void Publish(ControllerState state)
    {
        state = WithBattery(state);
        LastState = state;
        try
        {
            StateReceived?.Invoke(this, state);
        }
        catch (Exception e)
        {
            Log.Error($"{Name}: Eingabe verarbeiten", e);
        }
    }

    // ---------- Akku und LEDs (/sys) ----------

    private ControllerState WithBattery(ControllerState state) =>
        _battery.Percent < 0 ? state : state with { BatteryPercent = _battery.Percent, Charging = _battery.Charging };

    private void ReadBattery()
    {
        _nextBattery = Environment.TickCount64 + BatteryIntervalMs;
        _battery = ReadBattery(_parent);
    }

    /// <summary>Akkustand aus <c>power_supply</c>; −1, wenn der Treiber keinen meldet.</summary>
    internal static (int Percent, bool Charging) ReadBattery(string parent)
    {
        try
        {
            string folder = Path.Combine(parent, "power_supply");
            if (parent.Length == 0 || !Directory.Exists(folder))
                return (-1, false);
            foreach (string supply in Directory.EnumerateDirectories(folder))
            {
                int percent = int.TryParse(Read(supply, "capacity"), NumberStyles.None, CultureInfo.InvariantCulture, out int p) ? Math.Min(p, 100)
                    : Read(supply, "capacity_level") switch { "Full" => 100, "High" => 75, "Normal" => 50, "Low" => 20, "Critical" => 5, _ => -1 };
                if (percent >= 0)
                    return (percent, Read(supply, "status") == "Charging");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // gerade getrennt
        }
        return (-1, false);

        static string? Read(string folder, string name)
        {
            string file = Path.Combine(folder, name);
            return File.Exists(file) ? File.ReadAllText(file).Trim() : null;
        }
    }

    /// <summary>Spieler-LEDs, soweit der Treiber sie anbietet (Wii, Switch 1 Pro, DualSense; Xbox 360 leuchtet von selbst).</summary>
    public Task SetPlayerAsync(int playerIndex) => Task.Run(() =>
    {
        try
        {
            string folder = Path.Combine(_parent, "leds");
            if (_parent.Length == 0 || !Directory.Exists(folder))
                return;
            foreach (string led in Directory.EnumerateDirectories(folder))
                if (PlayerLed(Path.GetFileName(led), playerIndex, Kind) is { } on)
                    File.WriteAllText(Path.Combine(led, "brightness"), on ? "1" : "0");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Log.Info($"{Name}: Spieler-LEDs nicht gesetzt ({Log.Reason(e)})");
        }
    });

    /// <summary>Muster der fünf DualSense-LEDs je Spieler, wie an der PlayStation 5.</summary>
    private static readonly int[] DualSensePlayers = [0b00100, 0b01010, 0b10101, 0b11011, 0b11111];

    /// <summary>
    /// Soll diese LED leuchten? null = keine Spieler-LED. Namen: „…:white:player-3“ (hid-playstation, hid-nintendo), „…:blue:p2“
    /// (hid-wiimote, zählt ab 0).
    /// </summary>
    internal static bool? PlayerLed(string name, int playerIndex, ControllerKind kind)
    {
        string last = name[(name.LastIndexOf(':') + 1)..];
        int number = last.StartsWith("player-", StringComparison.Ordinal) && int.TryParse(last.AsSpan(7), out int n) ? n - 1
            : last.Length == 2 && last[0] == 'p' && char.IsAsciiDigit(last[1]) ? last[1] - '0' : -1;
        if (number < 0)
            return null;
        return kind == ControllerKind.DualSense
            ? (DualSensePlayers[Math.Min(playerIndex, DualSensePlayers.Length - 1)] & 1 << number) != 0
            : number == playerIndex % 4;
    }

    // ---------- Vibration ----------

    public void SetRumble(byte large, byte small, float strength)
    {
        var motors = ((byte)Math.Min(255f, large * strength), (byte)Math.Min(255f, small * strength));
        if (!_canRumble || motors == _rumble || Volatile.Read(ref _closed) != 0)
            return;
        _rumble = motors;
        try
        {
            _main.Rumble((ushort)(motors.Item1 * 257), (ushort)(motors.Item2 * 257));
        }
        catch (IOException e)
        {
            if (Interlocked.Exchange(ref _rumbleFailed, 1) == 0)
                Log.Warn($"{Name}: {e.Message}");
        }
    }

    public async Task PlayConnectFeedbackAsync()
    {
        SetRumble(0, 160, 1f);
        await Task.Delay(150).ConfigureAwait(false);
        SetRumble(0, 0, 1f);
    }

    private void RaiseLost()
    {
        if (Interlocked.Exchange(ref _lostRaised, 1) == 0)
            Lost?.Invoke(this);
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
            return;
        // Erst wenn der Leser fertig ist, schließen – sonst läse er womöglich aus einem neu vergebenen Deskriptor.
        if (!ReferenceEquals(Thread.CurrentThread, _reader))
            await Task.Run(() => _reader.Join(2000)).ConfigureAwait(false);
        lock (_gate)
        {
            foreach (var f in _files)
                f.Dispose();
            _files.Clear();
        }
        _main.Dispose();
    }

    /// <summary>Berichte je Sekunde.</summary>
    private sealed class RateWindow
    {
        private long _start = Environment.TickCount64;
        private int _count;
        public double Rate { get; private set; }

        public void Tick()
        {
            _count++;
            long now = Environment.TickCount64;
            if (now - _start < 1000)
                return;
            Rate = _count * 1000.0 / (now - _start);
            (_count, _start) = (0, now);
        }
    }
}
