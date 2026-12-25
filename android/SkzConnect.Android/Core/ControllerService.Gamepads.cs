using System.Collections.Concurrent;
using SkzConnect.Android.Evdev;
using SkzConnect.Android.Output;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Core;

/// <summary>
/// Controller, die Android selbst anbindet (PlayStation, Xbox, Wii, 8BitDo …): erkennen und übernehmen, solange ein
/// virtueller Controller möglich ist (Shizuku oder Root). Ohne ihn bleiben sie Android überlassen – ein übernommener
/// Controller käme sonst in keinem Spiel mehr an.
/// </summary>
public sealed partial class ControllerService
{
    /// <summary>Android meldet ein neues Gerät, bevor der Kernel alle zugehörigen angelegt hat (Touchpad, Nunchuk).</summary>
    private const int SettleMs = 700;

    private readonly SemaphoreSlim _gamepadWake = new(1, 1);
    /// <summary>Von Hand getrennt: Eingabegerät → Adresse. Bleibt frei, bis der Controller weg war.</summary>
    private readonly ConcurrentDictionary<string, string> _releasedPads = new();
    private IDisposable? _gamepadWatch;

    /// <summary>Controller neu suchen bzw. nach geänderter Einstellung freigeben.</summary>
    public void RefreshGamepads()
    {
        try
        {
            _gamepadWake.Release();
        }
        catch (SemaphoreFullException)
        {
            // ist schon geweckt
        }
    }

    private void OnOutputChanged()
    {
        UpdateNotification();
        RefreshGamepads();
    }

    private async Task GamepadLoopAsync(CancellationToken ct)
    {
        try
        {
            _gamepadWatch = EvdevSystem.Watch(RefreshGamepads);
            string? lastError = null;
            while (!ct.IsCancellationRequested)
            {
                // Geweckt wird bei jedem neuen Gerät; von selbst wird nur nach einem Fehlschlag weitergesucht.
                await _gamepadWake.WaitAsync(NextGamepadRetry(), ct);
                await Task.Delay(SettleMs, ct);
                try
                {
                    await UpdateGamepadsAsync(ct);
                    lastError = null;
                }
                catch (Exception e) when (!ct.IsCancellationRequested)
                {
                    if (e.Message != lastError)
                        Log.Error("Controller an Android suchen", e);
                    lastError = e.Message;
                    NoteFailure(GamepadScan);
                }
            }
        }
        catch (System.OperationCanceledException)
        {
        }
        catch (Exception e)
        {
            Log.Error("Controller an Android suchen", e);
        }
    }

    /// <summary>Eintrag in <see cref="_retry"/> für die Suche selbst.</summary>
    private const string GamepadScan = "getevent";
    /// <summary>Adressen der Controller, deren Übernahme zuletzt fehlschlug.</summary>
    private readonly HashSet<string> _failedPads = [];

    private int NextGamepadRetry()
    {
        long now = System.Environment.TickCount64;
        long next = long.MaxValue;
        foreach (string key in _failedPads.Append(GamepadScan))
            if (_retry.TryGetValue(key, out var retry))
                next = Math.Min(next, Math.Max(0, retry.Until - now));
        return next == long.MaxValue ? Timeout.Infinite : (int)next;
    }

    private List<EvdevDevice> TakenOver => [.. Players.SelectMany(p => p.Devices.ToList()).OfType<EvdevDevice>()];

    private async Task UpdateGamepadsAsync(CancellationToken ct)
    {
        if (!AppPrefs.TakeOverGamepads || OutputRouter.Shell is not { } shell || !shell.HasPermission())
        {
            foreach (var pad in TakenOver)
                OnLost(pad);
            ForgetGamepads();
            return;
        }
        if (!EvdevSystem.AnyController())
        {
            ForgetGamepads();
            return;
        }
        var (controllers, pressed) = EvdevSystem.Scan(shell);
        _retry.TryRemove(GamepadScan, out _);
        foreach (string path in _releasedPads.Keys)
            if (!controllers.Any(c => c.Main.Path == path && c.Address == _releasedPads.GetValueOrDefault(path)))
                _releasedPads.TryRemove(path, out _);
        foreach (string address in _failedPads.Where(a => controllers.All(c => c.Address != a)).ToList())
        {
            _failedPads.Remove(address);
            _retry.TryRemove(address, out _);
        }
        foreach (var controller in controllers)
        {
            if (TakenOver.FirstOrDefault(d => d.Path == controller.Main.Path && d.Address == controller.Address) is { } known)
            {
                known.UpdateNodes(controller, pressed);
                continue;
            }
            // Denselben Controller nie doppelt führen, etwa am Kabel und zugleich über Bluetooth.
            if (_releasedPads.ContainsKey(controller.Main.Path) || IsConnected(controller.Address)
                || _retry.TryGetValue(controller.Address, out var retry) && System.Environment.TickCount64 < retry.Until)
                continue;
            int twin = controllers.TakeWhile(c => c != controller)
                .Count(c => c.Main.Vendor == controller.Main.Vendor && c.Main.Product == controller.Main.Product);
            await TakeOverAsync(shell, controller, twin, pressed, ct);
        }
    }

    private void ForgetGamepads()
    {
        _releasedPads.Clear();
        foreach (string key in _failedPads.Append(GamepadScan))
            _retry.TryRemove(key, out _);
        _failedPads.Clear();
    }

    private async Task TakeOverAsync(IPrivilegedShell shell, EvdevController controller, int twin,
        Dictionary<string, IReadOnlySet<int>> pressed, CancellationToken ct)
    {
        Log.Info($"{controller.Name} an Android gefunden, übernehme …");
        EvdevDevice? device = null;
        bool added = false;
        try
        {
            device = await EvdevDevice.OpenAsync(shell, controller, twin, pressed, ct);
            added = !device.IsLost && AddToPlayer(device);
            if (added && Players.FirstOrDefault(p => p.Devices.Contains(device)) is { OutputBroken: true })
            {
                Log.Warn($"{device.Name}: kein virtueller Controller möglich – bleibt bei Android");
                OnLost(device);
                added = false;
            }
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            Log.Error($"{controller.Name}: Übernahme fehlgeschlagen", e);
        }
        if (added)
        {
            _failedPads.Remove(controller.Address);
            _retry.TryRemove(controller.Address, out _);
            return;
        }
        device?.Dispose();
        _failedPads.Add(controller.Address);
        NoteFailure(controller.Address);
    }
}
