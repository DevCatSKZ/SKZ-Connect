using Android.Hardware.Lights;
using Android.OS;
using Android.Views;
using SkzConnect.Android.Core;
using SkzConnect.Android.Output;
using Switch2Pro.Protocol;
using Exception = System.Exception;
using Process = Java.Lang.Process;

namespace SkzConnect.Android.Evdev;

/// <summary>
/// Controller, den Android selbst anbindet (PlayStation, Xbox, Wii, Switch 1 Pro, 8BitDo …), per USB oder Bluetooth.
/// SKZ Connect übernimmt ihn: Die Tasten gehen nur noch hierher, Spiele bekommen sie mit Belegung, Profil und Turbo über den
/// virtuellen Controller. Gelesen wird über <c>EvdevHelper.java</c> mit den Rechten von Shizuku oder Root.
/// </summary>
public sealed class EvdevDevice : IPadDevice
{
    private const int BatteryIntervalMs = 10_000, OpenTimeoutMs = 8_000;

    private readonly object _gate = new(), _writeLock = new();
    private readonly EvdevController _controller;
    private readonly EvdevDecoder _decoder;
    private readonly Process _process;
    private readonly Stream _stdin;
    private readonly List<string?> _paths = []; // Nummer beim Helfer → Eingabegerät (null = wieder weg)
    private readonly InputDevice? _input;
    private readonly bool _canRumble;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private LightsManager.LightsSession? _lights;
    private (byte Large, byte Small) _rumble;
    private (int Percent, bool Charging) _battery = (-1, false);
    private long _nextBattery, _rateStart = System.Environment.TickCount64;
    private int _closed, _lostRaised, _reports;

    public ControllerKind Kind => _controller.Kind;
    public string Name => Kind == ControllerKind.Gamepad ? _controller.Name : Texts.ShortName(Kind);
    public string Address => _controller.Address;
    /// <summary>Eingabegerät mit den Tasten, z. B. <c>/dev/input/event7</c>.</summary>
    public string Path => _controller.Main.Path;
    public DeviceCalibration Calibration
    {
        get
        {
            lock (_gate)
                return _decoder.Calibration;
        }
    }
    public string? SerialNumber => null;
    public string? Firmware => null;
    public ControllerState? LastState { get; private set; }
    public double ReportRate { get; private set; }
    public bool IsLost => Volatile.Read(ref _lostRaised) == 1;

    public event Action<IPadDevice, ControllerState>? StateReceived;
    public event Action<IPadDevice>? Lost;

    private EvdevDevice(EvdevController controller, int twin, Process process)
    {
        _controller = controller;
        _process = process;
        _stdin = process.OutputStream!;
        _decoder = new EvdevDecoder(controller);
        _input = EvdevSystem.DeviceOf(controller.Main, twin);
        _canRumble = _input is not null && EvdevSystem.HasVibrator(_input);
        ReadBattery();
        LastState = WithBattery(_decoder.State);
    }

    /// <summary>Welche Geräte nur noch wir lesen: die mit Tasten und Sticks.</summary>
    private static bool Grabs(EvdevRole role) =>
        role is not (EvdevRole.Motion or EvdevRole.Touchpad or EvdevRole.WiiAccelerometer or EvdevRole.WiiMotionPlus);

    /// <summary>Öffnen und übernehmen; wirft <see cref="IOException"/> oder <see cref="TimeoutException"/>, wenn das nicht geht.</summary>
    public static async Task<EvdevDevice> OpenAsync(IPrivilegedShell shell, EvdevController controller, int twin,
        IReadOnlyDictionary<string, IReadOnlySet<int>> pressed, CancellationToken ct)
    {
        string apk = global::Android.App.Application.Context.PackageCodePath!;
        var device = new EvdevDevice(controller, twin, shell.Start(EvdevHelperProtocol.Command(apk)));
        try
        {
            new Thread(device.ReadLoop) { IsBackground = true, Name = $"evdev {controller.Name}" }.Start();
            new Thread(device.ReadErrors) { IsBackground = true, Name = "evdev-Fehler" }.Start();
            foreach (var (info, role) in controller.Nodes)
                device.Open(info, role, pressed);
            await device._ready.Task.WaitAsync(TimeSpan.FromMilliseconds(OpenTimeoutMs), ct).ConfigureAwait(false);
            return device;
        }
        catch
        {
            device.Dispose();
            throw;
        }
    }

