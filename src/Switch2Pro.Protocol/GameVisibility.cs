namespace Switch2Pro.Protocol;

/// <summary>Was Spiele von einem Controller sehen, den Windows oder Steam auch selbst kennt.</summary>
public enum GameView
{
    /// <summary>Den virtuellen Controller; das Original wird versteckt.</summary>
    Virtual,
    /// <summary>Das Original, wenn Steam es selbst richtig unterstützt und nichts den virtuellen Controller braucht.</summary>
    Automatic,
    /// <summary>Immer das Original: kein virtueller Controller, nichts versteckt. SKZ Connect verwaltet nur.</summary>
    Original,
}

/// <summary>Was Spiele sehen, solange ein bestimmtes Profil gilt.</summary>
public enum ProfileOutput
{
    Original,
    Xbox360,
    DualShock4,
}

/// <summary>Warum ein Controller im Original bleibt oder virtuell wird (für die Anzeige).</summary>
public enum GameViewReason
{
    /// <summary>Ausdrücklich so eingestellt (allgemein, für den Controller oder im Profil).</summary>
    Chosen,
    /// <summary>Steam unterstützt ihn selbst.</summary>
    SteamSupports,
    /// <summary>Weder Windows noch Steam können ihn auf diesem Weg verwenden (Switch 2 über Bluetooth, Wii).</summary>
    NotSupported,
    /// <summary>Switch-2-Controller am Kabel: SKZ Connect belegt ihn, und über Bluetooth braucht er ohnehin den virtuellen.</summary>
    Switch2Cable,
    /// <summary>Steam ist nicht installiert – Spiele sähen ihn ohne virtuellen Controller meist gar nicht.</summary>
    NoSteam,
    /// <summary>Eigene Belegung oder eigene Werte wirken nur über den virtuellen Controller.</summary>
    OwnSettings,
}

public readonly record struct GameViewDecision(bool Original, GameViewReason Reason);

/// <summary>
/// Entscheidet je Controller, ob Spiele das Original oder den virtuellen Controller sehen. Grundsatz: Was Windows oder
/// Steam selbst richtig unterstützen, muss SKZ Connect nicht nachbilden. Xbox-Controller über XInput sind hier nicht
/// gemeint – die sieht jedes Spiel von selbst (siehe <see cref="Settings.XboxRemap"/>).
/// </summary>
public static class GameVisibility
{
    /// <summary>Kann das Original überhaupt für Spiele stehen bleiben?</summary>
    /// <param name="lowEnergy">Über Bluetooth LE verbunden: Windows stellt ihn dann gar nicht als Gamepad bereit.</param>
    public static bool CanStayOriginal(ControllerKind kind, bool lowEnergy) =>
        !lowEnergy && !kind.IsXbox() && kind is not (ControllerKind.Unknown or ControllerKind.WiiRemote or ControllerKind.WiiUPro);

    public static bool IsSwitch2(ControllerKind kind) =>
        kind is ControllerKind.Pro2 or ControllerKind.JoyCon2Left or ControllerKind.JoyCon2Right or ControllerKind.GameCube2;

    public static GameViewDecision Decide(Settings s, ControllerKind kind, string? address, bool lowEnergy, bool steamInstalled)
    {
        if (!CanStayOriginal(kind, lowEnergy))
            return new(false, GameViewReason.NotSupported);
        if (s.ActiveOutput is { } output)
            return new(output == ProfileOutput.Original, GameViewReason.Chosen);
        // Eine eigene Ausgabeart („Xbox 360“ nur für diesen Controller) ist die Wahl des virtuellen Controllers.
        var view = s.ViewFor(address) ?? (s.OutputFor(address) is not null ? GameView.Virtual : s.GamesSee);
        if (view != GameView.Automatic)
            return new(view == GameView.Original, GameViewReason.Chosen);
        if (IsSwitch2(kind))
            return new(false, GameViewReason.Switch2Cable);
        if (!steamInstalled)
            return new(false, GameViewReason.NoSteam);
        return NeedsVirtual(s, kind, address) ? new(false, GameViewReason.OwnSettings) : new(true, GameViewReason.SteamSupports);
    }

