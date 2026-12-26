using System.Collections.Concurrent;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Radios;
using Windows.Security.Cryptography;

namespace Switch2Pro.Bridge;

/// <summary>
/// Findet alle unterstützten Controller und ordnet sie Spielern zu:
/// Switch-2-Controller über ihre Bluetooth-LE-Werbung, Switch-1-Controller über die HID-Geräte,
/// die Windows nach der normalen Bluetooth-Kopplung bereitstellt. Zwei Joy-Con werden automatisch
/// zu einem Controller zusammengefasst.
/// </summary>
internal sealed partial class ControllerManager : IAsyncDisposable
{
    internal const int MaxPlayers = 8;

    private readonly Func<Settings> _settings;
    private readonly IPadFactory _factory;
    private readonly BluetoothLEAdvertisementWatcher _watcher = new() { ScanningMode = BluetoothLEScanningMode.Active };
    private readonly ConcurrentDictionary<string, IControllerLink> _links = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, byte> _connecting = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, long> _retryAfter = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// Von Hand (oder wegen Inaktivität) getrennte Controller → Zeitpunkt der letzten Werbung. Solange der Controller
    /// ohne Pause weiter wirbt, wird er nicht wieder verbunden; erst ein neuer Tastendruck (Werbung nach einer Pause) verbindet.
    /// </summary>
    private readonly ConcurrentDictionary<string, long> _suppressed = new(StringComparer.OrdinalIgnoreCase);
    private readonly System.Threading.Timer _inactivityTimer;
    /// <summary>Geräte, deren Verbindungsfehler schon gemeldet wurde (nicht bei jedem neuen Versuch wieder).</summary>
    private readonly ConcurrentDictionary<string, byte> _unreachable = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Geräte, die wegen voller Spielerplätze abgewiesen wurden – Meldung einmal je Versuch des Benutzers.</summary>
    private readonly RefusalNotices _refusedFull = new();
    /// <summary>Von Hand getrennte Controller am Kabel, über XInput oder Bluetooth-HID (bis sie wirklich weg waren).</summary>
    private readonly ReconnectLocks _locks = new();
    /// <summary>Bluetooth-Kennung → Seriennummer eines Controllers, der zugleich am USB-Kabel steckt (siehe <see cref="IsOnCable"/>).</summary>
    private readonly ConcurrentDictionary<string, string> _onCable = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Player> _players = [];
    private readonly object _playerGate = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly System.Threading.Timer _restartTimer;
    private readonly List<Task> _tasks = [];
    private volatile bool _disposed;

    public event Action? Changed;

    /// <summary>Aktuelle Einstellungen (Namen, Plätze …) – nur lesen.</summary>
    public Settings Settings => _settings();
    public event Action<string>? Notify;
    /// <summary>Verbinden/Trennen eines Controllers – je nach Einstellung meldet SKZ Connect oder Windows.</summary>
    public event Action<string>? ConnectionNotify;
    /// <summary>Controller wurde verbunden (gleichzeitig mit der Verbindungsmeldung) – für die Einblendung am Bildschirmrand.</summary>
    public event Action<IControllerLink>? LinkConnected;
    /// <summary>Ein Joy-Con wurde getrennt (true) bzw. wieder zum Paar gefügt (false) – Adresse zum Merken.</summary>
    public event Action<string, bool>? JoyConModeChanged;
    /// <summary>Ein Switch-2-Controller wurde verbunden (Adresse, Art) – zum Merken für das Wiederverbinden per Tastendruck.</summary>
    public event Action<string, ControllerKind>? ControllerConnected;

    /// <summary>Bluetooth-Problem als Text für die Anzeige (null = bereit); der Zustand selbst steht in <see cref="Bluetooth"/>.</summary>
    public string? AdapterProblem { get; private set; }

    /// <summary>Zustand des Bluetooth-Adapters (für die Kodi-status.json und Entscheidungen – nicht aus dem Text ableiten).</summary>
    public BluetoothAdapterState Bluetooth { get; private set; } = BluetoothAdapterState.On;

    /// <summary>Bluetooth-Adresse dieses PCs (für Kopplung und Wiederverbinden per Tastendruck).</summary>
    private ulong _hostAddress;

    public ControllerManager(Func<Settings> settings, IPadFactory factory)
    {
        _settings = settings;
        _factory = factory;
        _watcher.Received += OnAdvertisement;
        _watcher.Stopped += OnWatcherStopped;
        _restartTimer = new System.Threading.Timer(_ => StartBluetoothAsync().Forget("Bluetooth-Suche starten"), null, Timeout.Infinite, Timeout.Infinite);
        _inactivityTimer = new System.Threading.Timer(_ => CheckInactivity(), null, 10_000, 10_000);
    }

    /// <summary>Einstellungen wurden hier geändert (z. B. Gyro kalibriert) und sollen gespeichert werden.</summary>
    public event Action? SaveRequested;

    public void RequestSave() => SaveRequested?.Invoke();

