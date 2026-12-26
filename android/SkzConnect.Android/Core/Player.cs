using SkzConnect.Android.Output;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Core;

/// <summary>
/// Ein Spielerplatz: ein Controller oder ein Joy-Con-Paar, dazu sein Ausgabeweg (virtueller Controller/Touch).
/// Die Verarbeitung entspricht der Windows-Version (Player.cs): zusammenführen → Belegung → Gyro-Stick → Ausgabe.
/// </summary>
public sealed class Player : IDisposable
{
    private readonly object _lock = new();
    /// <summary>Druckzeiten für Turbo (beginnt bei jedem Drücken mit „an“).</summary>
    private readonly TurboClock _turbo = new();
    private readonly Dictionary<IPadDevice, ControllerState> _states = [];
    private readonly OutputSlot _output;

    public int Index { get; set; }
    public List<IPadDevice> Devices { get; } = [];
    public bool IsPair => Devices.Count == 2;

    /// <summary>Zuletzt ausgegebener Gamepad-Zustand (für die Testanzeige).</summary>
    public GamepadState LastGamepad { get; private set; }
    public PadInput? LastInput { get; private set; }
    public bool HasOutput => _output.Active;

    /// <summary>Virtueller Controller ausgefallen – der Dienst legt ihn neu an.</summary>
    public bool OutputBroken => _output.Broken;

    public Player(int index)
    {
        Index = index;
        _output = new OutputSlot(OnRumble);
    }

    public string Name => IsPair ? "Joy-Con-Paar" : Devices.FirstOrDefault()?.Name ?? Texts.ShortName(ControllerKind.Unknown);

    public int BatteryPercent
    {
        get
        {
            int best = -1;
            foreach (var d in Devices)
            {
                int v = d.LastState?.BatteryPercent ?? -1;
                if (v >= 0 && (best < 0 || v < best))
                    best = v;
            }
            return best;
        }
    }

    public bool Charging => Devices.Any(d => d.LastState?.Charging == true);

    /// <summary>Bluetooth-Adresse des ersten Geräts (für den DSU-Server).</summary>
    public ulong Mac => Devices.Count > 0 ? AppPrefs.ParseAddress(Devices[0].Address) : 0;

    private bool _warn15, _warn5;

    /// <summary>Akku-Warnungstext bei ≤15 % bzw. ≤5 % – je Verbindung höchstens einmal (wie unter Windows).</summary>
    public string? CheckBattery()
    {
        int percent = BatteryPercent;
        if (percent < 0)
            return null;
        if (Charging || percent > 20)
        {
            _warn15 = _warn5 = false;
            return null;
        }
        if (percent <= 5 && !_warn5)
        {
            _warn5 = true;
            return L.F("{0}: Akku fast leer ({1} %) – bitte laden", Name, percent);
        }
        if (percent <= 15 && !_warn15)
        {
            _warn15 = true;
            return L.F("{0}: Akku fast leer ({1} %)", Name, percent);
        }
        return null;
    }

    /// <summary>Kann <paramref name="device"/> mit dem einzelnen Joy-Con dieses Spielers ein Paar bilden?</summary>
    public bool CanPairWith(IPadDevice device) =>
        Devices.Count == 1 && Devices[0].Kind.IsJoyCon() && device.Kind.IsJoyCon()
        && Devices[0].Kind.IsLeftJoyCon() != device.Kind.IsLeftJoyCon();

    /// <summary>Ausgabe setzen bzw. ersetzen; ist der Spieler schon getrennt, wird <paramref name="pad"/> sofort entsorgt.</summary>
    public void AttachOutput(IVirtualPad? pad) => _output.Attach(pad);

    public void Add(IPadDevice device)
    {
        lock (_lock)
            Devices.Add(device);
    }

    public void Remove(IPadDevice device)
    {
        lock (_lock)
        {
            Devices.Remove(device);
            _states.Remove(device);
        }
    }

    /// <summary>Verarbeitung der Reihe nach: Berichte kommen von mehreren Threads, dazu die Wiederholung.</summary>
    private readonly object _process = new();
    private Timer? _repeat;
    private volatile bool _closed;
    private const int RepeatMs = 10;

