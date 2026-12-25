using Switch2Pro.Protocol;

namespace SkzConnect.Android.Output;

/// <summary>Ein Ausgabeweg für einen Spieler (virtueller Controller und/oder Touch).</summary>
public interface IVirtualPad : IDisposable
{
    void Update(GamepadState state);

    /// <summary>Spiel lässt vibrieren: große/kleine Amplitude 0…255.</summary>
    event Action<byte, byte>? Rumble;

    /// <summary>Ausgabe endgültig ausgefallen (z. B. hid-Prozess beendet) – das Pad muss neu angelegt werden.</summary>
    bool Broken => false;
}
