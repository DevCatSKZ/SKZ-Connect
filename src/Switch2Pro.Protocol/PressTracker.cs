namespace Switch2Pro.Protocol;

/// <summary>
/// Bis zu drei Aktionen auf einer Taste: kurz drücken, lang drücken, doppelt tippen. „Lang“ und „Doppelt“ sind freiwillig
/// (<see cref="ButtonAction.Nothing"/> = nicht belegt), eine von beiden ist aber immer gesetzt.
/// </summary>
public sealed record PressActions(ButtonAction Short, ButtonAction Long, ButtonAction Double)
{
    /// <summary>So lange (ms) gehalten gilt als „lang gedrückt“.</summary>
    public const int LongMs = 400;
    /// <summary>So lange (ms) nach dem Loslassen wird auf das zweite Tippen gewartet.</summary>
    public const int DoubleMs = 250;
    /// <summary>So lange (ms) bleibt eine nachgeholte kurze Aktion gedrückt – ein Spiel muss sie sehen können.</summary>
    public const int PulseMs = 60;

    private const string ShortKey = "Short=", LongKey = "|Long=", DoubleKey = "|Double=";

    public override string ToString() =>
        ShortKey + Short + (Long == ButtonAction.Nothing ? "" : LongKey + Long) + (Double == ButtonAction.Nothing ? "" : DoubleKey + Double);

    /// <summary>
    /// „Short=A|Long=Key:Esc|Double=Guide“ lesen; null, wenn weder „lang“ noch „doppelt“ gültig belegt ist. Getrennt wird
    /// nur an den festen Kennwörtern – Tastennamen dürfen „|“ und „=“ enthalten.
    /// </summary>
    internal static PressActions? Parse(string text)
    {
        if (!text.StartsWith(ShortKey, StringComparison.OrdinalIgnoreCase))
            return null;
        int twice = text.LastIndexOf(DoubleKey, StringComparison.OrdinalIgnoreCase);
        string? second = twice < 0 ? null : text[(twice + DoubleKey.Length)..];
        if (twice >= 0)
            text = text[..twice];
        int hold = text.LastIndexOf(LongKey, StringComparison.OrdinalIgnoreCase);
        string? held = hold < 0 ? null : text[(hold + LongKey.Length)..];
        if (hold >= 0)
            text = text[..hold];
        var actions = new PressActions(Part(text[ShortKey.Length..]), Part(held), Part(second));
        return actions.Long == ButtonAction.Nothing && actions.Double == ButtonAction.Nothing ? null : actions;
    }

    /// <summary>Shift schaltet beim Halten sofort um und verträgt keine Wartezeit; Schachteln ergibt keinen Sinn.</summary>
    private static ButtonAction Part(string? text)
    {
        var action = ButtonAction.Parse(text);
        return action.Presses is not null || action.Special.HasFlag(SpecialAction.Shift) ? ButtonAction.Nothing : action;
    }
}

/// <summary>
/// Erkennt je Taste kurz, lang und doppelt. Entschieden wird so früh wie möglich: „lang“ beim Erreichen der Haltezeit
/// (dann gehalten bis zum Loslassen), „doppelt“ beim zweiten Drücken (ebenfalls gehalten), „kurz“ beim Loslassen – ist
/// „doppelt“ belegt, erst nach der Wartezeit. Ohne „lang“ wird eine gehaltene Taste zur gehaltenen kurzen Aktion.
/// Nicht threadsicher; der Aufrufer (<see cref="TurboClock"/>) sperrt.
/// </summary>
internal sealed class PressTracker
{
    private enum Phase { Down, Waiting, Held, Pulse }

    private sealed class State(PressActions actions, long now)
    {
        public readonly PressActions Actions = actions;
        public Phase Phase = Phase.Down;
        public long Since = now;
        public ButtonAction Active;
    }

    private readonly Dictionary<ProButtons, State> _states = [];

    /// <summary>Läuft gerade eine Entscheidung oder eine nachgeholte Aktion?</summary>
    public bool Active => _states.Count > 0;

    public bool Knows(ProButtons button) => _states.ContainsKey(button);

    /// <summary>Neu gedrückte Taste mit mehreren Aktionen. Die Belegung gilt bis zum Ende, auch wenn das Profil wechselt.</summary>
    public void Begin(ProButtons button, PressActions actions, long now) => _states.TryAdd(button, new State(actions, now));

    /// <summary>Aktion, die für diese Taste jetzt gilt; null = (noch) keine.</summary>
    public ButtonAction? Update(ProButtons button, bool pressed, long now)
    {
        if (!_states.TryGetValue(button, out var s))
            return null;
        bool twice = s.Actions.Double != ButtonAction.Nothing;
        switch (s.Phase)
        {
            case Phase.Down when pressed && now - s.Since >= PressActions.LongMs:
                return Hold(s, s.Actions.Long == ButtonAction.Nothing ? s.Actions.Short : s.Actions.Long);
            case Phase.Down when !pressed && now - s.Since >= PressActions.LongMs && s.Actions.Long != ButtonAction.Nothing:
                return Pulse(s, s.Actions.Long, now); // zwischen zwei Berichten schon losgelassen
            case Phase.Down when !pressed && twice:
                s.Phase = Phase.Waiting;
                s.Since = now;
                return null;
            case Phase.Down when !pressed:
                return Pulse(s, s.Actions.Short, now);
            case Phase.Waiting when now - s.Since >= PressActions.DoubleMs:
                // Zu spät: Das erste Tippen war „kurz“. Drückt der Benutzer gerade wieder, beginnt danach ein neues.
                return Pulse(s, s.Actions.Short, now);
            case Phase.Waiting when pressed:
                return Hold(s, s.Actions.Double);
            case Phase.Held when pressed:
                return s.Active;
            case Phase.Pulse when now - s.Since < PressActions.PulseMs:
                return s.Active;
            case Phase.Held:
                _states.Remove(button);
                return null;
            case Phase.Pulse:
                _states.Remove(button);
                if (pressed)
                    _states[button] = new State(s.Actions, now);
                return null;
            default:
                return null;
        }
    }

    private static ButtonAction Hold(State s, ButtonAction action)
    {
        s.Phase = Phase.Held;
        return s.Active = action;
    }

    private static ButtonAction Pulse(State s, ButtonAction action, long now)
    {
        s.Phase = Phase.Pulse;
        s.Since = now;
        return s.Active = action;
    }
}
