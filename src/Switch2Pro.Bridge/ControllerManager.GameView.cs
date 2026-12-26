using System.Collections.Concurrent;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>
/// Was Spiele von den Controllern sehen: das Original oder den virtuellen Controller – entschieden, bevor SKZ Connect einen
/// Controller öffnet. So ist das Original schon versteckt, wenn der virtuelle Controller entsteht, und nichts erscheint doppelt.
/// </summary>
internal sealed partial class ControllerManager
{
    /// <summary>Verbindungen (Kennung), deren Original Spiele sehen sollen: kein virtueller Controller, nichts versteckt.</summary>
    private readonly ConcurrentDictionary<string, byte> _originals = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Sollte im Original bleiben, ist aber weiter versteckt (Freigeben gescheitert, fremdes Programm): virtuell lassen.</summary>
    private readonly ConcurrentDictionary<string, byte> _originalRefused = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Vorbereitete Geräte und das Ergebnis – ein ausgeschalteter Controller wird alle paar Sekunden neu versucht.</summary>
    private readonly ConcurrentDictionary<string, bool> _prepared = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Kennung für Einstellungen je Gerät, sobald bekannt (die Seriennummer am Kabel steht nicht im Pfad).</summary>
    private readonly ConcurrentDictionary<string, string> _addressOf = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Plätze von Spielern, deren Controller gerade nur neu geöffnet wird: Kennung → (Platz, gültig bis).</summary>
    private readonly ConcurrentDictionary<string, (int Index, long Until)> _reserved = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>So lange (ms) bleibt der Platz beim Neuöffnen frei.</summary>
    private const int ReserveMs = 20_000;

    /// <summary>Sehen Spiele bei dieser Verbindung das Original?</summary>
    private bool StaysOriginal(IControllerLink link) => _originals.ContainsKey(link.Id);

    private GameViewDecision DecideView(ControllerKind kind, string? address, bool lowEnergy) =>
        GameVisibility.Decide(_settings(), kind, address, lowEnergy, Steam.IsInstalled);

    /// <summary>Entscheidung für einen verbundenen Spieler (Joy-Con-Paar: Original nur, wenn es für beide gilt).</summary>
    public GameViewDecision ViewOf(Player player)
    {
        GameViewDecision last = new(false, GameViewReason.NotSupported);
        foreach (var link in player.Links)
        {
            last = link is DemoLink ? new(false, GameViewReason.Chosen) : DecideView(link.Kind, link.Address, link.Transport == Transport.BluetoothLE);
            if (!last.Original)
                return last;
        }
        return last;
    }

    /// <summary>Kann dieser Spieler im Original bleiben (Windows oder Steam kennt alle seine Controller)?</summary>
    public static bool CanStayOriginal(Player player) => player.Links is { Count: > 0 } links
        && links.All(l => !l.Native && l is not DemoLink && GameVisibility.CanStayOriginal(l.Kind, l.Transport == Transport.BluetoothLE));

    /// <summary>
    /// Gerät vor dem Öffnen für Spiele verstecken oder freigeben. Rückgabe: Original bleibt für Spiele. Verstecken nur über
    /// die Aufgabe des Installers (ohne Rückfrage); sonst folgt es wie bisher nach dem Verbinden mit einer Abfrage für alle.
    /// </summary>
    private async Task<bool> PrepareAsync(string id, ControllerKind kind, string? hidPath, string prefix = "USB:")
    {
        string? instance = hidPath is null ? null : UsbNative.GetInstanceId(hidPath);
        string? address = _addressOf.GetValueOrDefault(id)
            ?? (hidPath is null ? null : DeviceTree.BluetoothAddress(hidPath)) ?? (instance is null ? null : prefix + instance);
        bool original = DecideView(kind, address, lowEnergy: false).Original && !_originalRefused.ContainsKey(id);
        if (instance is null || _prepared.TryGetValue(id, out bool done) && done == original)
            return Mark(original);
        if (original)
        {
            if (!await ShowOriginalAsync(instance, hidPath!))
            {
                _originalRefused.TryAdd(id, 0);
                Log.Warn($"{id}: Original bleibt versteckt – Spiele bekommen den virtuellen Controller");
                original = false;
            }
        }
        else if (_settings().HideFromGames && !_settings().IsKeptVisible(instance) && !IsHideDeclined(instance)
                 && await Task.Run(() => HidHide.IsSilent) && DeviceTree.IsPhysicalInstance(instance))
        {
            await HideFirstAsync(instance, hidPath!);
        }
        _prepared[id] = original;
        return Mark(original);

        bool Mark(bool value)
        {
            if (value)
                _originals.TryAdd(id, 0);
            else
                _originals.TryRemove(id, out _);
            return value;
        }
    }

