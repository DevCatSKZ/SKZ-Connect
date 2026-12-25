using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Links;

/// <summary>
/// Gamepad ohne eigenes Protokoll in SKZ Connect (8BitDo, Google Stadia, Logitech …) über USB- oder Bluetooth-HID. Welche
/// Taste wo liegt, sagt die <see cref="GamepadDatabase"/>; gelesen wird nach der HID-Beschreibung des Geräts.
/// Vibration gibt es, wo das Format bekannt ist (8BitDo, Stadia, Logitech), Gyro und Akku nur bei 8BitDo (<see cref="EightBitDo"/>).
/// </summary>
internal sealed class GamepadHidLink : IControllerLink
{
    private readonly HidChannel _hid;
    private readonly HidGamepadReader _reader;
    private readonly GamepadMapping _mapping;
    private readonly CancellationTokenSource _cts = new();
    private readonly RateMeter _rate = new();
    private readonly RumbleFormat _rumble;
    /// <summary>8BitDo mit vollem Berichtsformat: eigene Zuordnung und Fähigkeiten, sonst null.</summary>
    private readonly (GamepadMapping Mapping, EightBitDoFeatures Features)? _eightBitDo;
    private readonly object _rumbleGate = new();
    private (byte Large, byte Small) _sentRumble;
    private long _rumbleSentAt;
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
    public bool HasRumble => _rumble != RumbleFormat.None;
    public bool HasMotion => _eightBitDo is { Features.Motion: true };
    public bool IsLost => Volatile.Read(ref _lostRaised) == 1;

    public event Action<IControllerLink, ControllerState>? StateReceived;
    public event Action<IControllerLink>? Lost;

    private enum RumbleFormat
    {
        None,
        Stadia,
        EightBitDo,
        Logitech,
    }

    private GamepadHidLink(string path, HidPath id, HidChannel hid, HidGamepadReader reader, GamepadMapping mapping, EightBitDoFeatures eightBitDo)
    {
        Id = path;
        HidInstanceId = UsbNative.GetInstanceId(path);
        Transport = id.Bluetooth ? Transport.Bluetooth : Transport.Usb;
        Address = (id.Bluetooth ? DeviceTree.BluetoothAddress(path) : null) ?? $"HID:{HidInstanceId ?? path}";
        ProductName = mapping.Name;
        _eightBitDo = eightBitDo.Any ? (EightBitDo.Mapping(id.Product), eightBitDo) : null;
        _rumble = id is { Vendor: 0x18D1, Product: 0x9400 } ? RumbleFormat.Stadia
            : eightBitDo.Rumble && hid.OutputLength > 0 ? RumbleFormat.EightBitDo
            : LogitechRumble.Supports(id.Vendor, id.Product) && hid.OutputLength >= LogitechRumble.Length ? RumbleFormat.Logitech
            : RumbleFormat.None;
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
        && (GamepadDatabase.Knows(GamepadPlatform.Windows, id.Vendor, id.Product) || EightBitDo.Name(id.Vendor, id.Product) is not null);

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
            var eightBitDo = ReadEightBitDoFeatures(hid, id);
            var mapping = GamepadDatabase.Find(GamepadPlatform.Windows, new GamepadId(3, id.Vendor, id.Product, 0), m => layout.Fits(m, buttons))
                ?? (eightBitDo.Any ? EightBitDo.Mapping(id.Product) : null);
            if (mapping is null)
            {
                reader.Dispose();
                hid.Dispose();
                return null;
            }
            var link = new GamepadHidLink(path, id, hid, reader, layout.WithAnalogTriggers(mapping), eightBitDo);
            Task.Run(() => link.ReadLoopAsync(link._cts.Token)).Forget($"{mapping.Name}: Eingaben");
            Log.Info($"{mapping.Name} bereit ({path}): {buttons} Tasten, {layout.AxisCount} Achsen, {layout.HatCount} Steuerkreuz"
                + (eightBitDo.Any ? $" (Vibration {link.HasRumble}, Gyro {link.HasMotion}, Akku {eightBitDo.Battery})" : ""));
            return link;
        }
        catch
        {
            reader?.Dispose();
            hid.Dispose();
            throw;
        }
    }

    /// <summary>Fähigkeiten eines 8BitDo-Controllers abfragen; die Abfrage schaltet bei älteren Modellen zugleich das volle Format ein.</summary>
    private static EightBitDoFeatures ReadEightBitDoFeatures(HidChannel hid, HidPath id)
    {
        if (EightBitDo.Name(id.Vendor, id.Product) is null)
            return default;
        byte[]? feature = null;
        if (EightBitDo.FeatureReport(id.Product) is { } report && hid.FeatureLength > 0)
            for (int attempt = 0; attempt < 5 && (feature = hid.GetFeatureReport(report)) is null; attempt++)
                Thread.Sleep(10);
        return EightBitDo.Features(id.Product, feature, hid.InputLength);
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
                RepeatRumble();
                if (Decode(buffer, n) is not { } state)
                    continue;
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

    private ControllerState? Decode(byte[] buffer, int length)
    {
        if (_eightBitDo is { } pad && EightBitDo.TryParse(buffer.AsSpan(0, length), pad.Mapping, pad.Features, out var state))
            return state;
        return _reader.Update(buffer, length) ? _mapping.Decode(_reader.Buttons, _reader.Axes, _reader.Hats) : null;
    }

    public void SetRumble(byte large, byte small, float strength)
    {
        if (!HasRumble || _closed != 0)
            return;
        var motors = ((byte)Math.Min(255f, large * strength), (byte)Math.Min(255f, small * strength));
        lock (_rumbleGate)
        {
            if (motors == _sentRumble)
                return;
            SendRumble(motors);
        }
    }

    /// <summary>Laufende Vibration alle 2 s wiederholen (wie SDL): Manche Controller hören sonst von selbst auf.</summary>
    private void RepeatRumble()
    {
        lock (_rumbleGate)
            if (_sentRumble != default && _closed == 0 && Environment.TickCount64 - _rumbleSentAt >= 2000)
                SendRumble(_sentRumble);
    }

    private void SendRumble((byte Large, byte Small) motors)
    {
        _sentRumble = motors;
        _rumbleSentAt = Environment.TickCount64;
        _hid.WriteAsync(BuildRumble(motors.Large, motors.Small), _cts.Token).Forget($"{ProductName}: Vibration");
    }

    private byte[] BuildRumble(byte large, byte small) => _rumble switch
    {
        RumbleFormat.EightBitDo => EightBitDo.Rumble(large, small),
        RumbleFormat.Logitech => LogitechRumble.Report(large, small),
        _ => StadiaRumble(large, small, _hid.OutputLength),
    };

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

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _closed, 1) == 1)
            return;
        _cts.Cancel();
        bool rumbling;
        lock (_rumbleGate)
            rumbling = _sentRumble != default;
        if (rumbling && !IsLost)
        {
            // Von Hand getrennt, während er vibriert: einmal „aus“ schicken, sonst läuft der Motor weiter.
            var stop = _hid.WriteAsync(BuildRumble(0, 0), CancellationToken.None);
            try
            {
                await stop.WaitAsync(TimeSpan.FromMilliseconds(200));
            }
            catch (TimeoutException)
            {
                stop.Forget($"{ProductName}: Vibration aus");
            }
            catch (Exception)
            {
                // Controller schon weg.
            }
        }
        _hid.Dispose();
    }
}
