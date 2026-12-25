namespace SkzConnect.Linux.Output;

/// <summary>
/// Hochgeladene FF_RUMBLE-Effekte und welcher davon gerade läuft. Bei uinput beendet der Kernel einen Effekt nicht nach
/// seiner Dauer (replay.length) – beim echten Xbox-Controller macht das ff-memless. Programme, die sich darauf verlassen
/// und kein Stopp schicken, ließen den Controller sonst endlos vibrieren. Rückgabe jeweils: neue Motorwerte (0…255) oder
/// null = nichts ändern. Nicht threadsicher.
/// </summary>
internal sealed class RumbleEffects
{
    private readonly Dictionary<short, (byte Large, byte Small, ushort LengthMs)> _effects = [];
    private short? _playing;
    private long? _endsAt;

    /// <summary>Effekt anlegen oder ändern; läuft er gerade, gelten Stärke und Dauer ab jetzt neu.</summary>
    public (byte Large, byte Small)? Upload(short id, ushort strong, ushort weak, ushort lengthMs, long now)
    {
        _effects[id] = ((byte)(strong >> 8), (byte)(weak >> 8), lengthMs);
        return _playing == id ? Play(id, 1, now) : null;
    }

    /// <summary>Löschen hält die Vibration an.</summary>
    public (byte Large, byte Small)? Erase(short id)
    {
        _effects.Remove(id);
        return Stop();
    }

    /// <summary>EV_FF: <paramref name="count"/> Wiederholungen abspielen, 0 = anhalten. Dauer 0 = bis zum Anhalten.</summary>
    public (byte Large, byte Small)? Play(short id, int count, long now)
    {
        if (!_effects.TryGetValue(id, out var e))
            return null;
        if (count == 0)
            return Stop();
        _playing = id;
        _endsAt = e.LengthMs == 0 ? null : now + (long)e.LengthMs * Math.Max(count, 1);
        return (e.Large, e.Small);
    }

    /// <summary>Anhalten, wenn die Dauer des laufenden Effekts um ist.</summary>
    public (byte Large, byte Small)? Expire(long now) => _endsAt is { } end && now >= end ? Stop() : null;

    /// <summary>Wie lange darf der Leser höchstens warten, ohne das Ende eines Effekts zu verpassen?</summary>
    public int WaitMs(long now, int max) => _endsAt is { } end ? (int)Math.Clamp(end - now, 0, max) : max;

    private (byte Large, byte Small)? Stop()
    {
        _playing = null;
        _endsAt = null;
        return (0, 0);
    }
}
