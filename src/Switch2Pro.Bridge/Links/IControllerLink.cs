using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Links;

/// <summary>Wie ein Controller angebunden ist.</summary>
internal enum Transport
{
    /// <summary>Bluetooth LE (Switch-2-Controller, direkt über die App).</summary>
    BluetoothLE,
    /// <summary>Bluetooth Classic HID (Switch-1-Controller, in Windows gekoppelt).</summary>
    Bluetooth,
    Usb,
    /// <summary>Über XInput (Xbox-Controller – Windows verrät nicht, ob USB, Bluetooth oder Adapter).</summary>
    XInput,
}

/// <summary>Was die App über einen Controller weiß (für die Anzeige).</summary>
internal sealed record ControllerInfo
{
    public string? SerialNumber { get; init; }
    public string? Firmware { get; init; }
    /// <summary>Gehäusefarbe (RGB), falls bekannt.</summary>
    public int? BodyColor { get; init; }
    public int? ButtonColor { get; init; }
    public int? GripColor { get; init; }
}

/// <summary>
/// Eine Verbindung zu genau einem physischen Controller. Liefert vereinheitlichte Zustände und nimmt
/// Vibration und Spielernummer entgegen. Den virtuellen Controller besitzt der <see cref="Player"/>.
/// </summary>
internal interface IControllerLink : IAsyncDisposable
{
    ControllerKind Kind { get; }
    Transport Transport { get; }
    /// <summary>Eindeutige Kennung (Bluetooth-Adresse "AA:BB:…" oder Gerätepfad).</summary>
    string Id { get; }
    /// <summary>Bluetooth-Adresse zur Anzeige, falls bekannt.</summary>
    string? Address { get; }
    DeviceCalibration Calibration { get; }
    ControllerInfo Info { get; }
    ControllerState? LastState { get; }
    /// <summary>Eingabeberichte pro Sekunde (gleitend gemessen).</summary>
    double ReportRate { get; }
    /// <summary>Letzte Eingabeberichte je Tastenwechsel (für „Diagnose exportieren“), null ohne rohe Berichte.</summary>
    ReportTrace? Trace => null;
    bool IsLost { get; }
    /// <summary>Kann SKZ Connect diesen Controller vibrieren lassen?</summary>
    bool HasRumble => KindInfo.HasRumble(Kind);
    /// <summary>Hat dieser Controller Bewegungssensoren, die SKZ Connect lesen kann?</summary>
    bool HasMotion => KindInfo.HasMotion(Kind);
    /// <summary>Joy-Con 2 steckt im Charging Grip (dessen GL/GR-Tasten sind dann eingeschaltet).</summary>
    bool InGrip => false;
    /// <summary>Eigener Gerätename (z. B. Kabel-Gamepads von HORI/PowerA), sonst null = Name der Controller-Art.</summary>
    string? ProductName => null;
    /// <summary>HID-Instanz eines USB-Geräts, das Spiele zusätzlich direkt sehen (zum Verstecken per HidHide), sonst null.</summary>
    string? HidInstanceId => null;
    /// <summary>Alle Geräteinstanzen, die Spiele direkt sehen (Xbox-Controller haben mehrere).</summary>
    IReadOnlyList<string> HideIds => HidInstanceId is { } id ? [id] : [];
    /// <summary>
    /// Controller ist für Spiele schon nativ sichtbar (Xbox über XInput ohne „Belegung im Spiel“): kein virtueller Controller,
    /// damit nichts doppelt ankommt. Einstellungen wie Tastatur-Belegungen greifen trotzdem.
    /// </summary>
    bool Native => false;
    /// <summary>Bei nativen XInput-Controllern der Platz (0–3), den Windows vergibt; sonst null.</summary>
    int? NativeSlot => null;
    /// <summary>
    /// Spiele und Steam benutzen das Original: Ab jetzt nur noch mitlesen – keine LEDs, keine Lichtleiste, keine Kanäle
    /// belegen, die das Spiel braucht.
    /// </summary>
    void StayPassive() { }

    event Action<IControllerLink, ControllerState>? StateReceived;
    /// <summary>Wird genau einmal ausgelöst, wenn die Verbindung abbricht.</summary>
    event Action<IControllerLink>? Lost;

    /// <summary>Vibration setzen (großer/kleiner Motor 0–255, Stärke 0–1). Die Verbindung wiederholt sie selbst.</summary>
    void SetRumble(byte large, byte small, float strength);
    Task SetPlayerAsync(int playerIndex);
    /// <summary>HOME-LED-Helligkeit 0–15 (0 = aus), falls der Controller eine hat (Switch 1 Pro, Joy-Con R).</summary>
    Task SetHomeLightAsync(byte intensity) => Task.CompletedTask;
    /// <summary>Lichtleistenfarbe (DualShock 4, DualSense), die ein Spiel dem virtuellen Controller gesetzt hat.</summary>
    Task SetLightbarAsync(byte r, byte g, byte b) => Task.CompletedTask;
    /// <summary>Controller schlafen legen, bevor die Verbindung getrennt wird (falls das Protokoll es kann).</summary>
    Task SleepAsync() => Task.CompletedTask;
}

/// <summary>Misst die Berichtsrate (Berichte pro Sekunde, über ~1 s gemittelt).</summary>
internal sealed class RateMeter
{
    private long _windowStart = Environment.TickCount64;
    private int _count;
    private double _rate;

    public double Rate => Environment.TickCount64 - _windowStart > 3000 ? 0 : _rate;

    public void Tick()
    {
        long now = Environment.TickCount64;
        int n = Interlocked.Increment(ref _count);
        long elapsed = now - Volatile.Read(ref _windowStart);
        if (elapsed >= 1000)
        {
            _rate = n * 1000.0 / elapsed;
            Interlocked.Exchange(ref _count, 0);
            Volatile.Write(ref _windowStart, now);
        }
    }
}