    private void Open(EvdevInfo info, EvdevRole role, IReadOnlyDictionary<string, IReadOnlySet<int>> pressed)
    {
        int index;
        lock (_gate)
        {
            index = _paths.Count;
            _paths.Add(info.Path);
        }
        IEnumerable<int> keys = pressed.TryGetValue(info.Path, out var held) ? held : [];
        byte[] line = System.Text.Encoding.UTF8.GetBytes(EvdevHelperProtocol.Open(index, info.Path, Grabs(role), keys));
        lock (_writeLock)
        {
            _stdin.Write(line, 0, line.Length);
            _stdin.Flush();
        }
    }

    /// <summary>Weitere Geräte desselben Controllers aufnehmen (Nunchuk angesteckt). Verschwundene meldet der Helfer.</summary>
    public void UpdateNodes(EvdevController controller, IReadOnlyDictionary<string, IReadOnlySet<int>> pressed)
    {
        foreach (var (info, role) in controller.Nodes)
        {
            lock (_gate)
            {
                if (_paths.Contains(info.Path))
                    continue;
                _decoder.Add(info, role);
            }
            Open(info, role, pressed);
            Log.Info($"{Name}: {info.Name} dazugekommen");
        }
    }

    // ---------- Lesen ----------

    private void ReadLoop()
    {
        var stream = _process.InputStream!;
        var block = new byte[EvdevHelperProtocol.RecordSize];
        try
        {
            while (Volatile.Read(ref _closed) == 0)
            {
                stream.ReadExactly(block);
                if (!Handle(EvdevHelperProtocol.Read(block)))
                    break;
            }
        }
        catch (Exception e)
        {
            // Prozess beendet (Shizuku neu gestartet) oder von uns geschlossen
            if (Volatile.Read(ref _closed) == 0)
                Log.Warn($"{Name}: Helfer beendet ({Log.Reason(e)})");
        }
        _ready.TrySetException(new IOException("Der Helfer zum Lesen des Controllers ist beendet."));
        if (Volatile.Read(ref _closed) == 0 && Interlocked.Exchange(ref _lostRaised, 1) == 0)
            Lost?.Invoke(this);
    }

    /// <summary>false = Controller getrennt oder nicht übernommen.</summary>
    private bool Handle(EvdevRecord r)
    {
        string? path;
        ControllerState state;
        lock (_gate)
        {
            path = r.Device < _paths.Count ? _paths[r.Device] : null;
            if (path is null)
                return true;
            bool main = r.Device == 0;
            if (r.Type == EvdevHelperProtocol.StatusType)
            {
                switch (r.Code)
                {
                    case EvdevHelperProtocol.StatusGrabbed when main:
                        _ready.TrySetResult();
                        return true;
                    case EvdevHelperProtocol.StatusOpenFailed or EvdevHelperProtocol.StatusGrabFailed when main:
                        _ready.TrySetException(new IOException(r.Code == EvdevHelperProtocol.StatusGrabFailed
                            ? "Ein anderes Programm hat den Controller schon übernommen." : "Der Controller lässt sich nicht öffnen."));
                        return false;
                    case EvdevHelperProtocol.StatusGone when main:
                        return false;
                    case EvdevHelperProtocol.StatusGone or EvdevHelperProtocol.StatusOpenFailed:
                        _paths[r.Device] = null;
                        _decoder.Remove(path);
                        break;
                    default:
                        return true;
                }
            }
            else
            {
                if (!_decoder.Process(path, r.Type, r.Code, r.Value))
                    return true;
                if (main)
                    CountReport();
            }
            state = _decoder.State;
        }
        if (System.Environment.TickCount64 >= _nextBattery)
            ReadBattery();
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
        return true;
    }

    private void CountReport()
    {
        _reports++;
        long now = System.Environment.TickCount64;
        if (now - _rateStart < 1000)
            return;
        ReportRate = _reports * 1000.0 / (now - _rateStart);
        (_reports, _rateStart) = (0, now);
    }

    private void ReadErrors()
    {
        try
        {
            using var reader = new StreamReader(_process.ErrorStream!);
            while (reader.ReadLine() is { } line)
                Log.Warn($"{Name}: {line}");
        }
        catch (Exception)
        {
            // Prozess beendet
        }
    }

