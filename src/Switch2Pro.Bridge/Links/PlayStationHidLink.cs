using System.Text;
using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Links;

/// <summary>
/// Sony DualShock 4 oder DualSense (auch Edge) über USB oder Bluetooth-Classic-HID.
/// Liest die Eingabeberichte (Buttons, Sticks, analoge Trigger, Gyro, Akku), schickt Vibration und
/// Lichtleiste/Spieler-LEDs zurück. Bei DualSense über Bluetooth wird mit dem ersten Ausgabebericht
/// der verbesserte Modus eingeschaltet (volle Berichte mit Gyro/Akku statt des 10-Byte-Grundberichts).
/// </summary>
internal sealed class PlayStationHidLink : IControllerLink
{
    private readonly HidChannel _hid;
    private readonly CancellationTokenSource _cts = new();
    private readonly RateMeter _rate = new();
    private readonly bool _bluetooth;
    /// <summary>Sony-USB-Adapter: bleibt am PC, auch wenn der Controller dahinter aus ist.</summary>
    private readonly bool _adapter;
    /// <summary>Virtuelles Gerät (z. B. ViGEm-Pad): nie Vibration/Lichtleiste hineinschreiben.</summary>
    private readonly bool _virtual;
    private readonly object _effectGate = new();
    /// <summary>Weckt die Sende-Schleife; sie schickt jeweils den neuesten Stand (Vibration, Lichtleiste, LEDs).</summary>
    private readonly SemaphoreSlim _effectSignal = new(0, int.MaxValue);
    private int _effectPending, _effectFailures, _rumbleSent;
    private int _closed, _lostRaised;

    private byte _rumbleSmall, _rumbleLarge;
    private (byte R, byte G, byte B) _lightbar;
    private int _playerIndex;
    private bool _firmwareHasImprovedRumble;

    public ControllerKind Kind { get; }
    public Transport Transport => _bluetooth ? Transport.Bluetooth : Transport.Usb;
    public string Id { get; }
    /// <summary>Kennung für Einstellungen je Controller: Bluetooth-Adresse bzw. USB-Instanz.</summary>
    public string? Address { get; }
    /// <summary>Spiele sehen den echten Controller sonst doppelt – per HidHide verstecken.</summary>
    public string? HidInstanceId { get; }
    /// <summary>Eigener Gerätename (DualSense Edge u. a.), sonst null = Anzeigename der Art.</summary>
    public string? ProductName { get; private set; }
    public DeviceCalibration Calibration => PlayStationPad.Calibration;
    public ControllerInfo Info { get; private set; } = new();
    public ControllerState? LastState { get; private set; }
    public double ReportRate => _rate.Rate;
    public ReportTrace? Trace { get; } = new();
    public bool IsLost => Volatile.Read(ref _lostRaised) == 1;

    /// <summary>DualSense über Bluetooth sendet volle Berichte erst nach dem ersten Ausgabebericht.</summary>
    public bool EnhancedMode { get; private set; }

    public event Action<IControllerLink, ControllerState>? StateReceived;
    public event Action<IControllerLink>? Lost;

    private PlayStationHidLink(string path, ControllerKind kind, HidChannel hid, bool bluetooth)
    {
        Id = path;
        Kind = kind;
        _hid = hid;
        _bluetooth = bluetooth;
        _adapter = PlayStationPad.IsAdapterPath(path);
        HidInstanceId = UsbNative.GetInstanceId(path);
        Address = bluetooth ? DeviceTree.BluetoothAddress(path) : $"USB:{HidInstanceId ?? path}";
        _playerIndex = -1;
        // Die HID-Suche nimmt virtuelle Pads gar nicht erst an; falls doch einmal eins durchrutscht, darf es keine
        // Vibration und Lichtleiste in ein fremdes (oder das eigene vorige) virtuelle Pad zurückschreiben.
        _virtual = !DeviceTree.IsPhysical(path);
        if (_virtual)
            Log.Warn($"{path}: virtuelles Gerät – Vibration und Lichtleiste werden nicht gesendet");
    }

    public static async Task<PlayStationHidLink> ConnectAsync(string path, ControllerKind kind, CancellationToken ct)
    {
        var hid = new HidChannel(path);
        try
        {
            bool bluetooth = PlayStationPad.IsBluetoothHidPath(path);
            var link = new PlayStationHidLink(path, kind, hid, bluetooth);
            if (link._adapter && !await AdapterHasControllerAsync(hid, ct))
                throw new IOException("kein Controller am USB-Adapter");
            string? product = hid.GetString(serial: false);
            link.ProductName = PlayStationPad.ProductName(path)
                ?? (product is { Length: > 0 } p && !p.StartsWith("HID#", StringComparison.Ordinal) ? p : null);

            // Seriennummer/Firmware per Feature-Bericht (USB: DS4 0x12, DS5 0x09/0x20; BT: nur DS5).
            if (!ct.IsCancellationRequested)
                link.ReadDetails(product);

            // DualSense über Bluetooth: ein erster Ausgabebericht schaltet die vollen Berichte ein
            // und setzt gleich Lichtleiste + Spieler-LEDs (SDL: LED-Reset beim Verbinden).
            if (bluetooth && kind == ControllerKind.DualSense && !link._virtual)
            {
                var report = link.BuildEffect(0, 0);
                await hid.WriteAsync(report, ct);
            }

            link._readTask = Task.Run(() => link.ReadLoopAsync(link._cts.Token));
            Task.Run(() => link.EffectLoopAsync(link._cts.Token)).Forget($"{path}: Ausgabeberichte");
            Log.Info($"{link.ProductName ?? kind.DisplayName()} bereit ({(bluetooth ? "Bluetooth" : "USB")}, {path})");
            return link;
        }
        catch
        {
            hid.Dispose();
            throw;
        }
    }