    private bool IsHideDeclined(string instance)
    {
        lock (_hidePending)
            return _hideDeclined.Contains(instance);
    }

    /// <summary>Original verstecken und neu anmelden, damit auch Programme es loslassen, die es schon offen hatten (Steam).</summary>
    private async Task HideFirstAsync(string instance, string hidPath)
    {
        await _hideGate.WaitAsync(_cts.Token);
        try
        {
            var (result, hidden) = await HideCoreAsync([instance], restart: true);
            if (hidden.Count == 0)
                return; // war schon versteckt
            if (result == HidHide.Outcome.Done)
            {
                Log.Info($"HidHide: {instance} versteckt und neu angemeldet");
            }
            else if (result == HidHide.Outcome.NotRestarted)
            {
                Log.Info($"HidHide: {instance} versteckt, aber nicht neu angemeldet (von einem Programm belegt)");
                if (System.Diagnostics.Process.GetProcessesByName("steam").Length > 0)
                    Notify?.Invoke("Original-Controller vor Spielen versteckt. Steam bitte einmal neu starten – danach sieht es nur noch den virtuellen Controller.");
            }
            else
            {
                lock (_hidePending)
                    _hideDeclined.Add(instance);
                Notify?.Invoke("Original-Controller nicht versteckt (Fehler, Details im Protokoll). Nachholen: Seite „Was sehen Spiele?“ → „Beheben“.");
            }
        }
        catch (Exception e) when (e is not (OutOfMemoryException or OperationCanceledException))
        {
            Log.Error("HidHide: Verstecken fehlgeschlagen", e);
        }
        finally
        {
            _hideGate.Release();
        }
        await WaitForPathAsync(hidPath);
    }

    /// <summary>Selbst verstecktes Original wieder freigeben und neu anmelden. false = Spiele sähen es weiterhin nicht.</summary>
    private async Task<bool> ShowOriginalAsync(string instance, string hidPath)
    {
        if (!HidHide.IsInstalled)
            return true;
        bool Mine(string id) => string.Equals(id, instance, StringComparison.OrdinalIgnoreCase);
        if (_settings().HiddenDevices.Any(Mine))
        {
            await ReleaseOwnAsync(Mine, restart: true);
            await WaitForPathAsync(hidPath);
        }
        return await HidHide.ReadStateAsync() is not { Cloaked: true } state || !state.Devices.Contains(instance);
    }

    /// <summary>Nach dem Neuanmelden warten, bis Windows das Gerät wieder meldet (höchstens 5 s).</summary>
    private async Task WaitForPathAsync(string hidPath)
    {
        for (int i = 0; i < 25; i++)
        {
            if (UsbNative.GetInterfacePaths(UsbNative.HidInterface).Contains(hidPath, StringComparer.OrdinalIgnoreCase))
                return;
            await Task.Delay(200, _cts.Token);
        }
    }

