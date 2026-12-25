namespace SkzConnect.Android.Output;

/// <summary>
/// Root-Freigabe – ohne Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests). Ob <c>su</c> erlaubt ist,
/// lässt sich nur durch einen Aufruf feststellen, und der kann einen Dialog zeigen. Deshalb wird eine erteilte Freigabe
/// gemerkt und nur dann im Hintergrund erneut geprüft; nach einer Ablehnung fragt erst der Assistent wieder.
/// </summary>
/// <param name="load">Gemerkte Freigabe lesen.</param>
/// <param name="save">Freigabe (true) bzw. Ablehnung (false) merken.</param>
/// <param name="runId">Führt <c>su -c id</c> aus und liefert die Ausgabe; wirft, wenn es kein <c>su</c> gibt.</param>
internal sealed class RootGrant(Func<bool> load, Action<bool> save, Func<string> runId)
{
    private volatile bool _granted;

    public bool Granted => _granted;

    /// <summary>Freigabe anfragen und das Ergebnis merken.</summary>
    public bool Request()
    {
        try
        {
            _granted = runId().Contains("uid=0");
        }
        catch
        {
            _granted = false; // nicht als Ablehnung merken – su war womöglich nur noch nicht bereit
            throw;
        }
        save(_granted);
        return _granted;
    }

    /// <summary>Früher erteilte Freigabe nach einem Neustart übernehmen; ohne gemerkte Freigabe kein su-Aufruf.</summary>
    public bool Restore() => _granted || (load() && Request());
}