    /// <summary>Ist am Sony-USB-Adapter ein Controller verbunden? Er meldet das in jedem Bericht (auch ohne Controller).</summary>
    private static async Task<bool> AdapterHasControllerAsync(HidChannel hid, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(1000);
        var buffer = new byte[Math.Max(78, hid.InputLength)];
        try
        {
            int n = await hid.ReadAsync(buffer, timeout.Token);
            return n > 0 && !PlayStationPad.IsEmptyAdapterReport(buffer.AsSpan(0, n));
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false; // sendet nichts – auch dann hängt kein Controller daran
        }
    }

    private Task? _readTask;

    /// <summary>Seriennummer (Bluetooth-Adresse) und Firmware per Feature-Bericht lesen.</summary>
    private void ReadDetails(string? product)
    {
        try
        {
            string? serial = null;
            string? firmware = null;
            if (Kind == ControllerKind.DualSense)
            {
                if (_hid.GetFeatureReport(0x09) is { } sn)
                    serial = PlayStationPad.DualSenseSerial(sn);
                if (_hid.GetFeatureReport(0x20) is { } fw && PlayStationPad.DualSenseFirmware(fw) is { } v)
                {
                    firmware = $"0x{v:X4} ({v >> 8}.{(v & 0xFF) >> 4:X1}{v & 0xF:X1})";
                    _firmwareHasImprovedRumble = v >= 0x0224;
                }
            }
            else
            {
                if (_hid.GetFeatureReport(0x12) is { } sn)
                    serial = PlayStationPad.DualShock4Serial(sn);
            }
            // Bluetooth: die Adresse steht oft schon im Pfad; serielle Kennung ggf. daraus.
            serial ??= _bluetooth ? Address : null;
            Info = new ControllerInfo { SerialNumber = serial, Firmware = firmware };
        }
        catch (Exception e)
        {
            Log.Info($"{Id}: Gerätedetails nicht lesbar ({Log.Reason(e)})");
        }
    }