    /// <summary>
    /// Hat der Benutzer etwas eingestellt, das nur über den virtuellen Controller im Spiel ankommt? Belegungen und Werte
    /// aller Profile zählen, nicht nur des gerade geltenden – sonst wechselte der Controller mitten im Spielstart.
    /// </summary>
    public static bool NeedsVirtual(Settings s, ControllerKind kind, string? address)
    {
        if (address is not null && (s.StickCalibrationFor(address, left: true) ?? s.StickCalibrationFor(address, left: false)) is not null)
            return true;
        bool motion = !kind.IsClassic() && kind != ControllerKind.Gamepad;
        if (s.FlickStick || motion && s.GyroStick != GyroStickMode.Off)
            return true;
        if (HasOwnRemap(s, kind))
            return true;
        // Ein Joy-Con kann einzeln oder im Paar gelten; beide Seiten entscheiden gemeinsam.
        ControllerKind[] kinds = kind is ControllerKind.JoyCon1Left or ControllerKind.JoyCon1Right
            ? [ControllerKind.JoyCon1Left, ControllerKind.JoyCon1Right, ControllerKind.JoyConPair]
            : [kind];
        foreach (var k in kinds)
        {
            if (Differs(s.Deadzones.TryGetValue(k, out float d) ? d : null, s.StickDeadzone)
                || s.Tuning.GetValueOrDefault(k) is { } t && (Differs(t.StickCurve, s.StickCurve)
                    || Differs(t.TriggerDeadzone, s.TriggerDeadzone) || Differs(t.TriggerFullAt, s.TriggerFullAt)))
                return true;
            if (HasOwnMapping(s, k, s.Profiles) || HasOwnMapping(s, k, s.ShiftProfiles)
                || s.NamedProfiles.Any(p => HasOwnMapping(s, k, p.Buttons) || HasOwnMapping(s, k, p.ShiftButtons)))
                return true;
        }
        return s.NamedProfiles.Any(p => p.Values is { } v && v.NeedsVirtual(motion));
    }

    /// <summary>Weicht der eigene Wert vom allgemeinen ab? Ein gleicher ändert im Spiel nichts.</summary>
    private static bool Differs(float? own, float general) => own is { } v && MathF.Abs(v - general) > 0.001f;

    private static bool HasOwnMapping(Settings s, ControllerKind kind, Dictionary<ControllerKind, Dictionary<ProButtons, string>> maps) =>
        maps.TryGetValue(kind, out var map)
        && map.Any(e => ChangesGame(ButtonAction.Parse(e.Value), ButtonAction.Gamepad(Mapping.DefaultTarget(e.Key, s.Layout, kind))));

    /// <summary>
    /// Kommt die Belegung nur über den virtuellen Controller im Spiel an? Tastaturkürzel, Maus und Gyro-Maus wirken auch
    /// neben dem Original – auf Tasten, mit denen Spiele ohnehin nichts anfangen (C, GL, GR, Capture).
    /// </summary>
    private static bool ChangesGame(ButtonAction action, ButtonAction standard)
    {
        if (action == standard)
            return false;
        if (standard.Target is not (ExtraButtonTarget.None or ExtraButtonTarget.Touchpad))
            return true;
        return action.Presses is { } p
            ? ReachesGame(p.Short) || ReachesGame(p.Long) || ReachesGame(p.Double)
            : ReachesGame(action);
    }

    private static bool ReachesGame(ButtonAction action) =>
        action.Target != ExtraButtonTarget.None || action.IsMacro || (action.Special & (SpecialAction.GyroStick | SpecialAction.GyroStickToggle)) != 0;

    /// <summary>Alte freie Umbelegung (<see cref="Settings.Remap"/>) auf ein anderes Ziel als üblich?</summary>
    private static bool HasOwnRemap(Settings s, ControllerKind kind) =>
        ControllerButtons.For(kind).Any(b => s.Remap.TryGetValue(b, out var target) && target != ExtraButtonTarget.None
            && target != Mapping.DefaultTarget(b, s.Layout, kind));
}
