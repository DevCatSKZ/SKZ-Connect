namespace Switch2Pro.Bridge;

/// <summary>Eine Taste (virtueller Tastencode) oder Maustaste (<see cref="WindowsInput.MouseButton"/>).</summary>
internal readonly record struct HeldInput(bool Mouse, ushort Code);

/// <summary>
/// Merkt sich gedrückte Tasten und Maustasten. Nimmt Windows ein Loslassen nicht an (UAC-Abfrage, Sperrbildschirm: dort
/// gehört die Eingabe einem anderen Desktop), wird es wiederholt, bis es ankommt – sonst bliebe die Taste danach hängen.
/// </summary>
/// <param name="send">Ereignisse der Reihe nach senden; liefert, wie viele Windows angenommen hat.</param>
internal sealed class HeldInputs(Func<IReadOnlyList<(HeldInput Input, bool Down)>, int> send)
{
    private const int RetryMs = 250;

    private readonly object _gate = new();
    private readonly List<HeldInput> _held = [], _stuck = [];
    private System.Threading.Timer? _timer;

    public void Set(IReadOnlyList<HeldInput> inputs, bool down)
    {
        if (inputs.Count == 0)
            return;
        lock (_gate)
        {
            int sent = send(inputs.Select(i => (i, down)).ToList());
            for (int i = 0; i < inputs.Count; i++)
            {
                var input = inputs[i];
                if (i < sent)
                {
                    _stuck.Remove(input);
                    if (!down)
                        _held.Remove(input);
                    else if (!_held.Contains(input))
                        _held.Add(input);
                }
                else if (!down && _held.Contains(input) && !_stuck.Contains(input))
                {
                    _stuck.Add(input);
                }
            }
            if (_stuck.Count > 0)
                (_timer ??= new System.Threading.Timer(_ => Retry())).Change(RetryMs, Timeout.Infinite);
        }
    }

    /// <summary>Nicht angenommenes Loslassen erneut senden; true, wenn nichts mehr hängt.</summary>
    internal bool Retry()
    {
        lock (_gate)
        {
            if (_stuck.Count > 0)
                Set([.. _stuck], down: false);
            return _stuck.Count == 0;
        }
    }

    /// <summary>Alles loslassen, zuletzt Gedrücktes zuerst (Programmende, Absturz). Wartet nicht lange auf andere Threads.</summary>
    public void ReleaseAll()
    {
        if (!Monitor.TryEnter(_gate, 200))
            return;
        try
        {
            Set([.. Enumerable.Reverse(_held)], down: false);
        }
        finally
        {
            Monitor.Exit(_gate);
        }
    }
}