    // ---------- Akku, Spieler-LED und Vibration über Android ----------

    private ControllerState WithBattery(ControllerState state) =>
        _battery.Percent < 0 ? state : state with { BatteryPercent = _battery.Percent, Charging = _battery.Charging };

    /// <summary>Akkustand gibt es erst ab Android 12.</summary>
    private void ReadBattery()
    {
        _nextBattery = System.Environment.TickCount64 + BatteryIntervalMs;
        if (!OperatingSystem.IsAndroidVersionAtLeast(31) || _input is null)
            return;
        try
        {
            using var battery = _input.BatteryState;
            _battery = battery.IsPresent && battery.Capacity is >= 0f and <= 1f
                ? ((int)MathF.Round(battery.Capacity * 100), battery.Status == (int)BatteryStatus.Charging) : (-1, false);
        }
        catch (Exception e)
        {
            Log.Info($"{Name}: Akkustand nicht lesbar ({Log.Reason(e)})");
            _nextBattery = long.MaxValue;
        }
    }

    /// <summary>Spieler-LEDs, soweit Android sie anbietet (ab Android 12, z. B. DualSense und Switch 1 Pro).</summary>
    public Task SetPlayerAsync(int playerIndex) => Task.Run(() =>
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(33) || _input is null)
            return;
        try
        {
            var manager = _input.LightsManager;
            var request = new LightsRequest.Builder();
            bool any = false;
            foreach (var light in manager.Lights)
            {
                if ((int)light.Type != LightTypePlayerId)
                    continue;
                request.AddLight(light, new LightState.Builder().SetPlayerId(playerIndex + 1).Build());
                any = true;
            }
            if (!any)
                return;
            _lights ??= manager.OpenSession();
            _lights.RequestLights(request.Build());
        }
        catch (Exception e)
        {
            Log.Info($"{Name}: Spieler-LED nicht gesetzt ({Log.Reason(e)})");
        }
    });

    private const int LightTypePlayerId = 10002; // Light.LIGHT_TYPE_PLAYER_ID

    public void SetRumble(byte large, byte small, float strength)
    {
        var motors = ((byte)Math.Min(255f, large * strength), (byte)Math.Min(255f, small * strength));
        if (!_canRumble || motors == _rumble || Volatile.Read(ref _closed) != 0)
            return;
        _rumble = motors;
        Vibrate(motors.Item1, motors.Item2);
    }

    private void Vibrate(int large, int small)
    {
        try
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                var manager = _input!.VibratorManager;
                if (large == 0 && small == 0)
                {
                    manager.Cancel();
                    return;
                }
                int[] ids = manager.GetVibratorIds() ?? [];
                var both = CombinedVibration.StartParallel();
                if (ids.Length < 2)
                {
                    both.AddVibrator(ids.FirstOrDefault(), Lasting(Math.Max(large, small)));
                }
                else
                {
                    if (large > 0)
                        both.AddVibrator(ids[0], Lasting(large)); // 0 = starker Motor
                    if (small > 0)
                        both.AddVibrator(ids[1], Lasting(small));
                }
                manager.Vibrate(both.Combine());
                return;
            }
            var vibrator = _input!.Vibrator!;
            if (large == 0 && small == 0)
                vibrator.Cancel();
            else
                vibrator.Vibrate(Lasting(Math.Max(large, small)));
        }
        catch (Exception e)
        {
            Log.Warn($"{Name}: Vibration ({Log.Reason(e)})");
        }
    }

    /// <summary>Vibration, die bis zur nächsten Änderung anhält. Bis Android 11 gilt nur das Muster aus/an, nicht die Stärke.</summary>
    private static VibrationEffect Lasting(int amplitude) =>
        VibrationEffect.CreateWaveform([0, 1000], [0, amplitude], 0)!;

    public async Task PlayConnectFeedbackAsync()
    {
        SetRumble(0, 160, 1f);
        await Task.Delay(150).ConfigureAwait(false);
        SetRumble(0, 0, 1f);
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
            return;
        if (_canRumble && _rumble != default)
            Vibrate(0, 0);
        try
        {
            _stdin.Close(); // der Helfer endet damit von selbst und gibt den Controller frei
        }
        catch (Exception)
        {
        }
        _process.Destroy();
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            _lights?.Close();
    }
}
