namespace Switch2Pro.Bridge;

/// <summary>
/// Wann ein neuer Controller im Kopplungsmodus gemeldet wird: einmal je Kopplungsversuch. Solange er sichtbar bleibt,
/// kommt keine zweite Meldung; war er eine Minute weg (SYNC später erneut gedrückt), wieder. Insgesamt höchstens eine
/// Meldung alle 30 s, damit ein Gerät mit wechselnder Adresse nicht mit Meldungen stört.
/// </summary>
internal sealed class NewControllerNotices
{
    private const long ForgetMs = 60_000, PauseMs = 30_000;

    private readonly Dictionary<ulong, long> _reported = [];
    private long? _last;

    public bool ShouldReport(ulong address, long now)
    {
        lock (_reported)
        {
            foreach (var old in _reported.Where(r => now - r.Value > ForgetMs).Select(r => r.Key).ToList())
                _reported.Remove(old);
            if (_reported.ContainsKey(address))
            {
                _reported[address] = now; // noch da
                return false;
            }
            if (_last is { } last && now - last < PauseMs)
                return false;
            _reported[address] = now;
            _last = now;
            return true;
        }
    }
}
