namespace Switch2Pro.Protocol;

/// <summary>
/// Merkt sich je Taste, seit wann sie gedrückt ist, damit Turbo bei jedem Drücken mit „an“ beginnt. Liefe der Takt nur
/// nach der Uhr, fiele ein kurzes Antippen oft ganz in eine „aus“-Hälfte und ginge verloren. Eine Instanz je Spieler
/// (für <see cref="Mapping.Evaluate"/>); threadsicher, weil die Joy-Con eines Paars aus zwei Threads melden.
/// </summary>
public sealed class TurboClock
{
    private readonly object _gate = new();
    private readonly Dictionary<ProButtons, long> _pressedAt = [];
    private ProButtons _held;
    private readonly PressTracker _presses = new();

    /// <summary>
    /// Wartet eine Taste noch auf „lang“ oder „doppelt“ oder läuft eine nachgeholte Aktion? Dann muss
    /// <see cref="Mapping.Evaluate"/> auch ohne neuen Bericht wieder aufgerufen werden.
    /// </summary>
    public bool Pending
    {
        get { lock (_gate) return _presses.Active; }
    }

    /// <summary>
    /// Kurz, lang, doppelt: Aktion der Taste jetzt. false = Taste hat nur eine Aktion (<paramref name="action"/> unverändert).
    /// </summary>
    internal bool Resolve(ProButtons button, bool pressed, ref ButtonAction? action, long nowMs)
    {
        lock (_gate)
        {
            if (!_presses.Knows(button))
            {
                if (!pressed || action?.Presses is not { } presses)
                    return false;
                _presses.Begin(button, presses, nowMs);
            }
            action = _presses.Update(button, pressed, nowMs);
            return true;
        }
    }

    /// <summary>Gerade gehaltene Tasten melden (bei jedem Bericht).</summary>
    internal void Update(ProButtons buttons, long nowMs)
    {
        lock (_gate)
        {
            uint pressed = (uint)(buttons & ~_held);
            _held = buttons;
            for (; pressed != 0; pressed &= pressed - 1)
                _pressedAt[(ProButtons)(pressed & (~pressed + 1))] = nowMs;
        }
    }

    /// <summary>Beginn des letzten Drückens (0 = noch nie).</summary>
    internal long PressedAt(ProButtons button)
    {
        lock (_gate)
            return _pressedAt.GetValueOrDefault(button);
    }

    /// <summary>
    /// Dauerfeuer nach dieser Zeit gerade „an“? Abwechselnd an/aus, beginnend mit „an“ (Halbperiode = 1000 / (2 × Rate) ms).
    /// In double rechnen: float (24 Bit) wird bei Tagen Laufzeit zu ungenau, der Takt bliebe stehen.
    /// </summary>
    internal static bool IsOn(long elapsedMs, float rate) => (long)(Math.Max(0, elapsedMs) * (double)rate * 2 / 1000) % 2 == 0;
}
