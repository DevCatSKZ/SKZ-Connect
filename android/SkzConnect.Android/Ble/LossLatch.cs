namespace SkzConnect.Android.Ble;

/// <summary>
/// Merkt sich je Gerät, ob die Verbindung verloren ging – ohne Android-Abhängigkeiten (testbar in
/// android/SkzConnect.Android.Tests). „Verloren“ gibt es nur nach einer bestehenden Verbindung: Ein fehlgeschlagener
/// Verbindungsversuch (Status 133) ist kein Verlust, sonst würde der nächste, erfolgreiche Anlauf verworfen.
/// </summary>
internal sealed class LossLatch
{
    private const int Connecting = 0, Connected = 1, Lost = 2;
    private int _state;

    public bool IsLost => Volatile.Read(ref _state) == Lost;

    /// <summary>Vor jedem Verbindungsversuch.</summary>
    public void BeginAttempt() => Volatile.Write(ref _state, Connecting);

    public void SetConnected() => Interlocked.CompareExchange(ref _state, Connected, Connecting);

    /// <summary>true genau einmal: beim ersten Abbruch einer bestehenden Verbindung.</summary>
    public bool TrySetLost() => Interlocked.CompareExchange(ref _state, Lost, Connected) == Connected;
}