    private async Task ReadLoopAsync(CancellationToken ct)
    {
        var buffer = new byte[Math.Max(78, _hid.InputLength)];
        try
        {
            while (!ct.IsCancellationRequested)
            {
                int n = await _hid.ReadAsync(buffer, ct);
                if (n == 0)
                {
                    RaiseLost();
                    return;
                }
                if (_adapter && PlayStationPad.IsEmptyAdapterReport(buffer.AsSpan(0, n)))
                {
                    Log.Info($"{ProductName ?? Kind.DisplayName()}: Controller am USB-Adapter ausgeschaltet");
                    RaiseLost();
                    return;
                }
                OnReport(buffer, n);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            if (_closed == 0)
                Log.Info($"{ProductName ?? Kind.DisplayName()}: getrennt ({Log.Reason(e)})");
            RaiseLost();
        }
    }

    /// <summary>Einen empfangenen Eingabebericht zerlegen und melden (eigene Methode: ReadOnlySpan ist nicht async-fähig).</summary>
    private void OnReport(byte[] buffer, int length)
    {
        var report = buffer.AsSpan(0, length);
        bool ok = Kind == ControllerKind.DualSense
            ? PlayStationPad.TryParseDualSense(report, out var state, _bluetooth)
            : PlayStationPad.TryParseDualShock4(report, out state, _bluetooth);
        if (!ok)
            return;
        if (report[0] == 0x31)
            EnhancedMode = true;
        Trace?.Add(Kind, Kind == ControllerKind.DualSense
            ? _bluetooth ? ReportTrace.DualSenseBluetooth : ReportTrace.DualSense
            : _bluetooth ? ReportTrace.DualShock4Bluetooth : ReportTrace.DualShock4, report, state.Buttons);
        _rate.Tick();
        LastState = state;
        try
        {
            StateReceived?.Invoke(this, state);
        }
        catch (Exception e)
        {
            Log.Error($"{Id}: Eingabe verarbeiten", e);
        }
    }

    /// <summary>Ausgabebericht bauen (Vibration + Lichtleiste + Spieler-LEDs, je nach Art).</summary>
    private byte[] BuildEffect(byte small, byte large)
    {
        lock (_effectGate)
        {
            return Kind == ControllerKind.DualSense
                ? PlayStationPad.BuildDualSenseOutput(_bluetooth, small, large, _lightbar, _playerIndex, _firmwareHasImprovedRumble)
                : PlayStationPad.BuildDualShock4Output(_bluetooth, small, large, _lightbar.R, _lightbar.G, _lightbar.B);
        }
    }

    /// <summary>
    /// Neuen Stand zum Senden vormerken. Kehrt sofort zurück: Aufgerufen wird das aus dem ViGEm-Rückkanal
    /// (Vibration vom Spiel) – ein hängender Bluetooth-Schreibvorgang darf ihn nicht blockieren.
    /// </summary>
    private void SendEffect()
    {
        if (_closed != 0 || _virtual)
            return;
        if (Interlocked.Exchange(ref _effectPending, 1) == 0)
            _effectSignal.Release();
    }

    /// <summary>Sende-Schleife: schickt jeweils den zuletzt gewünschten Stand (Zwischenstände entfallen).</summary>
    private async Task EffectLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                await _effectSignal.WaitAsync(ct);
                if (Interlocked.Exchange(ref _effectPending, 0) == 0)
                    continue;
                byte small, large;
                lock (_effectGate)
                    (small, large) = (_rumbleSmall, _rumbleLarge);
                var report = BuildEffect(small, large);
                try
                {
                    if (await WriteEffectAsync(report, ct))
                    {
                        Volatile.Write(ref _rumbleSent, (small | large) != 0 ? 1 : 0);
                        _effectFailures = 0;
                    }
                    else if (_effectFailures++ == 0)
                    {
                        Log.Warn($"{Id}: Ausgabebericht nicht gesendet");
                    }
                }
                catch (Exception e) when (e is not (OperationCanceledException or ObjectDisposedException or OutOfMemoryException))
                {
                    // Nur den ersten Fehler einer Folge melden; die nächsten Wünsche werden weiter versucht.
                    if (_closed == 0 && _effectFailures++ == 0)
                        Log.Warn($"{Id}: Ausgabebericht fehlgeschlagen ({Log.Reason(e)})");
                }
            }
        }
        catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
        {
            // Verbindung beendet
        }
    }

    /// <summary>Ausgabebericht schreiben; true, wenn er raus ist.</summary>
    private async Task<bool> WriteEffectAsync(byte[] report, CancellationToken ct)
    {
        var write = _hid.WriteAsync(report, ct);
        try
        {
            await write.WaitAsync(TimeSpan.FromMilliseconds(500), ct);
            return true;
        }
        catch (TimeoutException)
        {
            write.Forget($"{Id}: Ausgabebericht"); // läuft noch – einen späteren Fehler trotzdem beobachten
        }
        catch (OperationCanceledException) when (!write.IsCompleted)
        {
            write.Forget($"{Id}: Ausgabebericht");
            throw;
        }
        // Bluetooth-Stacks lehnen WriteFile für Ausgabeberichte teils ab (hängt) → über den Steuerkanal.
        return _hid.SetOutputReport(report);
    }

    public void SetRumble(byte large, byte small, float strength)
    {
        lock (_effectGate)
        {
            _rumbleLarge = (byte)Math.Round(large * strength);
            _rumbleSmall = (byte)Math.Round(small * strength);
        }
        SendEffect();
    }

    /// <summary>Spielernummer → Lichtleiste (DualShock 4) bzw. Spieler-LEDs + Lichtleiste (DualSense).</summary>
    public Task SetPlayerAsync(int playerIndex)
    {
        lock (_effectGate)
        {
            _playerIndex = playerIndex;
            _lightbar = PlayStationPad.LightbarColor(playerIndex);
        }
        SendEffect();
        return Task.CompletedTask;
    }

    /// <summary>Lichtleiste, die ein Spiel gesetzt hat (über den virtuellen DualShock 4), an den echten weitergeben.</summary>
    public Task SetLightbarAsync(byte r, byte g, byte b)
    {
        lock (_effectGate)
            _lightbar = (r, g, b);
        SendEffect();
        return Task.CompletedTask;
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
        _cts.Cancel();
        // Lief zuletzt Vibration (z. B. von Hand getrennt, Controller hängt noch am Kabel): einmal „aus“ schicken –
        // die Sende-Schleife ist schon beendet und hätte den Stopp aus Player.StopRumble evtl. nicht mehr gesendet.
        if (Volatile.Read(ref _rumbleSent) == 1)
        {
            var stop = _hid.WriteAsync(BuildEffect(0, 0), CancellationToken.None);
            try
            {
                await stop.WaitAsync(TimeSpan.FromMilliseconds(200));
            }
            catch (TimeoutException)
            {
                stop.Forget($"{Id}: Vibration aus"); // hängt – einen späteren Fehler trotzdem beobachten
            }
            catch (Exception)
            {
                // Controller schon weg.
            }
        }
        _hid.Dispose();
    }
}