    /// <summary>
    /// Alle Controller eines Spielers trennen. Sie verbinden sich erst nach dem nächsten Tastendruck wieder, am Kabel erst
    /// nach dem Abziehen. <paramref name="byUser"/> = false (Inaktivität): keine Sperre bis zum Ausschalten – lässt sich die
    /// Bluetooth-Verbindung nicht beenden, soll der Controller beim Weiterspielen nicht tot wirken.
    /// </summary>
    public void Disconnect(Player player, string reason = "getrennt", bool byUser = true)
    {
        foreach (var link in player.Links)
        {
            _suppressed[link.Id] = Environment.TickCount64;
            string? address = link.Transport == Transport.Bluetooth ? BluetoothConnection.AddressOf(link) : null;
            if (byUser && link.Transport != Transport.BluetoothLE)
                _locks.Add(link.Id, link.Transport switch
                {
                    Transport.XInput => ReconnectLocks.Source.XInput,
                    Transport.Bluetooth => ReconnectLocks.Source.HidBluetooth,
                    _ => link is Switch2UsbLink ? ReconnectLocks.Source.Usb : ReconnectLocks.Source.HidCable,
                }, address);
            // Am Kabel getrennt, aber zugleich per Bluetooth verbunden (Sony): nicht gleich darüber wieder aufnehmen.
            if (link.Transport == Transport.Usb && link.Info.SerialNumber is { } serial)
                foreach (var (id, onCable) in _onCable)
                    if (onCable == serial && id.StartsWith(@"\\?\", StringComparison.Ordinal))
                        _locks.Add(id, ReconnectLocks.Source.HidBluetooth, serial);
            Log.Info($"{link.Id}: {reason}");
            Track(Task.Run(async () =>
            {
                // Switch 1: schlafen legen (sonst hält Windows die Verbindung). Antwort kommt evtl. nicht mehr.
                var sleep = link.SleepAsync();
                sleep.Forget($"{link.Id}: schlafen legen"); // Fehler auch nach Ablauf der Wartezeit beobachten
                await Task.WhenAny(sleep, Task.Delay(1000));
                await RemoveLinkAsync(link);
                // Sony und Wii kennen keinen Schlafbefehl: Bluetooth-Verbindung beenden, dann schalten sie sich selbst aus.
                // Sonst hielte Windows sie wach, und die HID-Suche fände sie gleich wieder.
                if (link is PlayStationHidLink { Transport: Transport.Bluetooth } or WiimoteHidLink
                    && !BluetoothConnection.Disconnect(address))
                    Log.Info($"{link.Id}: Bluetooth-Verbindung nicht beendet – Controller bitte selbst ausschalten");
            }));
        }
    }

    /// <summary>Verbindungen, für die schon vor schwachem Bluetooth gewarnt wurde (einmal je Verbindung).</summary>
    private readonly ConcurrentDictionary<IControllerLink, byte> _weakWarned = new();
    private readonly ConcurrentDictionary<IControllerLink, long> _connectedSince = new();

    /// <summary>
    /// Schwache Bluetooth-Verbindung erkennen: Liefert ein Controller nach dem Verbinden dauerhaft weniger als 20 Berichte/s
    /// (normal: 33–60), stört meist etwas (USB-3-Geräte, Funkkopfhörer, schwacher Adapter) – einmal mit Tipp melden.
    /// </summary>
    private void CheckWeakConnections()
    {
        long now = Environment.TickCount64;
        foreach (var link in _links.Values)
        {
            // Wii sendet nur bei Änderung – wenige Berichte im Ruhezustand sind dort kein Zeichen schwachen Funks.
            if (link.Transport == Transport.Usb || link is DemoLink or WiimoteHidLink)
                continue;
            long since = _connectedSince.GetOrAdd(link, now);
            if (now - since < 20_000 || link.ReportRate >= 20 || link.ReportRate <= 0 || !_weakWarned.TryAdd(link, 0))
                continue;
            Log.Warn($"{link.Id}: schwache Verbindung ({link.ReportRate:F0} Berichte/s)");
            Notify?.Invoke($"{link.Kind.DisplayName()}: schwache Bluetooth-Verbindung ({link.ReportRate:F0} statt 33–60 Berichte/s). " +
                           "Tipp: Bluetooth-Stick per Verlängerung näher an den Controller, weg von USB-3-Anschlüssen und Funkkopfhörern.");
        }
        var current = _links.Values.ToHashSet();
        foreach (var gone in _connectedSince.Keys.Where(l => !current.Contains(l)).ToList())
        {
            _connectedSince.TryRemove(gone, out _);
            _weakWarned.TryRemove(gone, out _);
        }
    }

    private void CheckInactivity()
    {
        CheckWeakConnections();
        int minutes = _settings().InactivityMinutes;
        if (minutes <= 0 || _disposed)
            return;
        foreach (var player in Players)
        {
            // Am USB-Kabel lädt der Controller ohnehin – dort nicht trennen. Xbox-Controller ebenso wenig: SKZ Connect liest
            // sie nur mit, ausschalten kann sie nur Windows bzw. der Controller selbst – Trennen spart dort keinen Akku.
            if (Environment.TickCount64 - player.LastActivity < minutes * 60_000L
                || player.Links.Any(l => l.Transport is Transport.Usb or Transport.XInput))
                continue;
            ConnectionNotify?.Invoke($"Spieler {player.Index + 1}: nach {minutes} min ohne Eingabe getrennt");
            Disconnect(player, $"nach {minutes} min ohne Eingabe getrennt", byUser: false);
        }
    }

    public IReadOnlyList<Player> Players
    {
        get { lock (_playerGate) return _players.OrderBy(p => p.Index).ToList(); }
    }

    public bool IsConnecting => !_connecting.IsEmpty;

    public async Task StartAsync()
    {
        Track(Task.Run(ReleaseHiddenVirtualPadsAsync));
        await StartBluetoothAsync();
        Track(Task.Run(() => HidScanLoopAsync(_cts.Token)));
    }

    private void Track(Task task)
    {
        lock (_tasks)
        {
            _tasks.RemoveAll(t => t.IsCompleted);
            _tasks.Add(task);
        }
    }

    // ---------- Bluetooth LE (Switch 2) ----------

    private async Task StartBluetoothAsync()
    {
        if (_disposed)
            return;
        var (state, problem) = await CheckAdapterAsync();
        if (_disposed)
            return; // während der Prüfung beendet
        // Nur bei Änderung melden und protokollieren (die Prüfung läuft alle 5 s, solange ein Problem besteht).
        if (problem != AdapterProblem)
        {
            if (problem is not null)
            {
                Log.Warn(problem);
                Notify?.Invoke(problem + " " + AdapterHint(problem));
            }
            else if (AdapterProblem is not null)
            {
                Log.Info("Bluetooth-Adapter bereit");
                Notify?.Invoke("Bluetooth ist bereit – Controller können verbunden werden.");
            }
        }
        AdapterProblem = problem;
        Bluetooth = state;
        Changed?.Invoke();
        if (AdapterProblem is not null)
        {
            _restartTimer.Change(5000, Timeout.Infinite);
            return;
        }
        try
        {
            if (_watcher.Status != BluetoothLEAdvertisementWatcherStatus.Started)
            {
                _watcher.Start();
                Log.Info("Suche nach Switch-2-Controllern gestartet");
            }
        }
        catch (Exception e)
        {
            Log.Error("Bluetooth-Suche konnte nicht starten", e);
            AdapterProblem = "Bluetooth-Suche konnte nicht starten.";
            Bluetooth = BluetoothAdapterState.Off;
            Changed?.Invoke();
            _restartTimer.Change(5000, Timeout.Infinite);
        }
    }

    /// <summary>Was der Benutzer bei einem Bluetooth-Problem tun kann (für Einblendung und Hinweisleiste).</summary>
    public static string AdapterHint(string problem) => problem switch
    {
        "Bluetooth ist ausgeschaltet." => "Bluetooth in den Windows-Einstellungen einschalten. Controller per USB funktionieren weiterhin.",
        "Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE." =>
            "Für Switch-2-Controller wird ein Adapter mit Bluetooth 4.0 oder neuer gebraucht. Andere Controller und USB funktionieren weiterhin.",
        _ => "Bluetooth-Adapter (z. B. USB-Stick) einstecken bzw. Bluetooth in Windows aktivieren. Controller per USB funktionieren weiterhin.",
    };

    private async Task<(BluetoothAdapterState State, string? Problem)> CheckAdapterAsync()
    {
        try
        {
            var adapter = await BluetoothAdapter.GetDefaultAsync();
            if (adapter is null)
                return (BluetoothAdapterState.Missing, "Kein Bluetooth-Adapter gefunden.");
            _hostAddress = adapter.BluetoothAddress;
            if (!adapter.IsLowEnergySupported || !adapter.IsCentralRoleSupported)
                return (BluetoothAdapterState.NoLe, "Dieser Bluetooth-Adapter unterstützt kein Bluetooth LE.");
            var radio = await adapter.GetRadioAsync();
            if (radio is not null && radio.State != RadioState.On)
                return (BluetoothAdapterState.Off, "Bluetooth ist ausgeschaltet.");
            return (BluetoothAdapterState.On, null);
        }
        catch (Exception e)
        {
            // Bluetooth-Dienst bzw. Treiber nicht erreichbar – für Kodi wie „kein Adapter“.
            return (BluetoothAdapterState.Missing, $"Bluetooth nicht verfügbar: {e.Message}");
        }
    }

    private void OnWatcherStopped(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementWatcherStoppedEventArgs args)
    {
        if (_disposed)
            return;
        Log.Warn($"Bluetooth-Suche beendet ({args.Error}) – neuer Versuch in 5 s");
        _restartTimer.Change(5000, Timeout.Infinite);
    }

    private void OnAdvertisement(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
    {
        if (_disposed)
            return;
        string id = Switch2BleLink.FormatAddress(args.BluetoothAddress);
        if (_links.ContainsKey(id) || _connecting.ContainsKey(id) || IsOnCable(id))
            return;
        if (_retryAfter.TryGetValue(id, out long until) && Environment.TickCount64 < until)
            return;

        foreach (var md in args.Advertisement.ManufacturerData)
        {
            if (md.CompanyId != Gatt.NintendoCompanyId)
                continue;
            CryptographicBuffer.CopyToByteArray(md.Data, out byte[] data);
            if (data is null)
                continue;
            var kind = Advertisement.Kind(md.CompanyId, data);
            if (kind == ControllerKind.Unknown)
                continue;

            var settings = _settings();
            if (!settings.IsAllowed(id))
                return;
            // SYNC (Host-Adresse leer) → immer verbinden und mit dem PC koppeln.
            // Tastendruck → der Controller wirbt nur für den Host, mit dem er gekoppelt ist. Ist das dieser PC,
            // verbinden; ist es eine Konsole, ignorieren – er würde die Verbindung ohnehin ablehnen (gemessen).
            ulong host = Advertisement.HostAddress(data);
            bool sync = host == 0;
            if (!sync && (host != _hostAddress || !IsConnectRequested(id) && !(settings.AutoReconnect && settings.ConnectsAutomatically(id))))
                return;
            // Eben getrennt: weiter werbende Controller nicht gleich wieder verbinden – erst nach einer Pause
            // (Controller schläft) und neuem Tastendruck. SYNC verbindet immer.
            if (!sync && _suppressed.TryGetValue(id, out long lastSeen))
            {
                long now = Environment.TickCount64;
                if (now - lastSeen < 3000)
                {
                    _suppressed[id] = now;
                    return;
                }
                _suppressed.TryRemove(id, out _);
            }
            else if (sync)
            {
                RequestConnect(id); // SYNC ist ein ausdrücklicher Wunsch, auch bei „nur auf Wunsch verbinden“
            }
            if (!_connecting.TryAdd(id, 0))
                return;
            Track(ConnectBleAsync(args.BluetoothAddress, args.BluetoothAddressType, kind, id, sync));
            return;
        }
    }

    private async Task ConnectBleAsync(ulong address, BluetoothAddressType type, ControllerKind kind, string id, bool sync)
    {
        Changed?.Invoke();
        Log.Info($"{id}: {kind.DisplayName()} gefunden, verbinde …");
        try
        {
            await RemoveStaleWindowsPairingAsync(address, type, id);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(30));
            var link = await Switch2BleLink.ConnectAsync(address, type, kind, timeout.Token);
            if (!Attach(link))
            {
                _retryAfter[id] = Environment.TickCount64 + 10000; // z. B. alle Spielerplätze belegt
                return;
            }
            ControllerConnected?.Invoke(id, kind);
            if (_settings().ConnectFeedback)
                link.PlayConnectFeedbackAsync().Forget($"{id}: Verbindungs-Vibration");
            // Nach SYNC mit diesem PC koppeln, damit später ein Tastendruck zum Verbinden reicht.
            if (sync && _hostAddress != 0 && _settings().AutoReconnect)
            {
                try
                {
                    bool paired = await link.PairWithHostAsync(_hostAddress);
                    // Einmalig erklären: Der Controller merkt sich nur einen Host – an der Switch 2 danach einmal neu koppeln.
                    var settings = _settings();
                    if (paired && !settings.ConsoleHintShown)
                    {
                        settings.ConsoleHintShown = true;
                        RequestSave();
                        Notify?.Invoke("Controller mit dem PC gekoppelt – ab jetzt reicht ein Tastendruck. Hinweis: Um ihn wieder " +
                                       "an der Switch 2 zu nutzen, dort einmal kurz SYNC drücken.");
                    }
                }
                catch (Exception e) when (e is OperationCanceledException or ObjectDisposedException)
                {
                    Log.Info($"{id}: Kopplung abgebrochen (Verbindung beendet)");
                }
            }
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (Exception e)
        {
            Log.Error($"{id}: Verbindung fehlgeschlagen", e);
            _retryAfter[id] = Environment.TickCount64 + 3000;
        }
        finally
        {
            _connecting.TryRemove(id, out _);
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// Switch-2-Controller brauchen keine Windows-Kopplung. Ein Eintrag aus „Gerät hinzufügen“ schadet
    /// sogar: Windows verschlüsselt dann mit einem Schlüssel, den der Controller nach jedem SYNC mit
    /// der Konsole nicht mehr kennt, und die Verbindung bricht sofort wieder ab (gemessen). Daher
    /// wird so ein Eintrag automatisch entfernt.
    /// </summary>
    private static async Task RemoveStaleWindowsPairingAsync(ulong address, BluetoothAddressType type, string id)
    {
        try
        {
            using var device = await BluetoothLEDevice.FromBluetoothAddressAsync(address, type);
            if (device?.DeviceInformation.Pairing.IsPaired != true)
                return;
            var result = await device.DeviceInformation.Pairing.UnpairAsync();
            Log.Info($"{id}: alte Windows-Kopplung entfernt ({result.Status})");
            await Task.Delay(500);
        }
        catch (Exception e)
        {
            Log.Warn($"{id}: Windows-Kopplung nicht prüfbar: {Log.Reason(e)}");
        }
    }

    // ---------- HID (Switch 1 per Bluetooth/USB, Switch 2 per USB) ----------

    private async Task HidScanLoopAsync(CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                try
                {
                    ScanHid();
                }
                catch (Exception e)
                {
                    Log.Warn($"HID-Suche: {Log.Reason(e)}");
                }
                try
                {
                    ScanUsb();
                }
                catch (Exception e)
                {
                    Log.Warn($"USB-Suche: {Log.Reason(e)}");
                }
                try
                {
                    ScanXInput();
                }
                catch (Exception e)
                {
                    Log.Warn($"XInput-Suche: {Log.Reason(e)}");
                }
                await Task.Delay(2000, ct);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void ScanHid()
    {
        var paths = UsbNative.GetInterfacePaths(UsbNative.HidInterface);
        _locks.ReleaseHid(paths, BluetoothConnection.IsConnected);
        foreach (var path in paths)
        {
            var kind = Switch1Devices.KindFromHidPath(path);
            // Lizenzierte Bluetooth-Controller (PowerA „Enhanced Wireless“ u. a.) melden VID/PID 0000:0000
            // und sind nur an ihrer Produktzeichenkette zu erkennen (z. B. „Lic Pro Controller“).
            string? licensedName = null;
            if (kind == ControllerKind.Unknown && Switch1Devices.HasZeroBluetoothVendorId(path))
            {
                licensedName = LicensedProductName(path);
                if (licensedName is not null)
                    kind = ControllerKind.Pro1;
            }
            // Lizenzierte Kabel-Gamepads (HORI, PowerA, PDP): eigenes, einfaches Format.
            string? wiredPad = kind == ControllerKind.Unknown ? WiredSwitchPad.NameFromHidPath(path) : null;
            // Sony DualShock 4 / DualSense (USB und Bluetooth-Classic-HID). Unser eigener virtueller
            // DualShock 4 (ViGEm) sieht genauso aus – an der Gerätehierarchie erkennbar (ViGEmBus statt USB-Host/Bluetooth).
            // Dazu PlayStation-Controller anderer Hersteller (HORI, Razer, Nacon …).
            PlayStationModel? sony = kind == ControllerKind.Unknown && wiredPad is null && !_notGamepads.ContainsKey(path)
                && PlayStationDevices.FromHidPath(path) is { } ps && DeviceTree.IsPhysical(path) ? ps : null;
            // Alles Übrige, was die Gamepad-Datenbank kennt (8BitDo, Stadia, Logitech …).
            HidPath? other = kind == ControllerKind.Unknown && wiredPad is null && sony is null && _settings().OtherGamepads
                && !_notGamepads.ContainsKey(path) && GamepadHidLink.IsCandidate(path, out var model) && DeviceTree.IsPhysical(path) ? model : null;
            if (kind == ControllerKind.Unknown && wiredPad is null && sony is null && other is null || _links.ContainsKey(path) || _connecting.ContainsKey(path)
                || _locks.Contains(path) || IsOnCable(path))
                continue;
            if (_retryAfter.TryGetValue(path, out long until) && Environment.TickCount64 < until)
                continue;
            // Von Hand getrennt: Windows meldet das HID-Gerät noch kurz weiter, bis der Controller schläft.
            if (_suppressed.TryGetValue(path, out long since) && Environment.TickCount64 - since < 10_000)
                continue;
            if (WaitsForUser(path))
                continue;
            if (!_connecting.TryAdd(path, 0))
                continue;
            Track(wiredPad is not null ? ConnectWiredPadAsync(path, wiredPad)
                : sony is not null ? ConnectPlayStationAsync(path, sony)
                : other is { } gamepad ? ConnectGamepadAsync(path, gamepad)
                : ConnectHidAsync(path, kind, licensedName ?? Switch1Devices.WirelessPadName(path)));
        }
    }

    /// <summary>
    /// Produktzeichenkette eines Bluetooth-HID-Geräts mit VID 0000 lesen. Liefert den Namen, wenn er einen
    /// bekannten Lizenz-Controller bezeichnet (Switch-1-Protokoll), sonst null. Das Gerät bleibt danach
    /// geschlossen; die Verbindung öffnet es erneut.
    /// </summary>
    private static string? LicensedProductName(string path)
    {
        try
        {
            using var device = UsbNative.Open(path, 0);
            var name = UsbNative.GetHidString(device, serial: false);
            return Switch1Devices.LicensedKind(name) == ControllerKind.Unknown ? null : name;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return null; // nicht lesbar (gerade getrennt, belegt) – nächster Suchlauf versucht es erneut
        }
    }

    private async Task ConnectWiredPadAsync(string path, string name)
    {
        Changed?.Invoke();
        try
        {
            await PrepareAsync(path, ControllerKind.Gamepad, path);
            var link = await WiredPadLink.OpenAsync(path, name);
            _unreachable.TryRemove(path, out _);
            if (!Attach(link))
                _retryAfter[path] = Environment.TickCount64 + 10000; // z. B. alle Spielerplätze belegt
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            // Z. B. von einem anderen Programm exklusiv geöffnet (Steam): nur einmal melden, still weiter versuchen.
            if (_unreachable.TryAdd(path, 0))
                Log.Warn($"{name}: nicht verwendbar ({Log.Reason(e)}) – wird still weiter versucht");
            _retryAfter[path] = Environment.TickCount64 + 5000;
        }
        finally
        {
            _connecting.TryRemove(path, out _);
            Changed?.Invoke();
        }
    }

    private async Task ConnectHidAsync(string path, ControllerKind kind, string? productName = null)
    {
        Changed?.Invoke();
        Log.Info($"{productName ?? kind.DisplayName()} gefunden ({path})");
        try
        {
            await PrepareAsync(path, kind, path);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(15));
            IControllerLink link = kind == ControllerKind.WiiRemote
                ? await WiimoteHidLink.ConnectAsync(path, _settings, timeout.Token)
                : await Switch1HidLink.ConnectAsync(path, kind, timeout.Token, productName);
            _unreachable.TryRemove(path, out _);
            // Abgelehnt (alle Plätze belegt, ViGEm-Fehler): nicht alle 2 s neu öffnen und komplett initialisieren.
            if (!Attach(link))
                _retryAfter[path] = Environment.TickCount64 + 10000;
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (Exception e)
        {
            // Z. B. gekoppelt, aber ausgeschaltet: Windows zeigt das HID-Gerät trotzdem an. Nur einmal protokollieren,
            // sonst entstünde alle 5 s ein Eintrag, solange der Controller aus ist.
            if (_unreachable.TryAdd(path, 0))
                Log.Warn($"{kind.DisplayName()}: nicht erreichbar ({Log.Reason(e)}) – wird still weiter versucht");
            _retryAfter[path] = Environment.TickCount64 + 5000;
        }
        finally
        {
            _connecting.TryRemove(path, out _);
            Changed?.Invoke();
        }
    }

    /// <summary>HID-Schnittstellen bekannter PlayStation-Controller, die kein Gamepad sind (z. B. Tastatur): nicht erneut öffnen.</summary>
    private readonly ConcurrentDictionary<string, byte> _notGamepads = new(StringComparer.OrdinalIgnoreCase);

    private async Task ConnectPlayStationAsync(string path, PlayStationModel model)
    {
        string name = model.Name ?? model.Kind.DisplayName();
        Changed?.Invoke();
        if (!_unreachable.ContainsKey(path)) // sonst alle 5 s ein Eintrag, z. B. beim USB-Adapter ohne Controller
            Log.Info($"{name} gefunden ({path})");
        try
        {
            if (IsGamepadInterface(path))
                await PrepareAsync(path, model.Kind, path);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var link = await PlayStationHidLink.ConnectAsync(path, model, timeout.Token);
            _unreachable.TryRemove(path, out _);
            if (link is null)
            {
                _notGamepads.TryAdd(path, 0);
                return;
            }
            if (!Attach(link))
                _retryAfter[path] = Environment.TickCount64 + 10000;
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (Exception e)
        {
            // Z. B. gekoppelt, aber ausgeschaltet oder von einem anderen Programm (Steam/DS4Windows) belegt:
            // Windows zeigt das HID-Gerät trotzdem. Nur einmal melden, dann still weiter versuchen.
            if (_unreachable.TryAdd(path, 0))
                Log.Warn($"{name}: nicht erreichbar ({Log.Reason(e)}) – wird still weiter versucht");
            _retryAfter[path] = Environment.TickCount64 + 5000;
        }
        finally
        {
            _connecting.TryRemove(path, out _);
            Changed?.Invoke();
        }
    }

    private async Task ConnectGamepadAsync(string path, HidPath model)
    {
        Changed?.Invoke();
        try
        {
            if (IsGamepadInterface(path))
                await PrepareAsync(path, ControllerKind.Gamepad, path, "HID:");
            var link = await Task.Run(() => GamepadHidLink.Open(path, model));
            _unreachable.TryRemove(path, out _);
            if (link is null)
            {
                _notGamepads.TryAdd(path, 0);
                ReleaseUnused(path); // SKZ Connect kann es nicht lesen – dann soll es wenigstens Spielen bleiben
                return;
            }
            if (!Attach(link))
                _retryAfter[path] = Environment.TickCount64 + 10000;
        }
        catch (Exception e)
        {
            // Z. B. gekoppelt, aber ausgeschaltet, oder von einem anderen Programm belegt – einmal melden, still weiter versuchen.
            if (_unreachable.TryAdd(path, 0))
                Log.Warn($"Gamepad {model.Vendor:X4}:{model.Product:X4}: nicht erreichbar ({Log.Reason(e)}) – wird still weiter versucht");
            _retryAfter[path] = Environment.TickCount64 + 5000;
        }
        finally
        {
            _connecting.TryRemove(path, out _);
            Changed?.Invoke();
        }
    }

    /// <summary>Einstellung „Weitere Gamepads“ ausgeschaltet: verbundene loslassen (und wieder für Spiele freigeben).</summary>
    public void ApplyOtherGamepads()
    {
        if (_settings().OtherGamepads || _disposed)
            return;
        Track(Task.Run(async () =>
        {
            var links = _links.Values.OfType<GamepadHidLink>().ToList();
            foreach (var link in links)
                await RemoveLinkAsync(link);
            await ReleaseOwnAsync(HidHide.IsOtherGamepad);
        }));
    }

    // ---------- Xbox (XInput: USB, Bluetooth, Xbox-Wireless-Adapter) ----------

    private void ScanXInput()
    {
        // Von Hand getrennte Xbox-Controller erst wieder aufnehmen, wenn der Platz frei wurde (ausgeschaltet/abgezogen).
        _locks.Release(ReconnectLocks.Source.XInput, id => int.TryParse(id.AsSpan(7), out int slot) && XInputLink.IsConnected(slot));
        for (int i = 0; i < XInput.MaxControllers; i++)
        {
            string id = $"XINPUT:{i}";
            if (_links.ContainsKey(id) || _connecting.ContainsKey(id) || _locks.Contains(id))
                continue;
            if (_retryAfter.TryGetValue(id, out long until) && Environment.TickCount64 < until)
                continue;
            if (!XInputLink.IsConnected(i) || !_connecting.TryAdd(id, 0))
                continue;
            Track(ConnectXInputAsync(i, id));
        }
    }

    private async Task ConnectXInputAsync(int slot, string id)
    {
        Changed?.Invoke();
        Log.Info($"Xbox-Controller gefunden (XInput-Platz {slot + 1})");
        try
        {
            // Nacheinander: Welches Gerät hinter welchem Platz steckt, ist nur eindeutig, wenn der vorige Controller schon
            // zugeordnet ist und sein virtuelles Pad seinen Platz hat.
            await _xboxGate.WaitAsync(_cts.Token);
            try
            {
                var device = await TakeOverXboxAsync(slot);
                if (!await Task.Run(() => XInputLink.IsConnected(slot)))
                {
                    // Eigenes virtuelles Pad (inzwischen erkannt) oder wieder weg.
                    _retryAfter[id] = Environment.TickCount64 + 1000;
                    return;
                }
                var link = await Task.Run(() => XInputLink.Open(slot, device));
                _unreachable.TryRemove(id, out _);
                if (!Attach(link))
                    _retryAfter[id] = Environment.TickCount64 + 10000;
            }
            finally
            {
                _xboxGate.Release();
            }
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (Exception e)
        {
            if (_unreachable.TryAdd(id, 0))
                Log.Warn($"Xbox-Controller (Platz {slot + 1}): nicht nutzbar ({Log.Reason(e)})");
            _retryAfter[id] = Environment.TickCount64 + 5000;
        }
        finally
        {
            _connecting.TryRemove(id, out _);
            Changed?.Invoke();
        }
    }

    private readonly SemaphoreSlim _xboxGate = new(1, 1);
    private bool _xboxAmbiguousNoted;

    /// <summary>Soll die Belegung bei Xbox-Controllern im Spiel wirken (und lässt sich das Original dafür verstecken)?</summary>
    private bool WantsXboxRemap => _settings() is { XboxRemap: true, HideFromGames: true } && HidHide.IsInstalled;

    /// <summary>
    /// „Belegung im Spiel“ für den Xbox-Controller an diesem Platz: das Original vor Spielen verstecken. Erst danach entsteht
    /// der virtuelle Controller – sonst käme jede Eingabe doppelt an. null = Controller bleibt für Spiele, wie er ist
    /// (nicht gewünscht, nicht eindeutig zuzuordnen, abgelehnt). Aufruf unter <see cref="_xboxGate"/>.
    /// </summary>
    private async Task<XboxDevice?> TakeOverXboxAsync(int slot)
    {
        if (!WantsXboxRemap)
        {
            // Rest von früher (Freigeben war gescheitert): Ohne virtuellen Controller sähen Spiele gar nichts.
            await ReleaseOwnAsync(XboxDevice.IsXboxInstance);
            return null;
        }
        for (int i = 0; i < 25 && XInput.UnassignedPads > 0; i++)
            await Task.Delay(200, _cts.Token);
        if (XInput.UnassignedPads > 0)
            return null;
        var device = await Task.Run(() =>
        {
            var links = _links.Values.OfType<XInputLink>().Where(l => l.Device is not null).ToList();
            var taken = links.Select(l => l.Device!.InstanceId).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var takenSlots = links.Select(l => l.Slot).ToHashSet();
            var used = Enumerable.Range(0, XInput.MaxControllers).Where(i => XInput.GetState(i, out _) == XInput.ErrorSuccess).ToList();
            return XboxDevice.Pick([.. XboxDevice.Find().Where(d => !taken.Contains(d.InstanceId))],
                used.Count(i => !takenSlots.Contains(i) && !XInput.IsVirtual(i)), XInput.MaxControllers - used.Count, XInput.GetModel(slot));
        });
        if (device is null)
        {
            Log.Info($"Xbox-Controller (Platz {slot + 1}): nicht eindeutig zuzuordnen oder zu wenig XInput-Plätze – bleibt direkt im Spiel");
            if (!_xboxAmbiguousNoted)
            {
                _xboxAmbiguousNoted = true;
                Notify?.Invoke("Die Belegung wirkt bei diesem Xbox-Controller nicht im Spiel: Windows hat nur vier Xbox-Plätze, oder der " +
                               "Controller lässt sich nicht eindeutig zuordnen.");
            }
            return null;
        }
        if (device.HideIds.Any(_settings().IsKeptVisible))
            return null;
        lock (_hidePending)
            if (device.HideIds.Any(_hideDeclined.Contains))
                return null;
        var result = await HideNowAsync(device.HideIds);
        if (result == HidHide.Outcome.Done)
            return device;
        lock (_hidePending)
            _hideDeclined.UnionWith(device.HideIds);
        Notify?.Invoke(result == HidHide.Outcome.Declined
            ? "Xbox-Controller nicht versteckt (Abfrage abgebrochen) – die Belegung wirkt nicht im Spiel."
            : "Xbox-Controller nicht versteckt (Fehler, Details im Protokoll) – die Belegung wirkt nicht im Spiel.");
        return null;
    }

    /// <summary>
    /// „Belegung im Spiel“ oder „Original-Controller verstecken“ umgeschaltet: verbundene Xbox-Controller neu aufnehmen
    /// (die Suche findet sie nach etwa zwei Sekunden wieder, jetzt mit bzw. ohne virtuellen Controller).
    /// </summary>
    public void ApplyXboxMode()
    {
        lock (_hidePending)
            _hideDeclined.RemoveWhere(XboxDevice.IsXboxInstance);
        _xboxAmbiguousNoted = false;
        Track(Task.Run(async () =>
        {
            bool wanted = WantsXboxRemap;
            foreach (var link in _links.Values.OfType<XInputLink>().Where(l => l.Native == wanted).ToList())
                await RemoveLinkAsync(link);
            if (!wanted)
                await ReleaseOwnAsync(XboxDevice.IsXboxInstance);
        }));
    }

    /// <summary>Einstellungen, die bestimmen, welche Controller SKZ Connect übernimmt und vor Spielen versteckt.</summary>
    internal readonly record struct AccessOptions(bool Hide, bool XboxRemap, bool OtherGamepads)
    {
        public static AccessOptions Of(Settings s) => new(s.HideFromGames, s.XboxRemap, s.OtherGamepads);
    }

    /// <summary>Einstellungen im Ganzen ersetzt (zurückgesetzt, neu geladen): Änderungen an verbundenen Controllern nachziehen.</summary>
    internal void ApplyAccessOptions(AccessOptions before)
    {
        var now = AccessOptions.Of(_settings());
        if (now.Hide != before.Hide)
        {
            if (now.Hide)
                HideConnected();
            else
                ReleaseHidden();
        }
        if ((now.Hide && now.XboxRemap) != (before.Hide && before.XboxRemap))
            ApplyXboxMode();
        if (now.OtherGamepads != before.OtherGamepads)
            ApplyOtherGamepads();
    }

    // ---------- USB (Pro Controller 2, GameCube) ----------

    private void ScanUsb()
    {
        var devices = UsbEnumerator.Find();
        // Von Hand getrennte USB-Controller erst wieder verwenden, nachdem das Kabel einmal abgezogen war.
        _locks.Release(ReconnectLocks.Source.Usb, id => devices.Any(d => string.Equals(d.DeviceId, id, StringComparison.OrdinalIgnoreCase)));
        foreach (var device in devices)
        {
            string id = device.DeviceId;
            if (_links.ContainsKey(id) || _connecting.ContainsKey(id) || _locks.Contains(id))
                continue;
            if (_retryAfter.TryGetValue(id, out long until) && Environment.TickCount64 < until)
                continue;
            if (_manualDevices.TryGetValue(id, out var address) && !MayConnect(address))
                continue;
            if (!_connecting.TryAdd(id, 0))
                continue;
            Track(ConnectUsbAsync(device));
        }
    }

    private async Task ConnectUsbAsync(UsbControllerInfo device)
    {
        Changed?.Invoke();
        Log.Info($"{device.Kind.DisplayName()} per USB gefunden ({device.DeviceId})");
        try
        {
            await PrepareAsync(device.DeviceId, device.Kind, device.HidPath);
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_cts.Token);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var link = await Switch2UsbLink.OpenAsync(device, timeout.Token);
            _unreachable.TryRemove(device.DeviceId, out _);
            if (Attach(link))
            {
                link.PlayConnectFeedbackAsync().Forget($"{device.DeviceId}: Verbindungs-Vibration");
            }
            else
            {
                _retryAfter[device.DeviceId] = Environment.TickCount64 + 10000;
            }
        }
        catch (OperationCanceledException) when (_disposed)
        {
        }
        catch (Exception e)
        {
            // Z. B. von einem anderen Programm (Steam) belegt – einmal melden, dann still weiter versuchen.
            if (_unreachable.TryAdd(device.DeviceId, 0))
            {
                Log.Warn($"{device.Kind.DisplayName()} per USB: nicht nutzbar ({Log.Reason(e)})");
                Notify?.Invoke($"{device.Kind.DisplayName()} per USB ist von einem anderen Programm belegt (z. B. Steam). " +
                               "Das Programm schließen oder in Steam die Nintendo-Unterstützung abschalten.");
            }
            _retryAfter[device.DeviceId] = Environment.TickCount64 + 10000;
        }
        finally
        {
            _connecting.TryRemove(device.DeviceId, out _);
            Changed?.Invoke();
        }
    }

    // ---------- Spieler ----------

    /// <summary>
    /// Steckt dieser Bluetooth-Controller noch am USB-Kabel? Dann gar nicht erst verbinden: Windows meldet ihn weiter, und
    /// sonst würde er alle ~10 s geöffnet und in <see cref="Attach"/> wieder abgelehnt.
    /// </summary>
    private bool IsOnCable(string id)
    {
        if (!_onCable.TryGetValue(id, out var serial))
            return false;
        if (_links.Values.Any(l => l.Transport == Transport.Usb && l.Info.SerialNumber == serial))
            return true;
        _onCable.TryRemove(id, out _); // Kabel abgezogen
        return false;
    }

    /// <summary>
    /// Derselbe Controller noch per Bluetooth verbunden? Dann übernimmt das Kabel (schneller, lädt): Der Spieler behält
    /// Platz und virtuellen Controller und bekommt nur die neue Verbindung. null = war nicht verbunden. Aufruf unter
    /// <see cref="_playerGate"/>.
    /// </summary>
    private Player? TakeOverFromBluetooth(IControllerLink link)
    {
        if (link.Transport != Transport.Usb || link.Info.SerialNumber is not { } serial)
            return null;
        Player? taken = null;
        foreach (var old in _links.Values.Where(l => l.Transport is Transport.BluetoothLE or Transport.Bluetooth
                                                     && l.Info.SerialNumber == serial).ToList())
        {
            _suppressed[old.Id] = Environment.TickCount64;
            _onCable[old.Id] = serial;
            if (taken is not null)
            {
                OnLinkLost(old); // schon übernommen
                continue;
            }
            // Wer den Eintrag entfernt, räumt auf: Meldet sich die Bluetooth-Verbindung gleichzeitig ab, macht das RemoveLinkAsync.
            if (!_links.TryRemove(new KeyValuePair<string, IControllerLink>(old.Id, old)))
                continue;
            Log.Info($"{old.Id}: per USB angeschlossen – Bluetooth-Verbindung wird beendet");
            old.Lost -= OnLinkLost;
            if (_players.FirstOrDefault(p => p.Links.Contains(old)) is { } player && player.Replace(old, link))
                taken = player;
            Track(Task.Run(async () =>
            {
                await old.DisposeAsync();
                _retryAfter[old.Id] = Environment.TickCount64 + 1500;
                ControllerPairing.NoteDisconnected(old.Address); // eben getrennt ≠ Kopplungsmodus
            }));
        }
        return taken;
    }

    /// <summary>Verbindung einem Spieler zuordnen. false, wenn die App gerade beendet wird.</summary>
    internal bool Attach(IControllerLink link)
    {
        if (link.Address is { } known)
            _addressOf[link.Id] = known;
        if (RejectManual(link))
        {
            link.DisposeAsync().AsTask().Forget($"{link.Id}: Trennen");
            return false;
        }
        bool reopened = _reserved.ContainsKey(link.Id);
        if (StaysOriginal(link))
            link.StayPassive();
        // Steckt derselbe Controller schon am USB-Kabel, nicht zusätzlich per Bluetooth verwenden
        // (Switch 2 meldet die Seriennummer in beiden Wegen, Sony-Controller die Bluetooth-Adresse).
        if (link.Transport is Transport.BluetoothLE or Transport.Bluetooth && link.Info.SerialNumber is { } serial
            && _links.Values.Any(l => l.Transport == Transport.Usb && l.Info.SerialNumber == serial))
        {
            Log.Info($"{link.Id}: steckt am USB-Kabel – Bluetooth-Verbindung nicht verwendet");
            _suppressed[link.Id] = Environment.TickCount64;
            _onCable[link.Id] = serial;
            link.DisposeAsync().AsTask().Forget($"{link.Id}: Trennen");
            return false;
        }
        if (_disposed || !_links.TryAdd(link.Id, link))
        {
            link.DisposeAsync().AsTask().Forget($"{link.Id}: Trennen");
            return false;
        }
        _releasedUnused.TryRemove(link.HidInstanceId ?? "", out _);
        link.Lost += OnLinkLost;

        string message;
        lock (_playerGate)
        {
            // Grundsätzlich als Paar – außer der Joy-Con (oder sein Partner) wurde zuletzt einzeln verwendet.
            var settings = _settings();
            var partner = settings.CombineJoyCons && !settings.IsSingleJoyCon(link.Address)
                ? _players.FirstOrDefault(p => p.CanPairWith(link) && !settings.IsSingleJoyCon(p.Links.FirstOrDefault()?.Address))
                : null;
            if (TakeOverFromBluetooth(link) is { } same)
            {
                message = $"{link.Kind.DisplayName()} verbunden (Spieler {same.Index + 1})";
            }
            else if (partner is not null)
            {
                partner.Add(link);
                message = $"Joy-Con zusammengefasst (Spieler {partner.Index + 1})";
            }
            else
            {
                int index = FreeIndex(link.Address, link.Id);
                if (index < 0)
                {
                    // Je Versuch nur einmal melden – die Wiederholungen nach der Wartezeit bleiben still, ein neuer
                    // Versuch (Gerät war zwischendurch aus bzw. abgezogen) meldet wieder.
                    if (_refusedFull.ShouldNotify(link.Id, Environment.TickCount64))
                    {
                        Log.Warn($"{link.Id}: schon {MaxPlayers} Spieler – Controller wird nicht verwendet");
                        ConnectionNotify?.Invoke($"Schon {MaxPlayers} Controller verbunden – {link.Kind.DisplayName()} wird nicht verwendet. Erst einen anderen trennen.");
                    }
                    _links.TryRemove(link.Id, out _);
                    link.DisposeAsync().AsTask().Forget($"{link.Id}: Trennen");
                    return false;
                }
                _refusedFull.Forget(link.Id);
                try
                {
                    _players.Add(NewPlayer(index, link));
                }
                catch (Exception e)
                {
                    // Virtueller Controller nicht anlegbar (ViGEm): Verbindung nicht verwaist zurücklassen.
                    Log.Error($"{link.Id}: virtueller Controller nicht anlegbar", e);
                    link.Lost -= OnLinkLost;
                    _links.TryRemove(link.Id, out _);
                    link.DisposeAsync().AsTask().Forget($"{link.Id}: Trennen");
                    return false;
                }
                message = $"{link.Kind.DisplayName()} verbunden (Spieler {index + 1})";
            }
        }
        if (link.IsLost)
            OnLinkLost(link);
        _reserved.TryRemove(link.Id, out _);
        Log.Info(message);
        if (!reopened)
            NotifyConnected(link, message);
        SyncPads(); // Paar aus Original und virtuell, vom Kabel übernommener Controller
        ApplyOutputMode(); // Paar mit eigener Ausgabeart des neuen Joy-Con
        QueueHide(link);
        ApplyGameView(); // die Adresse am Kabel ist erst jetzt bekannt
        Changed?.Invoke();
        return true;
    }

    /// <summary>
    /// „Verbunden“-Meldung. Unsere virtuellen ViGEm-Pads erscheinen zuerst als belegter XInput-Platz und
    /// werden erst danach als „eigen“ markiert – bei XInput deshalb kurz warten: Hält der Platz noch,
    /// ist es ein echter Xbox-Controller; ist er inzwischen virtuell (oder schon weg), schweigen wir.
    /// </summary>
    private void NotifyConnected(IControllerLink link, string message)
    {
        if (!link.Id.StartsWith("XINPUT:", StringComparison.Ordinal))
        {
            ConnectionNotify?.Invoke(message);
            LinkConnected?.Invoke(link);
            return;
        }
        NotifyXInputAsync(link, message).Forget("Verbindungsmeldung");
    }

    private async Task NotifyXInputAsync(IControllerLink link, string message)
    {
        await Task.Delay(1500);
        if (_disposed || link.IsLost || !_links.ContainsKey(link.Id))
            return;
        if (int.TryParse(link.Id.AsSpan(7), out int slot) && XInput.IsVirtual(slot))
            return; // Geist: eigener virtueller Controller
        ConnectionNotify?.Invoke(message);
        LinkConnected?.Invoke(link);
    }

    // ---------- Originale vor Spielen und Steam verstecken (HidHide) ----------

    private readonly HashSet<string> _hidePending = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>In dieser Sitzung abgelehnt (UAC abgebrochen) oder fehlgeschlagen – nicht erneut fragen.</summary>
    private readonly HashSet<string> _hideDeclined = new(StringComparer.OrdinalIgnoreCase);
    private bool _hideRunning, _hidHideMissingNoted;
    /// <summary>Verstecken und Freigeben nacheinander (Option schnell aus- und wieder eingeschaltet).</summary>
    private readonly SemaphoreSlim _hideGate = new(1, 1);

    /// <summary>
    /// Steam und viele Spiele (SDL) unterstützen Switch-1-, NSO- und USB-Controller selbst und sähen sie doppelt
    /// (Original + virtueller Controller) – dann kommen Eingaben doppelt oder vermischt an. Deshalb jeden solchen
    /// Controller automatisch per HidHide verstecken (SKZ Connect bleibt freigegeben). Mehrere Controller (Joy-Con-Paar)
    /// werden gesammelt und mit einer einzigen Windows-Abfrage (Adminrechte) versteckt.
    /// </summary>
    private void QueueHide(IControllerLink link)
    {
        // Ob er schon versteckt ist, entscheidet HideSoonAsync an HidHides eigener Liste – die Einstellungen können
        // veraltet sein (HidHide neu installiert, Haken dort entfernt).
        // Übernommene Xbox-Controller sind schon versteckt (TakeOverXboxAsync).
        if (!_settings().HideFromGames || link is XInputLink || StaysOriginal(link) || link.HidInstanceId is not { } id || _disposed || _settings().IsKeptVisible(id))
            return;
        // Doppelter Schutz: ein virtuelles Pad (eigenes ViGEm-Pad o. Ä.) nie verstecken – sonst sähen Spiele
        // die eigene Ausgabe von SKZ Connect nicht mehr.
        if (!DeviceTree.IsPhysicalInstance(id))
        {
            Log.Warn($"{link.Id}: virtuelles Gerät – wird nicht versteckt");
            return;
        }
        if (!HidHide.IsInstalled)
        {
            if (!_hidHideMissingNoted)
            {
                _hidHideMissingNoted = true;
                Log.Warn("HidHide fehlt – Steam/Spiele können Switch-1-, NSO- und USB-Controller doppelt sehen");
                Notify?.Invoke("Steam und manche Spiele sehen diesen Controller sonst doppelt. Abhilfe: HidHide installieren " +
                               "(Seite „Allgemein“ → „Original-Controller verstecken“).");
            }
            return;
        }
        lock (_hidePending)
        {
            if (_hideDeclined.Contains(id) || !_hidePending.Add(id) || _hideRunning)
                return;
            _hideRunning = true;
        }
        Track(HideSoonAsync());
    }

    /// <summary>Alle verbundenen Controller verstecken (Einstellung eben eingeschaltet); abgelehnte erneut versuchen.</summary>
    public void HideConnected()
    {
        lock (_hidePending)
            _hideDeclined.Clear();
        _prepared.Clear();
        foreach (var link in _links.Values)
            QueueHide(link);
    }

    /// <summary>
    /// Einstellung ausgeschaltet: genau die Controller freigeben, die SKZ Connect selbst versteckt hat. Einträge anderer
    /// Programme und das Verstecken an sich bleiben unberührt.
    /// </summary>
    public void ReleaseHidden() => Track(Task.Run(ReleaseHiddenAsync));

    private async Task ReleaseHiddenAsync()
    {
        try
        {
            await _hideGate.WaitAsync(_cts.Token);
            try
            {
                if (_settings().HideFromGames || !HidHide.IsInstalled)
                    return; // inzwischen wieder eingeschaltet
                var ids = HidHide.StillHidden(_settings().HiddenDevices, await HidHide.ReadStateAsync());
                var release = ids.Where(HidHide.IsReleasable).ToList();
                var result = release.Count == 0 ? HidHide.Outcome.Done : await HidHide.ReleaseAsync(release);
                if (result == HidHide.Outcome.Done)
                {
                    _settings().HiddenDevices = ids.Except(release).ToList();
                    RequestSave();
                    Log.Info($"HidHide: {release.Count} Original-Controller wieder freigegeben");
                }
                else if (!_disposed)
                {
                    Notify?.Invoke("Original-Controller bleiben versteckt (abgebrochen oder Fehler, Details im Protokoll). Zum Freigeben " +
                                   "„Original-Controller verstecken“ ein- und wieder ausschalten.");
                }
            }
            finally
            {
                _hideGate.Release();
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            Log.Error("HidHide: Freigeben fehlgeschlagen", e);
        }
    }

    /// <summary>
    /// Einzelne Controller wieder sichtbar machen (Knopf auf der Karte) und das merken – sonst würden sie beim nächsten
    /// Verbinden gleich wieder versteckt. Freigegeben wird nur, was SKZ Connect selbst versteckt hat. false = nicht gelungen.
    /// </summary>
    public async Task<bool> MakeVisibleAsync(IReadOnlyList<string> ids)
    {
        try
        {
            await _hideGate.WaitAsync(_cts.Token);
            try
            {
                var own = HidHide.StillHidden(_settings().HiddenDevices, HidHide.IsInstalled ? await HidHide.ReadStateAsync() : null);
                var release = own.Where(id => ids.Contains(id, StringComparer.OrdinalIgnoreCase) && HidHide.IsReleasable(id)).ToList();
                if (release.Count > 0 && HidHide.IsInstalled && await HidHide.ReleaseAsync(release) != HidHide.Outcome.Done)
                    return false;
                var settings = _settings();
                settings.HiddenDevices = [.. own.Where(id => !ids.Contains(id, StringComparer.OrdinalIgnoreCase))];
                settings.SetKeptVisible(ids, visible: true);
                RequestSave();
                Log.Info($"HidHide: {string.Join(' ', ids)} wieder sichtbar");
                // Ein sichtbarer Xbox-Controller braucht keinen virtuellen mehr – ohne ihn neu aufnehmen.
                foreach (var link in _links.Values.OfType<XInputLink>()
                             .Where(l => l.Device is { } d && d.HideIds.Any(id => ids.Contains(id, StringComparer.OrdinalIgnoreCase))).ToList())
                    OnLinkLost(link);
                return true;
            }
            finally
            {
                _hideGate.Release();
            }
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            Log.Error("HidHide: Freigeben fehlgeschlagen", e);
            return false;
        }
    }

    /// <summary>Verstecken, was noch nicht versteckt ist, und es merken. Rückgabe auch: was neu versteckt werden musste. Aufruf unter <see cref="_hideGate"/>.</summary>
    private async Task<(HidHide.Outcome Result, List<string> Hidden)> HideCoreAsync(IReadOnlyList<string> ids, bool restart = false)
    {
        var before = await HidHide.ReadStateAsync();
        var own = HidHide.StillHidden(_settings().HiddenDevices, before);
        if (own.Count != _settings().HiddenDevices.Count)
        {
            _settings().HiddenDevices = own;
            RequestSave();
        }
        var missing = HidHide.NeedsHiding(ids, own, before);
        if (missing.Count == 0)
            return (HidHide.Outcome.Done, missing);
        var result = await HidHide.HideAsync(missing, restart);
        if (result is HidHide.Outcome.Done or HidHide.Outcome.NotRestarted)
        {
            _settings().HiddenDevices = HidHide.OwnAfterHiding(_settings().HiddenDevices, missing, before);
            RequestSave();
        }
        return (result, missing);
    }

    private async Task<HidHide.Outcome> HideNowAsync(IReadOnlyList<string> ids)
    {
        await _hideGate.WaitAsync(_cts.Token);
        try
        {
            return (await HideCoreAsync(ids)).Result;
        }
        catch (Exception e) when (e is not (OutOfMemoryException or OperationCanceledException))
        {
            Log.Error("HidHide: Verstecken fehlgeschlagen", e);
            return HidHide.Outcome.Failed;
        }
        finally
        {
            _hideGate.Release();
        }
    }

    /// <summary>Selbst versteckte Geräte einer Art wieder freigeben (ohne sie als „sichtbar lassen“ zu merken).</summary>
    private async Task ReleaseOwnAsync(Func<string, bool> which, bool restart = false)
    {
        if (!_settings().HiddenDevices.Any(which) || !HidHide.IsInstalled)
            return;
        await _hideGate.WaitAsync(_cts.Token);
        try
        {
            var own = HidHide.StillHidden(_settings().HiddenDevices, await HidHide.ReadStateAsync());
            var release = own.Where(id => which(id) && HidHide.IsReleasable(id)).ToList();
            if (release.Count > 0 && await HidHide.ReleaseAsync(release, restart) is not (HidHide.Outcome.Done or HidHide.Outcome.NotRestarted))
            {
                Notify?.Invoke("Original-Controller bleiben versteckt (abgebrochen oder Fehler, Details im Protokoll). Zum Freigeben " +
                               "„Original-Controller verstecken“ ein- und wieder ausschalten.");
                return;
            }
            _settings().HiddenDevices = own.Except(release).ToList();
            RequestSave();
            if (release.Count > 0)
                Log.Info($"HidHide: {string.Join(' ', release)} wieder freigegeben");
        }
        catch (Exception e) when (e is not (OutOfMemoryException or OperationCanceledException))
        {
            Log.Error("HidHide: Freigeben fehlgeschlagen", e);
        }
        finally
        {
            _hideGate.Release();
        }
    }

    private async Task HideSoonAsync()
    {
        List<string> ids = [];
        bool gate = false;
        try
        {
            await Task.Delay(3000, _cts.Token); // zweiten Joy-Con des Paars abwarten – eine Abfrage für beide
            lock (_hidePending)
            {
                ids = [.. _hidePending];
                _hidePending.Clear();
            }
            // Inzwischen wieder getrennt: nichts zu verstecken (sonst käme eine irreführende Fehlermeldung).
            ids.RemoveAll(id => !_links.Values.Any(l => string.Equals(l.HidInstanceId, id, StringComparison.OrdinalIgnoreCase)));
            if (ids.Count == 0)
                return;
            await _hideGate.WaitAsync(_cts.Token);
            gate = true;
            if (!_settings().HideFromGames)
                return; // inzwischen ausgeschaltet
            ids.RemoveAll(_settings().IsKeptVisible); // inzwischen einzeln sichtbar gemacht
            (var result, ids) = await HideCoreAsync(ids);
            if (ids.Count == 0)
                return; // schon versteckt
            if (result == HidHide.Outcome.Done)
            {
                bool steam = System.Diagnostics.Process.GetProcessesByName("steam").Length > 0;
                Notify?.Invoke(steam
                    ? "Original-Controller vor Spielen versteckt. Steam bitte einmal neu starten – danach sieht es nur noch den virtuellen Controller."
                    : "Original-Controller vor Spielen versteckt – Steam und Spiele sehen nur noch den virtuellen Controller.");
            }
            else
            {
                // Abgelehnt oder fehlgeschlagen: nicht bei jedem Controller erneut versuchen. „Abgebrochen“ nur, wenn der
                // Benutzer die UAC-Abfrage wirklich abgelehnt hat – sonst sucht er die Ursache an der falschen Stelle.
                lock (_hidePending)
                    _hideDeclined.UnionWith(ids);
                Notify?.Invoke(result == HidHide.Outcome.Declined
                    ? "Original-Controller nicht versteckt (Abfrage abgebrochen). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“."
                    : "Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“.");
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Unerwarteter Fehler (z. B. COM der Aufgabenplanung): nicht still im Hintergrund verschlucken und nicht
            // bei jedem Controller erneut versuchen – der Benutzer kann es von Hand nachholen.
            Log.Error("HidHide: Verstecken fehlgeschlagen", e);
            lock (_hidePending)
                _hideDeclined.UnionWith(ids);
            if (!_disposed)
                Notify?.Invoke("Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Controller → Einstellungen → Extras → „Doppelt angezeigt?“.");
        }
        finally
        {
            if (gate)
                _hideGate.Release();
            bool again;
            lock (_hidePending)
            {
                _hideRunning = false;
                again = _hidePending.Count > 0;
                if (again)
                    _hideRunning = true;
            }
            if (again && !_disposed)
                Track(HideSoonAsync());
        }
    }

    /// <summary>
    /// Versionen bis 1.0.21 konnten das eigene ViGEm-DualShock-4 per HidHide verstecken.
    /// Der Eintrag bleibt in HidHide auch nach dem Update stehen, und ViGEm vergibt dieselbe
    /// Instanz-ID wieder – Steam und Spiele sähen die DS4-Ausgabe von SKZ Connect nie. Deshalb beim Start solche Einträge der
    /// eigenen Liste versteckter Geräte freigeben (über die Aufgabe, sonst per UAC) und aus der Liste nehmen. Das geschieht
    /// nur einmal, auch wenn es scheitert – dann erklärt eine Meldung, wie es von Hand geht.
    /// </summary>
    private async Task ReleaseHiddenVirtualPadsAsync()
    {
        try
        {
            var ids = _settings().HiddenDevices.Where(HidHide.IsVirtualPad).Take(HidHide.MaxIds).ToList();
            if (ids.Count == 0 || _disposed || !HidHide.IsInstalled)
                return;
            Log.Info($"HidHide: eigenes virtuelles Pad von einer älteren Version versteckt ({string.Join(' ', ids)}) – wird freigegeben");
            var result = await HidHide.UnhideAsync(ids);
            var settings = _settings();
            settings.HiddenDevices = [.. settings.HiddenDevices.Where(id => !ids.Contains(id, StringComparer.OrdinalIgnoreCase))];
            RequestSave();
            if (result == HidHide.Outcome.Done)
                Log.Info("HidHide: virtuelles Pad wieder freigegeben");
            else if (!_disposed)
                Notify?.Invoke("Eine ältere SKZ-Connect-Version hat das eigene virtuelle DualShock 4 vor Spielen versteckt. Freigeben " +
                               "hat nicht geklappt – bitte im HidHide Configuration Client den Haken beim virtuellen DualShock 4 entfernen.");
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            Log.Error("HidHide: virtuelles Pad nicht freigegeben", e);
        }
    }

    private void OnLinkLost(IControllerLink link) => Track(Task.Run(() => RemoveLinkAsync(link)));

    /// <param name="quiet">Nur zum Neuöffnen (<see cref="ReopenAsync"/>): keine Meldung, die anderen Spieler rücken nicht auf.</param>
    private async Task RemoveLinkAsync(IControllerLink link, bool quiet = false)
    {
        if (!_links.TryRemove(new KeyValuePair<string, IControllerLink>(link.Id, link)))
            return;
        link.Lost -= OnLinkLost;
        Player? emptied = null;
        lock (_playerGate)
        {
            var player = _players.FirstOrDefault(p => p.Links.Contains(link));
            if (player is not null)
            {
                player.Remove(link);
                if (player.IsEmpty)
                {
                    _players.Remove(player);
                    emptied = player;
                }
            }
        }
        emptied?.Dispose();
        await link.DisposeAsync();
        _prepared.TryRemove(link.Id, out _);
        SyncPads(); // vom Paar aus Original und virtuell blieb vielleicht nur ein Original
        _retryAfter[link.Id] = Environment.TickCount64 + (quiet ? 500 : 1500);
        ControllerPairing.NoteDisconnected(link.Address); // eben getrennt ≠ Kopplungsmodus
        Log.Info($"{link.Kind.DisplayName()} getrennt");
        // Geist-Platz: war unser eigener virtueller Controller (ViGEm) – dafür gibt es keine Meldung.
        bool ghost = link.Id.StartsWith("XINPUT:", StringComparison.Ordinal) &&
            int.TryParse(link.Id.AsSpan(7), out int ghostSlot) && XInput.IsVirtual(ghostSlot);
        if (!_disposed && !ghost && !quiet)
        {
            ConnectionNotify?.Invoke($"{link.Kind.DisplayName()} getrennt");
            if (emptied is not null)
                CompactPlayers();
        }
        Changed?.Invoke();
    }

    /// <summary>
    /// Lücken schließen: Fällt ein Spieler weg (getrennt, Joy-Con zum Paar zusammengefasst), rücken die übrigen auf –
    /// wer Spieler 2 war, wird Spieler 1 usw. Die virtuellen Controller werden in der neuen Reihenfolge angelegt, damit
    /// Windows, Steam und Spiele dieselbe Reihenfolge sehen. Gemerkte Plätze bleiben unverändert; ein zurückkehrender
    /// Controller bekommt seinen Platz nur, wenn er frei ist, sonst reiht er sich hinten ein.
    /// </summary>
    private void CompactPlayers()
    {
        List<Player> ordered;
        var moved = new List<string>();
        long now = Environment.TickCount64;
        if (_reserved.Values.Any(r => now < r.Until))
            return; // ein Controller wird gerade neu geöffnet – danach folgt ein weiterer Aufruf
        lock (_playerGate)
        {
            ordered = [.. _players.OrderBy(p => p.Index)];
            if (ordered.Select((p, i) => p.Index == i).All(same => same))
                return;
            var settings = _settings();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (ordered[i].Index == i)
                    continue;
                ordered[i].MoveTo(i);
                moved.Add($"{ordered[i].DisplayName(settings)} ist jetzt Spieler {i + 1}");
            }
            foreach (var p in ordered)
                p.PublishDsu();
        }
        foreach (var p in ordered)
            p.ReleasePad();
        foreach (var p in ordered)
        {
            try
            {
                p.RestorePad();
            }
            catch (Exception e)
            {
                Log.Error($"Spieler {p.Index + 1}: virtuellen Controller neu anlegen", e);
            }
        }
        foreach (var message in moved)
        {
            Log.Info(message);
            Notify?.Invoke(message);
        }
        Changed?.Invoke();
    }

    private Player NewPlayer(int index, IControllerLink link)
    {
        var player = new Player(index, link, _settings, _factory, StaysOriginal);
        player.Changed += () => Changed?.Invoke();
        player.SplitRequested += (p, l) => Split(p, l);
        player.PairRequested += OnPairRequested;
        player.Warning += message => Notify?.Invoke(message);
        return player;
    }

    private int FreeIndex(string? address = null, string? id = null)
    {
        var used = _players.Select(p => p.Index).ToHashSet();
        long now = Environment.TickCount64;
        if (id is not null && _reserved.TryGetValue(id, out var own) && !used.Contains(own.Index))
            return own.Index;
        used.UnionWith(_reserved.Values.Where(r => now < r.Until).Select(r => r.Index));
        // Gemerkter Platz des Controllers, wenn frei und ohne Lücke davor – so landet er nach dem Verbinden wieder
        // dort, aber es entsteht kein „Spieler 3“ ohne Spieler 1 und 2.
        if (_settings().SlotFor(address) is { } slot && !used.Contains(slot) && slot <= _players.Count)
            return slot;
        return Enumerable.Range(0, MaxPlayers).FirstOrDefault(i => !used.Contains(i), -1);
    }

    /// <summary>
    /// Spieler auf einen anderen Platz setzen; ein dort sitzender Spieler tauscht. LEDs folgen, die virtuellen
    /// Controller werden in der neuen Reihenfolge neu angelegt (damit auch Spiele sie in dieser Reihenfolge sehen),
    /// und der Platz wird je Controller gemerkt.
    /// </summary>
    public void MovePlayer(Player player, int target)
    {
        if (target is < 0 or >= MaxPlayers)
            return;
        List<Player> ordered;
        Player? other;
        lock (_playerGate)
        {
            target = Math.Min(target, _players.Count - 1); // keine Lücken: höchstens der letzte belegte Platz
            if (!_players.Contains(player) || player.Index == target)
                return;
            other = _players.FirstOrDefault(p => p.Index == target);
            int from = player.Index;
            other?.MoveTo(from);
            player.MoveTo(target);
            other?.PublishDsu(); // sein neuer Slot wurde eben mit dem Umzug des anderen frei gemeldet
            player.PublishDsu();
            ordered = [.. _players.OrderBy(p => p.Index)];
        }
        // Erst alle virtuellen Controller abbauen, dann der Reihe nach anlegen: Windows vergibt die Xbox-Plätze
        // in Anlegereihenfolge.
        foreach (var p in ordered)
            p.ReleasePad();
        foreach (var p in ordered)
        {
            try
            {
                p.RestorePad();
            }
            catch (Exception e)
            {
                Log.Error($"Spieler {p.Index + 1}: virtuellen Controller neu anlegen", e);
            }
        }
        var settings = _settings();
        foreach (var p in other is null ? [player] : new[] { player, other })
            foreach (var link in p.Links)
                if (link.Address is { } address)
                    settings.SetSlot(address, p.Index);
        RequestSave();
        string message = other is null
            ? $"{player.Kind.DisplayName()} ist jetzt Spieler {target + 1}"
            : $"Spieler {player.Index + 1} und {other.Index + 1} getauscht";
        Log.Info(message);
        Notify?.Invoke(message);
        Changed?.Invoke();
    }

    /// <summary>Einen Joy-Con aus seinem Paar lösen: er wird ein eigener Spieler (quer gehalten).</summary>
    public void Split(Player player, IControllerLink link)
    {
        string? message = null;
        lock (_playerGate)
        {
            if (!_players.Contains(player) || !player.IsPair || !player.Links.Contains(link))
                return;
            int index = FreeIndex(link.Address);
            if (index < 0)
                return;
            player.Remove(link);
            try
            {
                _players.Add(NewPlayer(index, link));
            }
            catch (Exception e)
            {
                Log.Error("Joy-Con trennen: virtueller Controller nicht anlegbar", e);
                player.Add(link); // zurück ins Paar
                return;
            }
            message = $"Joy-Con getrennt – {link.Kind.DisplayName()} ist jetzt Spieler {index + 1}";
        }
        SyncPads();
        // Beide Hälften bleiben einzeln, auch beim nächsten Verbinden.
        foreach (var l in player.Links.Append(link))
            if (l.Address is { } address)
                JoyConModeChanged?.Invoke(address, true);
        Log.Info(message);
        Notify?.Invoke(message);
        Changed?.Invoke();
    }

    /// <summary>Ein Paar in zwei einzelne Joy-Con trennen (Knopf im Fenster).</summary>
    public void SplitPair(Player player)
    {
        var right = player.Links.FirstOrDefault(l => l.Kind.IsJoyCon() && !l.Kind.IsLeftJoyCon());
        if (player.IsPair && right is not null)
            Split(player, right);
    }

    /// <summary>Einzelnen Joy-Con mit einem passenden einzelnen Partner verbinden (Knopf im Fenster).</summary>
    public bool PairWithAnySingle(Player player)
    {
        Player? partner;
        lock (_playerGate)
            partner = _players.FirstOrDefault(p => p != player && !p.IsPair && p.Links.Count == 1 && player.CanPairWith(p.Links[0]));
        if (partner is null)
            return false;
        Merge(player, partner);
        return true;
    }

    /// <summary>Gibt es zu diesem einzelnen Joy-Con einen passenden Partner?</summary>
    public bool HasPartner(Player player)
    {
        lock (_playerGate)
            return _players.Any(p => p != player && !p.IsPair && p.Links.Count == 1 && player.CanPairWith(p.Links[0]));
    }

    /// <summary>Zwei einzelne Joy-Con (links + rechts) zu einem Spieler zusammenfügen.</summary>
    public void Merge(Player a, Player b)
    {
        Player? emptied = null;
        string? message = null;
        lock (_playerGate)
        {
            if (a == b || !_players.Contains(a) || !_players.Contains(b) || a.IsPair || b.IsPair)
                return;
            var link = b.Links.FirstOrDefault();
            if (link is null || !a.CanPairWith(link))
                return;
            // Die kleinere Spielernummer bleibt.
            if (b.Index < a.Index)
                (a, b) = (b, a);
            link = b.Links[0];
            b.Remove(link);
            _players.Remove(b);
            emptied = b;
            a.Add(link);
            message = $"Joy-Con zusammengefasst (Spieler {a.Index + 1})";
        }
        foreach (var l in a.Links)
            if (l.Address is { } address)
                JoyConModeChanged?.Invoke(address, false);
        emptied?.Dispose();
        SyncPads();
        Log.Info(message);
        Notify?.Invoke(message);
        if (emptied is not null)
            CompactPlayers();
        ApplyOutputMode(); // das Paar übernimmt ggf. die eigene Ausgabeart eines Joy-Con
        Changed?.Invoke();
    }

    /// <summary>Geste wie an der Switch: L am linken und R am rechten Joy-Con innerhalb einer Sekunde.</summary>
    private void OnPairRequested(Player requester)
    {
        Player? partner;
        lock (_playerGate)
        {
            long now = Environment.TickCount64;
            partner = _players.FirstOrDefault(p => p != requester && !p.IsPair && p.PairRequestTicks >= 0
                && now - p.PairRequestTicks < 1000 && p.Links.Count == 1 && requester.CanPairWith(p.Links[0]));
        }
        if (partner is not null)
            Merge(requester, partner);
    }

    /// <summary>Prüfmodus (--demo): simulierte Controller – Pro Controller 1+2 und je ein Joy-Con-Paar.</summary>
    public void StartDemo()
    {
        Log.Info("Demo-Modus: simulierte Controller werden hinzugefügt");
        if (Environment.GetCommandLineArgs().Contains("--demo-retro"))
        {
            int n = 10;
            foreach (var kind in new[]
                     {
                         ControllerKind.SnesController, ControllerKind.NesController, ControllerKind.N64Controller,
                         ControllerKind.MegaDrive, ControllerKind.WiiRemote, ControllerKind.WiiUPro,
                     })
                Attach(new DemoLink(kind, n++));
            return;
        }
        if (Environment.GetCommandLineArgs().Contains("--demo-all"))
        {
            // Je Art ein Controller (höchstens 8 Spieler): prüft die Karten aller Controller auf einmal.
            int n = 20;
            foreach (var kind in new[]
                     {
                         ControllerKind.GameCube2, ControllerKind.Pro1, ControllerKind.DualShock4, ControllerKind.DualSense,
                         ControllerKind.XboxController, ControllerKind.WiiRemote, ControllerKind.WiiUPro, ControllerKind.MegaDrive,
                     })
                Attach(new DemoLink(kind, n++));
            return;
        }
        // Nintendo-Aufstellung: Pro Controller 2, Switch-2-Joy-Con-Paar, Wii-Fernbedienung, Switch-1-Joy-Con-Paar.
        Attach(new DemoLink(ControllerKind.Pro2, 1));
        Attach(new DemoLink(ControllerKind.JoyCon2Left, 2));
        Attach(new DemoLink(ControllerKind.JoyCon2Right, 3));
        Attach(new DemoLink(ControllerKind.WiiRemote, 4));
        Attach(new DemoLink(ControllerKind.JoyCon1Left, 5));
        Attach(new DemoLink(ControllerKind.JoyCon1Right, 6));
    }

    /// <summary>
    /// Ausgabeart (allgemein oder je Controller) geändert: Spieler, deren virtueller Controller nicht mehr passt,
    /// bekommen einen neuen – dabei werden alle in Spielerreihenfolge neu angelegt, damit Windows und Steam die
    /// Xbox-Plätze weiter in dieser Reihenfolge vergeben.
    /// </summary>
    public void ApplyOutputMode()
    {
        var settings = _settings();
        var ordered = Players;
        if (ordered.All(p => p.Output == p.DesiredOutput(settings)))
            return;
        foreach (var p in ordered)
            p.ReleasePad();
        foreach (var p in ordered)
        {
            try
            {
                p.RestorePad();
            }
            catch (Exception e)
            {
                Log.Error($"Spieler {p.Index + 1}: Ausgabeart wechseln", e);
            }
        }
        Changed?.Invoke();
    }

    /// <summary>Virtuelle Controller an die Entscheidung „Original oder virtuell“ angleichen (<see cref="Player.SyncPad"/>).</summary>
    private void SyncPads()
    {
        if (_disposed)
            return;
        foreach (var p in Players)
        {
            try
            {
                p.SyncPad();
            }
            catch (Exception e)
            {
                Log.Error($"Spieler {p.Index + 1}: virtuellen Controller anlegen", e);
            }
        }
    }

    /// <summary>
    /// Ausgabeart für die Controller eines Spielers festlegen (null = wie allgemein eingestellt) oder, mit
    /// <paramref name="original"/>, Spielen immer das Original lassen.
    /// </summary>
    public void SetPlayerOutput(Player player, OutputMode? mode, bool original = false)
    {
        var settings = _settings();
        foreach (var link in player.Links)
        {
            if (link.Address is not { } address)
                continue;
            settings.SetOutput(address, mode);
            settings.SetView(address, original ? GameView.Original : null);
        }
        _originalRefused.Clear();
        RequestSave();
        Log.Info($"Spieler {player.Index + 1}: Ausgabe {(original ? "Original" : mode?.ToString() ?? "wie allgemein")}");
        ApplyOutputMode();
        ApplyGameView();
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        _restartTimer.Dispose();
        _inactivityTimer.Dispose();
        _cts.Cancel();
        _watcher.Received -= OnAdvertisement;
        _watcher.Stopped -= OnWatcherStopped;
        try { _watcher.Stop(); } catch (Exception) { /* bereits gestoppt */ }

        // Laufende Verbindungsversuche und Aufräumarbeiten abwarten, damit danach kein virtueller
        // Controller mehr entsteht und der ViGEm-Client sicher freigegeben werden kann.
        Task[] pending;
        lock (_tasks)
            pending = [.. _tasks];
        try { await Task.WhenAll(pending).WaitAsync(TimeSpan.FromSeconds(5)); } catch (Exception) { /* Zeitlimit */ }

        foreach (var p in Players)
            p.Dispose();
        lock (_playerGate)
            _players.Clear();
        foreach (var link in _links.Values)
        {
            link.Lost -= OnLinkLost;
            await link.DisposeAsync();
        }
        _links.Clear();
        _cts.Dispose();
    }
}

/// <summary>
/// „Schon 8 Controller verbunden“ einmal je Versuch melden, nicht einmal je Sitzung: Ein abgewiesenes Gerät versucht es
/// still weiter (Wartezeit 10 s, dann Suchtakt und Verbindungsaufbau). Liegt die letzte Abweisung länger als
/// <see cref="PauseMs"/> zurück, war das Gerät zwischendurch aus, abgezogen bzw. ein anderes am selben XInput-Platz – ein
/// neuer Versuch des Benutzers, der wieder eine Meldung bekommt.
/// </summary>
internal sealed class RefusalNotices
{
    /// <summary>Länger als Wartezeit (10 s) + Suchtakt (2 s) + längster Verbindungsaufbau (Bluetooth LE: 30 s).</summary>
    internal const long PauseMs = 45_000;

    private readonly ConcurrentDictionary<string, long> _lastRefusal = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Abweisung vermerken; true, wenn sie gemeldet werden soll (erste Abweisung eines Versuchs).</summary>
    public bool ShouldNotify(string id, long now)
    {
        // Alte Einträge entfernen – dabei fällt auch der eigene weg, wenn die Pause lang genug war.
        foreach (var (key, at) in _lastRefusal)
        {
            if (now - at > PauseMs)
                _lastRefusal.TryRemove(key, out _);
        }
        bool repeat = _lastRefusal.ContainsKey(id);
        _lastRefusal[id] = now;
        return !repeat;
    }

    /// <summary>Gerät wurde angenommen: eine spätere Abweisung ist ein neuer Versuch.</summary>
    public void Forget(string id) => _lastRefusal.TryRemove(id, out _);
}

/// <summary>
/// Zustand des Bluetooth-Adapters. In der Kodi-status.json als "on" | "off" | "missing" | "no_le"
/// (<see cref="KodiStatusWriter.BluetoothValue"/>).
/// </summary>
internal enum BluetoothAdapterState
{
    /// <summary>Bereit – Switch-2-Controller werden gesucht.</summary>
    On,
    /// <summary>Ausgeschaltet (oder die Suche startet nicht) – USB und XInput laufen weiter.</summary>
    Off,
    /// <summary>Kein Adapter bzw. Bluetooth nicht erreichbar.</summary>
    Missing,
    /// <summary>Adapter ohne Bluetooth LE: keine Switch-2-Controller, klassische (Switch 1, Sony, Wii) gehen weiter.</summary>
    NoLe,
}

/// <summary>Erkennung von Switch-1-Controllern an ihrem HID-Gerätepfad.</summary>
internal static class Switch1Devices
{
    /// <summary>
    /// Bluetooth: ...vid&amp;0002057e_pid&amp;2009..., USB: ...vid_057e&amp;pid_2009...
    /// </summary>
    public static ControllerKind KindFromHidPath(string path)
    {
        if (WirelessPadName(path) is not null)
            return ControllerKind.Pro1;
        var p = path.ToLowerInvariant();
        if (!p.Contains("vid&0002057e_pid&") && !p.Contains("vid_057e&pid_"))
            return ControllerKind.Unknown;
        foreach (var (pid, kind) in new[]
                 {
                     ("2009", ControllerKind.Pro1),
                     ("2006", ControllerKind.JoyCon1Left),
                     ("2007", ControllerKind.JoyCon1Right),   // auch NES-Controller (Typ aus der Geräteinfo)
                     ("200e", ControllerKind.JoyCon1Left),    // Ladegriff per USB: je Joy-Con eine Schnittstelle, Seite aus der Geräteinfo
                     ("2017", ControllerKind.SnesController),
                     ("2019", ControllerKind.N64Controller),
                     ("201e", ControllerKind.MegaDrive),
                     ("0306", ControllerKind.WiiRemote),
                     ("0330", ControllerKind.WiiRemote),       // Fernbedienung Plus oder Wii U Pro (Erweiterungskennung)
                 })
        {
            if (p.Contains($"pid&{pid}") || p.Contains($"pid_{pid}"))
                return kind;
        }
        return ControllerKind.Unknown;
    }

    /// <summary>
    /// Funk-Pads anderer Hersteller, die über Bluetooth das Protokoll des Switch Pro Controllers sprechen, sich aber mit
    /// eigener Kennung melden (nach SDL). Nur über Bluetooth: Am Kabel laden manche nur oder senden ein anderes Format.
    /// </summary>
    public static string? WirelessPadName(string path) => !HidPath.TryParse(path, out var id) || !id.Bluetooth ? null
        : (id.Vendor, id.Product) switch
        {
            (0x0F0D, 0x00F6) => "HORI Wireless Switch Pad",
            (0x0E6F, 0x0186) => "PDP Afterglow Wireless Controller",
            (0x0E6F, 0x018C) => "PDP REALMz Wireless Controller",
            (0x0E6F, 0x0193) => "Turtle Beach Wireless Controller (Switch 2)",
            (0x33DD, 0x0018) => "ZUIKI Evotop",
            (0x33DD, 0x0021) => "ZUIKI Evotop Axis",
            _ => null,
        };

    /// <summary>
    /// Lizenz-Controller im Switch-1-Protokoll (PowerA „Enhanced Wireless“ u. a.) melden über Bluetooth
    /// VID/PID 0000:0000 – im HID-Pfad steht die VID in den letzten vier Zeichen von „vid&amp;XXXXXXXX_pid&amp;“
    /// (die vorderen vier sind die VID-Herkunft).
    /// </summary>
    public static bool HasZeroBluetoothVendorId(string path)
    {
        var p = path.ToLowerInvariant();
        int v = p.IndexOf("vid&", StringComparison.Ordinal);
        return v >= 0 && v + 12 < p.Length && p[v + 12] == '_' && p.Substring(v + 8, 4) == "0000";
    }

    /// <summary>Produktnamen lizenzierter Bluetooth-Controller im Switch-1-Protokoll → Pro-Controller-Anlage.</summary>
    private static readonly string[] LicensedNames = ["Lic Pro Controller"];

    /// <summary>Art eines Lizenz-Controllers aus seiner Produktzeichenkette; Unknown bei Unbekanntem.</summary>
    public static ControllerKind LicensedKind(string? productName) =>
        productName is not null && LicensedNames.Any(n => productName.StartsWith(n, StringComparison.OrdinalIgnoreCase))
            ? ControllerKind.Pro1
            : ControllerKind.Unknown;
}
