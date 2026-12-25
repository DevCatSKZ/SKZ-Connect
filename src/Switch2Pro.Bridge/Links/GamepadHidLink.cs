using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Links;

/// <summary>
/// Gamepad ohne eigenes Protokoll in SKZ Connect (8BitDo, Google Stadia, Logitech …) über USB- oder Bluetooth-HID. Welche
/// Taste wo liegt, sagt die <see cref="GamepadDatabase"/>; gelesen wird nach der HID-Beschreibung des Geräts.
/// Vibration nur beim Stadia-Controller – bei den anderen ist das Format herstellereigen.
/// </summary>
internal sealed class GamepadHidLink : IControllerLink
{
    private readonly HidChannel _hid;
    private readonly HidGamepadReader _reader;
    private readonly GamepadMapping _mapping;
    private readonly CancellationTokenSource _cts = new();
    private readonly RateMeter _rate = new();
    private readonly bool _stadia;
    private (byte Large, byte Small) _sentRumble;
    private int _closed, _lostRaised;

    public ControllerKind Kind => ControllerKind.Gamepad;
    public Transport Transport { get; }
    public string Id { get; }
    public string? Address { get; }
    public string? ProductName { get; }
    /// <summary>Spiele sehen das Gamepad zusätzlich direkt – per HidHide verstecken (Extras „Doppelt angezeigt?“).</summary>
    public string? HidInstanceId { get; }
    public DeviceCalibration Calibration => GamepadMapping.Calibration;
    public ControllerInfo Info { get; } = new();
    public ControllerState? LastState { get; private set; }
    public double ReportRate => _rate.Rate;
    public bool HasRumble => _stadia;
    public bool IsLost => Volatile.Read(ref _lostRaised) == 1;

    public event Action<IControllerLink, ControllerState>? StateReceived;
    public event Action<IControllerLink>? Lost;

    private GamepadHidLink(string path, HidPath id, HidChannel hid, HidGamepadReader reader, GamepadMapping mapping)
    {
        Id = path;
        HidInstanceId = UsbNative.GetInstanceId(path);
        Transport = id.Bluetooth ? Transport.Bluetooth : Transport.Usb;
        Address = (id.Bluetooth ? DeviceTree.BluetoothAddress(path) : null) ?? $"HID:{HidInstanceId ?? path}";
        ProductName = mapping.Name;
        _stadia = id is { Vendor: 0x18D1, Product: 0x9400 };
        (_hid, _reader, _mapping) = (hid, reader, mapping);
    }

    /// <summary>
    /// Kommt dieser HID-Pfad für die Datenbank in Frage? Nicht: Xbox-Controller („IG_“, laufen über XInput), Nintendo-Geräte
    /// (eigene Protokolle) und Modelle, die SKZ Connect selbst besser kennt.
    /// </summary>
    internal static bool IsCandidate(string path, out HidPath id) =>
        HidPath.TryParse(path, out id)
        && !path.Contains("&ig_", StringComparison.OrdinalIgnoreCase)
        && id.Vendor != 0x057E
        && PlayStationDevices.Find(id.Vendor, id.Product) is null
        && GamepadDatabase.Knows(GamepadPlatform.Windows, id.Vendor, id.Product);

    /// <summary>Öffnen; null, wenn diese Schnittstelle kein Gamepad ist oder die Datenbank nicht zu ihr passt.</summary>
    public static GamepadHidLink? Open(string path, HidPath id)
    {
        var hid = new HidChannel(path);
        HidGamepadReader? reader = null;
        try
        {
            if (!hid.IsGamepad)
            {
                hid.Dispose();
                return null;
            }
            reader = hid.CreateGamepadReader();
            var layout = reader.Layout;
            int buttons = reader.ButtonCount;
            if (GamepadDatabase.Find(GamepadPlatform.Windows, new GamepadId(3, id.Vendor, id.Product, 0), m => layout.Fits(m, buttons)) is not { } mapping)
            {
                reader.Dispose();
                hid.Dispose();
                return null;
            }
            var link = new GamepadHidLink(path, id, hid, reader, layout.WithAnalogTriggers(mapping));
            Task.Run(() => link.ReadLoopAsync(link._cts.Token)).Forget($"{mapping.Name}: Eingaben");
            Log.Info($"{mapping.Name} bereit ({path}): {buttons} Tasten, {layout.AxisCount} Achsen, {layout.HatCount} Steuerkreuz");
            return link;
        }
        catch
        {
            reader?.Dispose();
            hid.Dispose();
            throw;
        }
    }

    private async Task ReadLoopAsync(CancellationToken ct)
    {
        var buffer = new byte[Math.Max(64, _hid.InputLength)];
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
                if (!_reader.Update(buffer, n))
                    continue;
                _rate.Tick();
                var state = _mapping.Decode(_reader.Buttons, _reader.Axes, _reader.Hats);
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
        }
        catch (OperationCanceledException)
        {
        }
        catch (IOException e)
        {
            Log.Info($"{ProductName}: getrennt ({Log.Reason(e)})");
            RaiseLost();
        }
        finally
        {
            _reader.Dispose();
        }
    }

    public void SetRumble(byte large, byte small, float strength)
    {
        if (!_stadia || _closed != 0)
            return;
        var motors = ((byte)Math.Min(255f, large * strength), (byte)Math.Min(255f, small * strength));
        if (motors == _sentRumble)
            return;
        _sentRumble = motors;
        _hid.WriteAsync(StadiaRumble(motors.Item1, motors.Item2, _hid.OutputLength), _cts.Token).Forget($"{ProductName}: Vibration");
    }

    /// <summary>Stadia: Bericht 0x05 mit zwei 16-Bit-Stärken, großer Motor zuerst (hid-google-stadiaff.c im Linux-Kernel).</summary>
    internal static byte[] StadiaRumble(byte large, byte small, int length)
    {
        var report = new byte[Math.Max(5, length)];
        report[0] = 0x05;
        report[1] = report[2] = large;
        report[3] = report[4] = small;
        return report;
    }

    public Task SetPlayerAsync(int playerIndex) => Task.CompletedTask;

    private void RaiseLost()
    {
        if (Interlocked.Exchange(ref _lostRaised, 1) == 0)
            Lost?.Invoke(this);
    }

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
            return ValueTask.CompletedTask;
        _cts.Cancel();
        _hid.Dispose();
        return ValueTask.CompletedTask;
    }
}