    public void OnState(IPadDevice source, ControllerState state)
    {
        lock (_process)
            Process(source, state);
    }

    /// <summary>
    /// Makros und „kurz, lang, doppelt“ laufen nach der Uhr weiter. Controller über den Kernel melden aber nur Änderungen –
    /// solange etwas läuft, den letzten Stand erneut verarbeiten.
    /// </summary>
    private void ScheduleRepeat(IPadDevice source)
    {
        bool macros;
        lock (_macros)
            macros = _macros.Active;
        _repeat?.Dispose();
        _repeat = _closed || !macros && !_turbo.Pending ? null : new Timer(_ =>
        {
            lock (_process)
            {
                ControllerState? last;
                lock (_lock)
                    last = Devices.Contains(source) ? _states.GetValueOrDefault(source) : null;
                if (last is not null && !_closed)
                    Process(source, last);
            }
        }, null, RepeatMs, Timeout.Infinite);
    }

    private void Process(IPadDevice source, ControllerState state)
    {
        var settings = AppPrefs.Settings;
        PadInput input;
        lock (_lock)
        {
            _states[source] = state;
            if (Devices.Count == 2)
            {
                IPadDevice? left = null, right = null;
                bool missing = false;
                foreach (var d in Devices)
                {
                    if (!_states.ContainsKey(d))
                        missing = true;
                    if (d.Kind.IsLeftJoyCon())
                        left = d;
                    else
                        right = d;
                }
                if (missing || left is null || right is null)
                    return;
                input = Mapping.Merge(_states[left], left.Calibration, _states[right], right.Calibration, settings.PairGyroSource);
            }
            else if (source.Kind.IsJoyCon() && settings.IsUprightJoyCon(source.Address))
            {
                // Hochkant: Tasten unter ihren echten Namen, daher Belegung „Joy-Con-Paar“ (wie Windows).
                input = Mapping.Normalize(state, source.Calibration, sideways: false) with { Kind = ControllerKind.JoyConPair };
            }
            else
            {
                input = Mapping.Normalize(state, source.Calibration);
            }
        }

        var output = Mapping.Evaluate(input, settings, turbo: _turbo);
        GamepadState gamepad;
        lock (_macros)
            gamepad = _macros.Apply(output.Gamepad, output.Macros, System.Environment.TickCount64);
        bool gyroStick = settings.GyroStickNow == GyroStickMode.Always
                         || settings.GyroStickNow == GyroStickMode.WhileAiming && gamepad.LeftTrigger > 40
                         || output.Specials.HasFlag(SpecialAction.GyroStick);
        bool gyroPaused = output.Specials.HasFlag(SpecialAction.GyroPause);
        if (gyroStick && !gyroPaused && input.Motion is { } motion)
        {
            var (gx, gy) = Mapping.GyroToStick(motion, settings, gamepad.RightX, gamepad.RightY);
            gamepad = gamepad with { RightX = gx, RightY = gy };
        }
        LastInput = input;
        LastGamepad = gamepad;
        DsuServer.Instance?.Publish(Index, Mac, gamepad, input);
        try
        {
            _output.Update(gamepad);
        }
        catch (Exception e)
        {
            Log.Error($"Spieler {Index + 1}: Ausgabe", e);
        }
        ScheduleRepeat(source);
    }

    /// <summary>Laufende Makros. Tastatur-Schritte (Key:) entfallen – unter Android gibt es keine Tastatur-Ausgabe.</summary>
    private readonly MacroPlayer _macros = new();

    private void OnRumble(byte large, byte small)
    {
        var settings = AppPrefs.Settings;
        if (!settings.RumbleEnabled)
            large = small = 0;
        foreach (var d in Devices.ToList())
            d.SetRumble(large, small, settings.RumbleStrength);
    }

    public void Dispose()
    {
        _closed = true;
        _output.Close();
        lock (_macros)
            _macros.Clear();
        foreach (var d in Devices.ToList())
            d.Dispose();
        Devices.Clear();
    }
}
