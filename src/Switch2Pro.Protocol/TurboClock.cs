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