    /// <summary>Ist diese HID-Schnittstelle ein Gamepad? Andere (Tastatur eines Funkempfängers) nie verstecken.</summary>
    private static bool IsGamepadInterface(string path)
    {
        try
        {
            using var device = UsbNative.Open(path, 0);
            return UsbNative.GetHidCaps(device) is { UsagePage: 0x01, Usage: 0x04 or 0x05 };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }

    // ---------- Einstellungen geändert ----------

    private int _applyingView;
    private volatile bool _applyViewAgain;

    /// <summary>
    /// Passt noch, was Spiele sehen? Controller, für die sich die Entscheidung geändert hat (Einstellung, Profil, eigene
    /// Belegung), werden still neu geöffnet und dabei versteckt bzw. freigegeben.
    /// </summary>
    /// <param name="retry">Vom Benutzer gewählt: auch erneut versuchen, was vorher nicht ging.</param>
    public void ApplyGameView(bool retry = false)
    {
        if (_disposed)
            return;
        if (retry)
            _originalRefused.Clear();
        _applyViewAgain = true;
        if (Interlocked.Exchange(ref _applyingView, 1) == 1)
            return; // die laufende Prüfung sieht den Vermerk und fängt noch einmal an
        Track(Task.Run(async () =>
        {
            try
            {
                while (_applyViewAgain && !_disposed)
                {
                    _applyViewAgain = false;
                    foreach (var player in Players)
                        await ApplyGameViewAsync(player);
                }
            }
            finally
            {
                Volatile.Write(ref _applyingView, 0);
                if (_applyViewAgain)
                    ApplyGameView(); // genau beim Beenden gewünscht
            }
        }));
    }

    private async Task ApplyGameViewAsync(Player player)
    {
        var links = player.Links;
        if (links.Count == 0 || links.Any(l => l is DemoLink or XInputLink || l.Transport == Transport.BluetoothLE))
            return;
        var view = ViewOf(player);
        bool wanted = view.Original && !links.Any(l => _originalRefused.ContainsKey(l.Id));
        if (wanted == player.Original)
        {
            // Paar, bei dem nur ein Joy-Con im Original bleiben sollte: Beide zusammen gibt es nur als virtuellen Controller.
            var alone = wanted ? [] : links.Where(StaysOriginal).ToList();
            if (alone.Count == 0)
                return;
            foreach (var link in alone)
                _originalRefused.TryAdd(link.Id, 0);
            await ReopenAsync(player);
            return;
        }
        Log.Info($"Spieler {player.Index + 1}: Spiele sehen jetzt {(wanted ? "das Original" : "den virtuellen Controller")} ({view.Reason})");
        Notify?.Invoke(wanted ? "Spiele sehen jetzt den Original-Controller."
            : view.Reason == GameViewReason.OwnSettings
                ? "Spiele sehen jetzt den virtuellen Controller, damit eigene Belegung und Werte wirken."
                : "Spiele sehen jetzt den virtuellen Controller.");
        await ReopenAsync(player);
    }

    /// <summary>Controller eines Spielers still trennen; die Suche öffnet sie gleich wieder, auf demselben Platz.</summary>
    private async Task ReopenAsync(Player player)
    {
        long until = Environment.TickCount64 + ReserveMs;
        var links = player.Links;
        foreach (var link in links)
        {
            _reserved[link.Id] = (player.Index, until);
            _prepared.TryRemove(link.Id, out _);
        }
        foreach (var link in links)
            await RemoveLinkAsync(link, quiet: true);
        Track(Task.Run(async () =>
        {
            await Task.Delay(ReserveMs + 500, _cts.Token);
            foreach (var link in links)
                _reserved.TryRemove(link.Id, out _);
            CompactPlayers(); // nicht wiedergekommen: Lücke schließen
        }));
    }

    /// <summary>Doppelt sichtbare Originale verstecken (Seite „Was sehen Spiele?“ und Knopf auf der Karte).</summary>
    public async Task FixDuplicatesAsync(IReadOnlyList<Player> players)
    {
        var settings = _settings();
        var links = players.SelectMany(p => p.Links).Where(l => l.HidInstanceId is not null && l is not XInputLink).ToList();
        if (links.Count == 0)
            return;
        settings.HideFromGames = true;
        settings.SetKeptVisible([.. links.SelectMany(l => l.HideIds)], visible: false);
        lock (_hidePending)
            _hideDeclined.ExceptWith(links.SelectMany(l => l.HideIds));
        RequestSave();
        if (await Task.Run(() => HidHide.IsSilent))
        {
            foreach (var player in players)
                await ReopenAsync(player);
        }
        else
        {
            foreach (var link in links)
                QueueHide(link);
        }
    }

    // ---------- Nur auf Wunsch verbinden ----------

    /// <summary>Ausdrücklich gewünschte Verbindungen: Adresse → gültig bis.</summary>
    private readonly ConcurrentDictionary<string, long> _connectRequests = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Geräte (Pfad) von Controllern, die sich nicht von selbst verbinden sollen – Adresse erst nach dem Öffnen bekannt.</summary>
    private readonly ConcurrentDictionary<string, string> _manualDevices = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>So lange (ms) gilt „Verbinden“: Zeit, um am Controller eine Taste zu drücken.</summary>
    internal const int ConnectRequestMs = 60_000;

    /// <summary>Diesen Controller jetzt verbinden, auch wenn er es nicht von selbst tun soll.</summary>
    public void RequestConnect(string address)
    {
        _connectRequests[address] = Environment.TickCount64 + ConnectRequestMs;
        _suppressed.TryRemove(address, out _);
        foreach (var (id, known) in _addressOf)
            if (string.Equals(known, address, StringComparison.OrdinalIgnoreCase))
                _locks.Remove(id);
    }

    /// <summary>Darf sich der Controller mit dieser Adresse jetzt verbinden?</summary>
    private bool MayConnect(string? address) =>
        _settings().ConnectsAutomatically(address) || IsConnectRequested(address!);

    private bool IsConnectRequested(string address) =>
        _connectRequests.TryGetValue(address, out long until) && Environment.TickCount64 < until;

    /// <summary>
    /// Gerät überspringen, weil es sich nicht von selbst verbinden soll? Hatte SKZ Connect es früher versteckt, wird es
    /// freigegeben – sonst sähe es gar kein Programm.
    /// </summary>
    private bool WaitsForUser(string path)
    {
        if (_settings().ManualConnect.Count == 0)
            return false;
        string? address = _manualDevices.GetValueOrDefault(path) ?? _addressOf.GetValueOrDefault(path) ?? DeviceTree.BluetoothAddress(path)
            ?? (UsbNative.GetInstanceId(path) is not { } id ? null : _settings().ConnectsAutomatically($"HID:{id}") ? $"USB:{id}" : $"HID:{id}");
        if (MayConnect(address))
            return false;
        ReleaseUnused(path);
        return true;
    }

    private readonly ConcurrentDictionary<string, byte> _releasedUnused = new(StringComparer.OrdinalIgnoreCase);

    private void ReleaseUnused(string path)
    {
        if (UsbNative.GetInstanceId(path) is not { } instance || !_settings().IsHidden(instance) || !_releasedUnused.TryAdd(instance, 0))
            return;
        _prepared.TryRemove(path, out _);
        Track(ReleaseOwnAsync(id => string.Equals(id, instance, StringComparison.OrdinalIgnoreCase), restart: true));
    }

    /// <summary>Nach dem Öffnen: Soll sich dieser Controller doch nicht von selbst verbinden (Adresse erst jetzt bekannt)?</summary>
    private bool RejectManual(IControllerLink link)
    {
        if (link.Address is not { } address || MayConnect(address))
            return false;
        _manualDevices[link.Id] = address;
        Log.Info($"{link.Id}: verbindet sich nur auf Wunsch");
        if (link.HidInstanceId is not null && link.Transport != Transport.BluetoothLE && link.Id.StartsWith(@"\\?\", StringComparison.Ordinal))
            ReleaseUnused(link.Id);
        return true;
    }
}
