namespace SkzConnect.Android.Profiles;

/// <summary>Auswahl der App im Vordergrund – ohne Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).</summary>
public static partial class GameProfileWatcher
{
    private const long MinWindowMs = 15_000, MaxWindowMs = 6 * 3_600_000;

    /// <summary>
    /// Wie weit zurück nach fortgesetzten Apps gesucht wird: seit der letzten Abfrage (<paramref name="last"/>, 0 = noch keine)
    /// mit etwas Überlappung, mindestens 15 s, höchstens 6 h. Ein schon laufendes Spiel meldet sich nicht erneut – startet
    /// der Dienst erst danach (Kachel), fände ein festes kurzes Fenster es nie.
    /// </summary>
    internal static long WindowMs(long now, long last) =>
        last <= 0 || now < last ? MaxWindowMs : Math.Clamp(now - last + 10_000, MinWindowMs, MaxWindowMs);

    /// <summary>
    /// Zuletzt fortgesetzte App aus den ActivityResumed-Ereignissen – ohne SKZ Connect selbst (<paramref name="own"/>) und
    /// ohne Startbildschirme: Wer kurz in SKZ Connect oder auf den Startbildschirm wechselt, behält sein Profil.
    /// </summary>
    internal static string? Pick(IEnumerable<(long Time, string Package)> resumed, string own, IReadOnlySet<string> launchers)
    {
        string? foreground = null;
        long best = long.MinValue;
        foreach (var (time, package) in resumed)
        {
            if (time < best || package == own || launchers.Contains(package))
                continue;
            best = time;
            foreground = package;
        }
        return foreground;
    }
}
