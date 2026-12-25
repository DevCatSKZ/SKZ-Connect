using Switch2Pro.Protocol;

namespace SkzConnect.Android.Core;

/// <summary>
/// Ein verbundener Controller, wie ihn ein <see cref="Player"/> braucht: über Bluetooth LE direkt
/// (<see cref="Ble.Switch2Device"/>) oder von Android angebunden und hier übernommen (<see cref="Evdev.EvdevDevice"/>).
/// </summary>
public interface IPadDevice : IDisposable
{
    ControllerKind Kind { get; }
    /// <summary>Name für Karten und Benachrichtigung (übersetzt).</summary>
    string Name { get; }
    string Address { get; }
    DeviceCalibration Calibration { get; }
    string? SerialNumber { get; }
    string? Firmware { get; }
    ControllerState? LastState { get; }
    double ReportRate { get; }
    bool IsLost { get; }

    event Action<IPadDevice, ControllerState>? StateReceived;
    event Action<IPadDevice>? Lost;

    Task SetPlayerAsync(int playerIndex);
    Task PlayConnectFeedbackAsync();
    void SetRumble(byte large, byte small, float strength);
}
