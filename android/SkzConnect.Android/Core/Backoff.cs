namespace SkzConnect.Android.Core;

/// <summary>
/// Wartezeit zwischen Wiederholversuchen: der erste sofort, danach verdoppelt bis <paramref name="maxMs"/>. Liegt der
/// letzte Versuch länger als <paramref name="resetMs"/> zurück, beginnt es von vorn. Ohne Android-Abhängigkeiten.
/// </summary>
internal sealed class Backoff(long firstMs, long maxMs, long resetMs)
{
    private long _last, _delay;

    /// <summary>Darf jetzt (TickCount64) ein Versuch laufen? true merkt ihn zugleich vor.</summary>
    public bool TryBegin(long now)
    {
        if (_delay != 0 && now - _last >= resetMs)
            _delay = 0;
        if (_delay != 0 && now - _last < _delay)
            return false;
        _last = now;
        _delay = _delay == 0 ? firstMs : Math.Min(maxMs, _delay * 2);
        return true;
    }
}
