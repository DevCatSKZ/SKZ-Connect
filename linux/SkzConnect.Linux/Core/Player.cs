using SkzConnect.Linux.Output;
using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Core;

/// <summary>
/// Ein Spielerplatz: ein Controller oder ein Joy-Con-Paar mit seinem virtuellen Xbox-360-Controller.
/// Verarbeitung wie unter Windows/Android: zusammenführen → Belegung → Makros → Gyro-Stick → Ausgabe.
/// </summary>
public sealed class Player : IAsyncDisposable
{
    private readonly object _lock = new();
    /// <summary>Druckzeiten für Turbo (beginnt bei jedem Drücken mit „an“).</summary>
    private readonly TurboClock _turbo = new();
    /// <summary>Laufende Makros. Tastatur-Schritte (Key:) entfallen – der Dienst gibt nur ein Gamepad aus.</summary>
    private readonly MacroPlayer _macros = new();
    private readonly Dictionary<IPadDevice, ControllerState> _states = [];
    private readonly Func<Settings> _settings;
    private UInputPad? _pad;

    public int Index { get; }
    public List<IPadDevice> Devices { get; } = [];
    public bool IsPair => Devices.Count == 2;
    public long LastActivityTicks { get; private set; } = Environment.TickCount64;

    /// <summary>Tasten, die zusätzlich eine Kodi-Aktion auslösen können (im Add-on einstellbar).</summary>
    public const ProButtons KodiButtons = ProButtons.Capture | ProButtons.C | ProButtons.GL | ProButtons.GR;
    private ProButtons _lastKodiButtons;

    /// <summary>Eine der <see cref="KodiButtons"/> wurde gedrückt (steigende Flanke).</summary>
    public event Action<Player, ProButtons>? KodiButtonPressed;

    public Player(int index, Func<Settings> settings)
    {
        Index = index;
        _settings = settings;
    }

    public string Name => IsPair ? "Joy-Con-Paar" : Devices.FirstOrDefault()?.Name ?? ControllerKind.Unknown.DisplayName();

    public int BatteryPercent
    {
        get
        {
            var values = Devices.ToList().Select(d => d.LastState?.BatteryPercent ?? -1).Where(v => v >= 0).ToList();
            return values.Count == 0 ? -1 : values.Min();
        }
    }

    public bool Charging => Devices.ToList().Any(d => d.LastState?.Charging == true);

    public bool CanPairWith(IPadDevice device) =>
        Devices.Count == 1 && Devices[0].Kind.IsJoyCon() && device.Kind.IsJoyCon()
        && Devices[0].Kind.IsLeftJoyCon() != device.Kind.IsLeftJoyCon();

    public void AttachOutput(UInputPad? pad)
    {
        lock (_lock)
        {
            if (_pad is not null)
                _pad.Rumble -= OnRumble;
            _pad?.Dispose();
            _pad = pad;
            if (_pad is not null)
                _pad.Rumble += OnRumble;
        }
    }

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
        var settings = _settings();
        PadInput input;
        lock (_lock)
        {
            // Der Lese-Thread kann noch einen Bericht liefern, während der Controller schon entfernt wird.
            if (!Devices.Contains(source))
                return;
            _states[source] = state;
            if (Devices.Count == 2)
            {
                if (Devices.Any(d => !_states.ContainsKey(d)))
                    return;
                var left = Devices.First(d => d.Kind.IsLeftJoyCon());
                var right = Devices.First(d => !d.Kind.IsLeftJoyCon());
                input = Mapping.Merge(_states[left], left.Calibration, _states[right], right.Calibration, settings.PairGyroSource);
            }
            else if (source.Kind.IsJoyCon() && settings.IsUprightJoyCon(source.Address))
            {
                input = Mapping.Normalize(state, source.Calibration, sideways: false) with { Kind = ControllerKind.JoyConPair };
            }
            else
            {
                input = Mapping.Normalize(state, source.Calibration);
            }
        }

        var kodi = input.Buttons & KodiButtons;
        if (input.Kind.IsPlayStation())
            kodi &= ~ProButtons.Capture; // dort der Klick auf das Touchpad – keine Bildschirmfoto-Taste
        var pressed = kodi & ~_lastKodiButtons;
        _lastKodiButtons = kodi;
        if (pressed != 0)
            foreach (var b in (ProButtons[])[ProButtons.Capture, ProButtons.C, ProButtons.GL, ProButtons.GR])
                if (pressed.HasFlag(b))
                    KodiButtonPressed?.Invoke(this, b);

        var output = Mapping.Evaluate(input, settings, turbo: _turbo);
        GamepadState gamepad;
        lock (_macros) // die beiden Joy-Con eines Paars melden sich von eigenen Threads
            gamepad = _macros.Apply(output.Gamepad, output.Macros, Environment.TickCount64);
        bool gyroStick = settings.GyroStickNow == GyroStickMode.Always
                         || settings.GyroStickNow == GyroStickMode.WhileAiming && gamepad.LeftTrigger > 40
                         || output.Specials.HasFlag(SpecialAction.GyroStick);
        bool gyroPaused = output.Specials.HasFlag(SpecialAction.GyroPause);
        if (gyroStick && !gyroPaused && input.Motion is { } motion)
        {
            var (gx, gy) = Mapping.GyroToStick(motion, settings, gamepad.RightX, gamepad.RightY);
            gamepad = gamepad with { RightX = gx, RightY = gy };
        }
        if (gamepad.Buttons != XButtons.None || gamepad.LeftTrigger > 20 || gamepad.RightTrigger > 20
            || Math.Abs((int)gamepad.LeftX) > 8000 || Math.Abs((int)gamepad.LeftY) > 8000
            || Math.Abs((int)gamepad.RightX) > 8000 || Math.Abs((int)gamepad.RightY) > 8000)
            LastActivityTicks = Environment.TickCount64;
        try
        {
            _pad?.Update(gamepad);
        }
        catch (Exception e)
        {
            Log.Error($"Spieler {Index + 1}: Ausgabe", e);
        }
        ScheduleRepeat(source);
        lock (_lock)
            if (Devices.Contains(source)) // sonst stünde der Platz nach dem Leeren in DisposeAsync wieder als verbunden da
                DsuServer.Instance?.Publish(Index, Mac, gamepad, input);
    }

    /// <summary>Kennung für DSU-Clients: Bluetooth-Adresse des (ersten) Controllers.</summary>
    private ulong Mac
    {
        get
        {
            string? address = Devices.FirstOrDefault()?.Address;
            return address is not null && ulong.TryParse(address.Replace(":", ""), System.Globalization.NumberStyles.HexNumber, null, out ulong v)
                ? v : (ulong)(Index + 1);
        }
    }

    private void OnRumble(byte large, byte small)
    {
        var settings = _settings();
        if (!settings.RumbleEnabled)
            large = small = 0;
        foreach (var d in Devices.ToList())
            d.SetRumble(large, small, settings.RumbleStrengthFor(d.Kind));
    }

    public async ValueTask DisposeAsync()
    {
        _closed = true;
        AttachOutput(null);
        List<IPadDevice> devices;
        lock (_lock)
        {
            devices = [.. Devices];
            Devices.Clear();
            DsuServer.Instance?.Clear(Index); // erst nach dem Lösen der Controller: Ab hier veröffentlicht OnState nichts mehr
        }
        foreach (var d in devices)
            await d.DisposeAsync().ConfigureAwait(false);
    }
}
