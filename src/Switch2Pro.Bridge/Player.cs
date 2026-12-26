using Switch2Pro.Bridge.Links;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>
/// Ein Spieler = ein virtueller Controller in Windows. Gespeist von einem Controller oder von zwei
/// Joy-Con (links + rechts). Kümmert sich außerdem um den Mausmodus der Joy-Con 2, um Tastatur-Hotkeys,
/// den DSU-Server und um die Gesten zum Trennen/Zusammenfügen von Joy-Con (wie an der Switch).
/// Zwei Sperren: <see cref="_gate"/> schützt die Zuordnung (Links, Zustände), <see cref="_output"/> die
/// Ausgabe (virtueller Controller, Tasten, DSU) – so kann nach dem Freigeben nichts mehr gedrückt werden.
/// </summary>
internal sealed class Player : IDisposable
{
    private readonly Func<Settings> _settings;
    private readonly IPadFactory _factory;
    private readonly object _gate = new();
    private readonly object _output = new();
    private readonly List<IControllerLink> _links = [];
    private readonly Dictionary<IControllerLink, JoyConMouse> _mice = [];
    /// <summary>Letzter Zustand je Joy-Con nach dem Mausmodus (Maustasten entfernt).</summary>
    private readonly Dictionary<IControllerLink, ControllerState> _effective = [];
    /// <summary>Joy-Con, deren Trenn-Geste (quer + SL/SR) schon ausgelöst hat – bis SL/SR losgelassen wird.</summary>
    private readonly Dictionary<IControllerLink, long> _splitSince = [];
    /// <summary>Gerade gedrückte Tastatur-Tasten (Vereinigung aller aktiven Hotkeys).</summary>
    private readonly List<ushort> _heldKeys = [];
    private IVirtualPad? _pad;
    private bool _disposed;
    private bool _rumbling;
    private (byte Large, byte Small, float Strength) _lastRumble;
    /// <summary>Schon protokolliert, dass ein Spiel vibrieren wollte, die Vibration aber ausgeschaltet ist (Fehlersuche).</summary>
    private int _rumbleMutedLogged;
    private long _updates;
    private ulong? _mac;

    /// <summary>Spielernummer (0–7): bestimmt LEDs und DSU-Slot. Wird nur vom Manager vergeben (auch umgestellt).</summary>
    public int Index { get; private set; }

    /// <summary>Anzeigename: eigene Namen der Controller, sonst die Controller-Art (Paar: beide Namen, falls vergeben).</summary>
    public string DisplayName(Settings settings)
    {
        var links = Links;
        var names = links.Select(l => settings.NameFor(l.Address)).Where(n => n is not null).ToList();
        if (names.Count == 0)
        {
            if (links is [{ ProductName: { } product }])
                return product;
            if (links.Count == 2)
            {
                if (links.All(l => l.Kind is ControllerKind.JoyCon2Left or ControllerKind.JoyCon2Right))
                    return "Nintendo Switch 2 Joy-Con (L+R)";
                if (links.All(l => l.Kind is ControllerKind.JoyCon1Left or ControllerKind.JoyCon1Right))
                    return "Nintendo Switch Joy-Con (L+R)";
            }
            return Kind.DisplayName();
        }
        return links.Count == 2 && names.Count == 1 ? $"{names[0]} (Joy-Con-Paar)" : string.Join(" + ", names);
    }

    /// <summary>Kurzer Name für enge Stellen: ohne Hersteller und Zusatz in Klammern; eigene Namen bleiben, wie sie sind.</summary>
    public string ShortName(Settings settings)
    {
        string name = DisplayName(settings);
        if (Links.Any(l => settings.NameFor(l.Address) is not null))
            return name;
        foreach (string prefix in new[] { "Nintendo Switch", "Nintendo GameCube", "Nintendo Joy-Con", "Sony " })
            if (name.StartsWith(prefix, StringComparison.Ordinal))
                name = name[(name.IndexOf(' ') + 1)..];
        foreach (string suffix in new[] { " (Nintendo Switch Online)", " (Switch 2)" })
            if (name.EndsWith(suffix, StringComparison.Ordinal))
                name = name[..^suffix.Length];
        return name;
    }

    /// <summary>Immer kürzere Namen für die Kompaktansicht, der erste ist <see cref="ShortName"/>.</summary>
    public IReadOnlyList<string> CompactNames(Settings settings)
    {
        string name = ShortName(settings);
        if (Links.Any(l => settings.NameFor(l.Address) is not null))
            return [name];
        var names = new List<string> { name };
        if (name.EndsWith(" Controller", StringComparison.Ordinal))
            names.Add(name[..^" Controller".Length]);
        int joyCon = name.IndexOf("Joy-Con", StringComparison.Ordinal);
        if (joyCon > 0)
            names.Add(name[joyCon..]);
        if (name.EndsWith(" (L+R)", StringComparison.Ordinal))
            names.Add("Joy-Con");
        return names;
    }

    /// <summary>Spielernummer ändern (Manager): LEDs der Controller und DSU-Slot folgen.</summary>
    internal void MoveTo(int index)
    {
        if (index == Index)
            return;
        lock (_output)
        {
            // Zusammen unter der Sperre: ein Bericht dazwischen würde den alten Slot sonst wieder belegen.
            DsuServer.Instance?.Clear(Index);
            Index = index;
        }
        foreach (var link in Links)
            ShowNumber(link, index);
        Changed?.Invoke();
    }

    /// <summary>
    /// Letzten Stand noch einmal an den DSU-Server geben (Manager, nach dem Umsortieren): Beim Tauschen meldet der zweite
    /// Umzug den Slot des ersten kurz frei, und ein Controller, der nur Änderungen sendet, belegt ihn nicht von selbst neu.
    /// </summary>
    internal void PublishDsu()
    {
        lock (_output)
            if (!_disposed && _lastDsu is { } last)
                DsuServer.Instance?.Publish(Index, last.Mac, last.Gamepad, last.Input);
    }

    private (ulong Mac, GamepadState Gamepad, PadInput Input)? _lastDsu;

    /// <summary>
    /// Virtuellen Controller abbauen (Manager, beim Umsortieren): Windows vergibt die Xbox-Plätze in der Reihenfolge,
    /// in der die virtuellen Controller entstehen – zum Umsortieren erst alle abbauen, dann der Reihe nach neu anlegen.
    /// </summary>
    internal void ReleasePad()
    {
        IVirtualPad? pad;
        lock (_output)
        {
            StopRumble();
            pad = _pad;
            _pad = null;
        }
        if (pad is not null)
            DisposePad(pad);
    }

    /// <summary>Virtuellen Controller wieder anlegen (nach <see cref="ReleasePad"/>). Bei nativen
    /// Controllern (Xbox über XInput) gibt es nichts anzulegen – Windows sieht sie schon selbst.</summary>
    internal void RestorePad()
    {
        bool missing;
        if (WantsNoPad)
            return;
        lock (_output)
            missing = _pad is null && !_disposed;
        if (!missing)
            return;
        try
        {
            CreatePad(DesiredOutput(_settings()));
        }
        catch
        {
            RecoverPadSoon(); // sonst bliebe der Spieler verbunden, aber für Spiele unsichtbar
            throw;
        }
    }

    /// <summary>Art des virtuellen Controllers, die gerade angelegt ist.</summary>
    public OutputMode Output { get; private set; }

    /// <summary>
    /// Gewünschte Ausgabeart: eigene Einstellung eines seiner Controller (Paar: der erste mit eigener Einstellung),
    /// sonst die allgemeine. Native Controller (Xbox über XInput) haben keine virtuelle Ausgabe.
    /// </summary>
    public OutputMode DesiredOutput(Settings settings)
    {
        var links = Links;
        return WantsNoPad ? Output : DesiredOutput(settings, links);
    }

    private static OutputMode DesiredOutput(Settings settings, IEnumerable<IControllerLink> links) =>
        settings.ActiveOutput switch
        {
            ProfileOutput.Xbox360 => OutputMode.Xbox360,
            ProfileOutput.DualShock4 => OutputMode.DualShock4,
            _ => links.Select(l => settings.OutputFor(l.Address)).FirstOrDefault(m => m is not null) ?? settings.OutputMode,
        };

    /// <summary>Wird ausgelöst, wenn sich Akku, Ladezustand o. Ä. sichtbar ändert.</summary>
    public event Action? Changed;
    /// <summary>Ein Joy-Con soll aus dem Paar gelöst werden (quer gehalten und SL/SR gedrückt).</summary>
    public event Action<Player, IControllerLink>? SplitRequested;
    /// <summary>Ein einzelner Joy-Con möchte sich mit einem anderen verbinden (Schultertaste gedrückt).</summary>
    public event Action<Player>? PairRequested;

    /// <summary>Lässt der Manager Spielen bei dieser Verbindung das Original? (siehe <see cref="GameVisibility"/>)</summary>
    private readonly Func<IControllerLink, bool> _staysOriginal;

    /// <summary>Spiele sehen die Originale dieses Spielers – SKZ Connect verwaltet sie nur, ohne virtuellen Controller.</summary>
    public bool Original
    {
        get { lock (_gate) return _links.Count > 0 && _links.All(_staysOriginal); }
    }

    /// <summary>Braucht dieser Spieler keinen virtuellen Controller (Original oder Xbox über XInput)?</summary>
    private bool WantsNoPad
    {
        get { lock (_gate) return _links.Count > 0 && (_links.All(l => l.Native) || _links.All(_staysOriginal)); }
    }

    /// <summary>Virtuellen Controller anlegen oder abbauen, wenn sich geändert hat, ob einer gebraucht wird (Manager).</summary>
    internal void SyncPad()
    {
        if (WantsNoPad)
            ReleasePad();
        else
            RestorePad();
    }

    public Player(int index, IControllerLink first, Func<Settings> settings, IPadFactory factory, Func<IControllerLink, bool>? staysOriginal = null)
    {
        _staysOriginal = staysOriginal ?? (_ => false);
        Index = index;
        _settings = settings;
        _factory = factory;
        // Xbox über XInput ist in Spielen schon sichtbar – kein virtueller Controller, sonst doppelt.
        if (!first.Native && !_staysOriginal(first))
        {
            try
            {
                CreatePad(DesiredOutput(settings(), [first]));
            }
            catch (Exception e)
            {
                Log.Error($"Spieler {index + 1}: virtueller Controller nicht anlegbar – wird gleich erneut versucht", e);
            }
        }
        Add(first);
        if (PadMissing())
            RecoverPadSoon();
    }

    public IReadOnlyList<IControllerLink> Links
    {
        get { lock (_gate) return _links.ToList(); }
    }

    public ControllerKind Kind
    {
        get
        {
            lock (_gate)
                return _links.Count == 2 ? ControllerKind.JoyConPair : _links.FirstOrDefault()?.Kind ?? ControllerKind.Unknown;
        }
    }

    public bool IsEmpty
    {
        get { lock (_gate) return _links.Count == 0; }
    }

    public bool IsPair
    {
        get { lock (_gate) return _links.Count == 2; }
    }

    /// <summary>Ist ein Joy-Con dieses Spielers gerade im Mausmodus?</summary>
    public bool MouseActive(IControllerLink link)
    {
        lock (_gate)
            return _mice.TryGetValue(link, out var m) && m.Active;
    }

    /// <summary>Zustand eines Joy-Con, wie er ans Spiel geht (für die Anzeige).</summary>
    public ControllerState? EffectiveState(IControllerLink link)
    {
        lock (_gate)
            return _effective.TryGetValue(link, out var s) ? s : link.LastState;
    }

    /// <summary>Seit wann ein einzelner Joy-Con auf einen Partner wartet (Schultertaste gedrückt), sonst −1.</summary>
    public long PairRequestTicks { get; private set; } = -1;

    /// <summary>Ein einzelner Joy-Con, der noch einen Partner der anderen Seite aufnehmen kann.</summary>
    public bool CanPairWith(IControllerLink link)
    {
        lock (_gate)
        {
            return _links.Count == 1 && _links[0].Kind.IsJoyCon() && link.Kind.IsJoyCon()
                   && _links[0].Kind.IsLeftJoyCon() != link.Kind.IsLeftJoyCon();
        }
    }

    public void Add(IControllerLink link)
    {
        lock (_gate)
        {
            _links.Add(link);
            if (link.Kind is ControllerKind.JoyCon2Left or ControllerKind.JoyCon2Right)
                _mice[link] = new JoyConMouse(link.Kind.IsLeftJoyCon());
            _mac = null; // DSU-Adresse neu bestimmen
        }
        link.StateReceived += OnState;
        // Nativer Xbox-Controller: der XInput-Platz steht fest, kein virtueller Controller meldet ihn.
        if (link.NativeSlot is { } native)
            GameSlot = native;
        ShowNumber(link, LedIndex);
        Changed?.Invoke();
    }

    /// <summary>Spieler-LEDs setzen – am Original bestimmen das Steam und die Spiele.</summary>
    private void ShowNumber(IControllerLink link, int index)
    {
        if (!_staysOriginal(link))
            link.SetPlayerAsync(index).Forget($"{link.Id}: Spieler-LED");
    }

    public void Remove(IControllerLink link)
    {
        link.StateReceived -= OnState;
        link.SetRumble(0, 0, 0); // Vibration nicht an einen anderen Spieler „vererben“
        lock (_gate)
        {
            _links.Remove(link);
            _effective.Remove(link);
            _splitSince.Remove(link);
            if (_mice.Remove(link, out var mouse))
                mouse.Stop();
            _mac = null;
        }
        Changed?.Invoke();
    }

    /// <summary>
    /// Denselben Controller über eine andere Verbindung weiterführen (Bluetooth → Kabel). Der virtuelle Controller bleibt
    /// bestehen, das Spiel merkt nichts. false, wenn <paramref name="old"/> nicht (mehr) zu diesem Spieler gehört.
    /// </summary>
    public bool Replace(IControllerLink old, IControllerLink link)
    {
        lock (_gate)
        {
            int i = _links.IndexOf(old);
            if (i < 0 || _disposed)
                return false;
            old.StateReceived -= OnState;
            _links[i] = link;
            // Bis zum ersten Bericht über das Kabel gilt der letzte Stand (beim Paar sonst: gar keine Ausgabe).
            if (_effective.Remove(old, out var state))
                _effective[link] = state;
            _splitSince.Remove(old);
            if (_batteryWarned.Remove(old, out int warned))
                _batteryWarned[link] = warned;
            if (_mice.Remove(old, out var mouse))
            {
                mouse.Stop();
                _mice[link] = new JoyConMouse(link.Kind.IsLeftJoyCon());
            }
            _mac = null; // DSU-Adresse neu bestimmen
            link.StateReceived += OnState;
        }
        old.SetRumble(0, 0, 0);
        if (_rumbling)
            link.SetRumble(_lastRumble.Large, _lastRumble.Small, _lastRumble.Strength); // Spiele senden nur Änderungen
        ShowNumber(link, LedIndex);
        Changed?.Invoke();
        return true;
    }

    // ---------- Eingaben → virtueller Controller ----------

    private int _lastBatteryBucket = -1;
    private bool _lastCharging;

    /// <summary>Kalibrierung eines Controllers mit dem vom Benutzer gemessenen Gyro-Nullpunkt (falls vorhanden).</summary>
    public static DeviceCalibration CalibrationFor(IControllerLink link, Settings settings)
    {
        var cal = link.Calibration;
        if (settings.GyroCalibration.Count > 0)
            cal = cal with { Gyro = settings.GyroBiasFor(link.Address, cal.Gyro) };
        // Eigene Stick-Kalibrierung (geführt gemessen) statt der Werkswerte.
        if (settings.StickCalibrations.Count > 0)
        {
            if (settings.StickCalibrationFor(link.Address, left: true) is { } l)
                cal = cal with { Left = l };
            if (settings.StickCalibrationFor(link.Address, left: false) is { } r)
                cal = cal with { Right = r };
        }
        return cal;
    }

    /// <summary>
    /// Einheitliche Eingabe aus den letzten Zuständen (auch für die Anzeige): Paar zusammengefügt,
    /// einzelner Joy-Con quer oder – wenn so gewählt – hochkant.
    /// </summary>
    public static PadInput Combine(IReadOnlyList<IControllerLink> links, Func<IControllerLink, ControllerState?> stateOf, Settings settings)
    {
        if (links.Count == 2)
        {
            var left = links.First(l => l.Kind.IsLeftJoyCon());
            var right = links.First(l => !l.Kind.IsLeftJoyCon());
            return Mapping.Merge(stateOf(left)!, CalibrationFor(left, settings), stateOf(right)!, CalibrationFor(right, settings),
                settings.PairGyroSource);
        }
        var link = links[0];
        if (link.Kind.IsJoyCon() && settings.IsUprightJoyCon(link.Address))
        {
            // Hochkant: Tasten unter ihren echten Namen (wie eine Hälfte des Paars) – deshalb gilt die Belegung
            // „Joy-Con-Paar“; die Belegung des quer gehaltenen Joy-Con nutzt gedrehte Namen und passt hier nicht.
            return Mapping.Normalize(stateOf(link)!, CalibrationFor(link, settings), sideways: false) with { Kind = ControllerKind.JoyConPair };
        }
        return Mapping.Normalize(stateOf(link)!, CalibrationFor(link, settings));
    }

    /// <summary>Zeitpunkt der letzten echten Eingabe (Taste, Stick, Trigger, Bewegung, Maus) – für das Trennen bei Inaktivität.</summary>
    public long LastActivity { get; private set; } = Environment.TickCount64;

    /// <summary>Benutzt gerade jemand den Controller? Ruhig liegend (nur Sensorrauschen) zählt nicht.</summary>
    private static bool IsActive(PadInput p)
    {
        const short GyroActive = 330; // ≈ 20 °/s (2000 °/s ≙ 32767)
        return p.Buttons != ProButtons.None
               || MathF.Abs(p.LeftX) > 0.3f || MathF.Abs(p.LeftY) > 0.3f || MathF.Abs(p.RightX) > 0.3f || MathF.Abs(p.RightY) > 0.3f
               || p.LeftTrigger > 0.3f || p.RightTrigger > 0.3f
               || p.Touch is { Any: true }
               || p.Motion is { } m && (Math.Abs((int)m.GyroX) > GyroActive || Math.Abs((int)m.GyroY) > GyroActive || Math.Abs((int)m.GyroZ) > GyroActive);
    }

    private void OnState(IControllerLink source, ControllerState state)
    {
        var settings = _settings();
        PadInput input;
        ulong mac;
        bool motionFresh = true; // beim Paar nur bei Berichten des Joy-Con, der die Bewegungsdaten liefert
        lock (_gate)
        {
            // Ein Bericht, der beim Trennen/Zusammenfügen schon unterwegs war, gehört nicht mehr zu diesem Spieler.
            if (_disposed || !_links.Contains(source))
                return;
            if (_gyroSamples is { } samples && state.Motion is { } raw && samples.TryGetValue(source, out var list))
                list.Add(raw);
            // Mausmodus zuerst: die Maustasten gehen dann nicht ans Spiel.
            bool mouseMoved = false;
            if (_mice.TryGetValue(source, out var mouse))
            {
                var stick = source.Kind.IsLeftJoyCon() ? source.Calibration.Left : source.Calibration.Right;
                state = mouse.Process(state, settings, stick);
                mouseMoved = mouse.Moved;
            }
            _effective[source] = state;

            if (_links.Count == 2)
            {
                if (_links.Any(l => !_effective.ContainsKey(l)))
                    return;
                input = Combine(_links, l => _effective[l], settings);
                // Gyro-Maus nur im Takt des Joy-Con rechnen, von dem die Bewegungsdaten wirklich stammen
                // (der gewählte; fehlen dessen Daten, der andere – wie in Mapping.Merge).
                var chosen = _links.First(l => l.Kind.IsLeftJoyCon() == (settings.PairGyroSource == GyroSource.Left));
                var motionLink = _effective[chosen].Motion is not null ? chosen : _links.First(l => l != chosen);
                motionFresh = source == motionLink;
                CheckSplitGesture(source, state);
            }
            else
            {
                input = Combine(_links, _ => state, settings);
                CheckPairGesture(source, state);
            }
            mac = _mac ??= MacOf(_links);
            if (IsActive(input) || mouseMoved)
                LastActivity = Environment.TickCount64;
        }

        Emit(input, mac, motionFresh, state.Pointer, settings, repeats: ReportsOnlyChanges(source));

        CheckBattery(source, state);

        int bucket = input.BatteryPercent / 5;
        if (bucket != _lastBatteryBucket || input.Charging != _lastCharging)
        {
            _lastBatteryBucket = bucket;
            _lastCharging = input.Charging;
            Changed?.Invoke();
        }
    }

    // ---------- Takt für Controller, die nur Änderungen melden ----------

    /// <summary>Abstand, in dem der letzte Stand wiederholt wird (Windows rundet auf seinen Zeitgebertakt, meist ~16 ms).</summary>
    private const int RepeatMs = 10;
    /// <summary>Letzte Eingabe eines Controllers, der nur Änderungen meldet. Zugriff unter <see cref="_output"/>.</summary>
    private (PadInput Input, ulong Mac)? _repeat;
    private System.Threading.Timer? _repeatTimer;

    /// <summary>
    /// Meldet der Controller nur Änderungen? Makros, Dauerfeuer, Flick-Stick und Desktop-Modus rechnen mit der Zeit und
    /// brauchen dann einen eigenen Takt – sonst bliebe z. B. eine Makrotaste gedrückt, bis sich am Controller etwas tut.
    /// </summary>
    private static bool ReportsOnlyChanges(IControllerLink link) =>
        link is XInputLink or WiredPadLink or GamepadHidLink || link.Kind is ControllerKind.WiiRemote or ControllerKind.WiiUPro;

    /// <summary>Ist etwas gedrückt oder ausgelenkt? In Ruhe gibt es (außer für laufende Makros) nichts zu wiederholen.</summary>
    private static bool IsHeld(PadInput p) =>
        p.Buttons != ProButtons.None
        || MathF.Abs(p.LeftX) > 0.1f || MathF.Abs(p.LeftY) > 0.1f || MathF.Abs(p.RightX) > 0.1f || MathF.Abs(p.RightY) > 0.1f
        || p.LeftTrigger > 0.05f || p.RightTrigger > 0.05f;

    /// <summary>Nächste Wiederholung einplanen, solange etwas läuft oder gehalten wird. Aufruf unter <see cref="_output"/>.</summary>
    private void ScheduleRepeat(PadInput input, ulong mac)
    {
        _repeat = (input, mac);
        if (!_macros.Active && !_flick.Active && !_turbo.Pending && !IsHeld(input))
            return;
        _repeatTimer ??= new System.Threading.Timer(_ => Repeat());
        _repeatTimer.Change(RepeatMs, Timeout.Infinite);
    }

    private void Repeat()
    {
        try
        {
            (PadInput Input, ulong Mac)? last;
            lock (_output)
                last = _disposed ? null : _repeat;
            // Keine neuen Messwerte: Bewegung und Zeiger nicht noch einmal ausgeben.
            if (last is { } r)
                Emit(r.Input, r.Mac, motionFresh: false, pointer: null, _settings(), repeats: true, repeatOf: r.Input);
        }
        catch (Exception e) // Timer-Thread: nie unbehandelt enden lassen
        {
            Log.Error($"Spieler {Index + 1}: Eingabe wiederholen", e);
        }
    }

    /// <summary>Eingabe auswerten und ausgeben: virtueller Controller, Tasten, Maus, DSU.</summary>
    /// <param name="repeats">Der Controller meldet nur Änderungen – den Stand im eigenen Takt wiederholen.</param>
    /// <param name="repeatOf">Wiederholung dieser Eingabe; kam inzwischen eine neue, entfällt sie.</param>
    private void Emit(PadInput input, ulong mac, bool motionFresh, (float X, float Y)? pointer, Settings settings, bool repeats,
        PadInput? repeatOf = null)
    {
        // Touchpad als Maus: Finger und Klick gehören dann der Maus, nicht dem Spiel.
        TouchState? mouseTouch = settings.TouchpadMouse ? input.Touch : null;
        bool touchClick = mouseTouch is not null && input.Has(ProButtons.Capture);
        if (mouseTouch is not null)
            input = input with { Touch = null, Buttons = input.Buttons & ~ProButtons.Capture };
        var output = Mapping.Evaluate(input, settings, turbo: _turbo);
        var gamepad = output.Gamepad;
        lock (_output)
        {
            if (_disposed || repeatOf is not null && !ReferenceEquals(_repeat?.Input, repeatOf))
                return;
            if (++_updates == 1)
                Log.Info($"Spieler {Index + 1}: erste Eingabe am virtuellen Controller ({Kind.DisplayName()})");
            var keys = output.Keys;
            gamepad = _macros.Apply(gamepad, output.Macros, Environment.TickCount64, keys);
            // Desktop-Modus (falls eingeschaltet und kein Spiel im Vordergrund): der Controller steuert Maus und
            // Tastatur; das Spiel bekommt Neutralstellung, Belegungen und Sonderaktionen ruhen.
            bool desktop = false;
            if (DesktopControl.IsAvailable(settings))
            {
                _desktop ??= new DesktopControl(message => Warning?.Invoke(message));
                desktop = _desktop.Process(gamepad, settings);
                _desktopUsed = true;
            }
            else if (_desktopUsed)
            {
                _desktop?.Leave();
                _desktopUsed = false;
            }
            if (desktop)
            {
                gamepad = default;
                keys = [];
                input = input with { Touch = null };
            }
            UpdateSpecials(desktop ? SpecialAction.None : output.Specials, motionFresh && !desktop ? input.Motion : null, settings);
            if (settings.WiiPointerMouse && pointer is { } target)
                MovePointer(target);
            MoveTouchpad(mouseTouch, touchClick);
            // Gyro als rechter Stick: immer, beim Zielen (linker Trigger) oder per Taste (halten/ein-aus).
            bool gyroStick = settings.GyroStickNow == GyroStickMode.Always
                             || settings.GyroStickNow == GyroStickMode.WhileAiming && gamepad.LeftTrigger > 40
                             || output.Specials.HasFlag(SpecialAction.GyroStick) || _gyroStickToggled;
            if (gyroStick != GyroStickActive)
            {
                GyroStickActive = gyroStick;
                ThreadPool.QueueUserWorkItem(_ => Changed?.Invoke());
            }
            // Flick-Stick: der rechte Stick dreht per Maus; ans Spiel geht dann nur noch der Gyro-Anteil.
            if (settings.FlickStick && !desktop)
            {
                Flick(input.RightX, input.RightY, settings);
                gamepad = gamepad with { RightX = 0, RightY = 0 };
            }
            else if (_lastFlickTicks != 0)
            {
                _flick.Reset();
                _lastFlickTicks = 0;
            }
            bool gyroPaused = output.Specials.HasFlag(SpecialAction.GyroPause); // „Ratchet“: Gyro aus, solange gehalten
            if (gyroStick && !gyroPaused && input.Motion is { } motion)
            {
                var (gx, gy) = Mapping.GyroToStick(motion, settings, gamepad.RightX, gamepad.RightY);
                gamepad = gamepad with { RightX = gx, RightY = gy };
            }
            UpdatePad(gamepad, input);
            UpdateHotkeys(keys);
            _lastDsu = (mac, gamepad, input);
            DsuServer.Instance?.Publish(Index, mac, gamepad, input);
            // Vibration abgeschaltet, während ein Spiel vibrieren lässt: sofort stoppen.
            if (_rumbling && !settings.RumbleEnabled)
                StopRumble();
            if (repeats)
                ScheduleRepeat(input, mac);
        }
    }

    // ---------- Akku-Warnung ----------

    /// <summary>Warnstufen in Prozent: einmal bei 15 %, noch einmal bei 5 %.</summary>
    private static readonly int[] BatteryWarnLevels = [15, 5];
    /// <summary>Je Controller die zuletzt gemeldete Warnstufe (100 = noch keine).</summary>
    private readonly Dictionary<IControllerLink, int> _batteryWarned = [];

    /// <summary>Hinweis, z. B. „Akku fast leer“ (zum Anzeigen als Einblendung).</summary>
    public event Action<string>? Warning;

    private void CheckBattery(IControllerLink source, ControllerState state)
    {
        int percent = state.BatteryPercent;
        if (percent < 0)
            return;
        string? message = null;
        lock (_gate)
        {
            int warned = _batteryWarned.GetValueOrDefault(source, 100);
            // Beim Laden oder deutlich höherem Stand wieder scharf schalten (Hysterese gegen Schwanken der Messung).
            if (state.Charging || percent >= 25)
            {
                _batteryWarned[source] = 100;
                return;
            }
            foreach (int level in BatteryWarnLevels)
            {
                if (percent <= level && warned > level)
                {
                    _batteryWarned[source] = level;
                    message = $"Spieler {Index + 1}: Akku {source.Kind.DisplayName()} fast leer ({percent} %) – bitte aufladen";
                }
            }
        }
        if (message is not null)
        {
            Log.Info(message);
            Warning?.Invoke(message);
        }
    }

    /// <summary>Bluetooth-Adresse des (ersten) Controllers als Zahl, für den DSU-Server.</summary>
    private static ulong MacOf(IReadOnlyList<IControllerLink> links)
    {
        var text = links.FirstOrDefault()?.Address?.Replace(":", "");
        return text is { Length: 12 } && ulong.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out ulong mac) ? mac : 0;
    }

    /// <summary>
    /// Joy-Con aus dem Paar lösen – nur, wenn er quer gehalten wird und SL oder SR gedrückt wird (so hält man einen
    /// einzelnen Joy-Con). Im Paar trennt kein Tastendruck: SL + SR werden beim Anstecken und Halten leicht
    /// versehentlich gedrückt, und der Joy-Con liefe dann einzeln mit gedrehter Belegung. Bewusst trennen geht über das
    /// Fenster.
    /// </summary>
    private void CheckSplitGesture(IControllerLink source, ControllerState state)
    {
        var rail = source.Kind.IsLeftJoyCon() ? ProButtons.SLLeft | ProButtons.SRLeft : ProButtons.SLRight | ProButtons.SRRight;
        if ((state.Buttons & rail) == 0)
        {
            _splitSince.Remove(source);
            return;
        }
        if (_splitSince.ContainsKey(source) || state.Motion is not { } a || !IsHeldSideways(a))
            return;
        _splitSince[source] = long.MinValue; // nur einmal auslösen, bis die Taste losgelassen wird
        Log.Info($"{source.Id}: quer gehalten und SL/SR gedrückt – als einzelner Joy-Con");
        ThreadPool.QueueUserWorkItem(_ => SplitRequested?.Invoke(this, source));
    }

    /// <summary>
    /// Quer gehalten: Die Schwerkraft wirkt überwiegend entlang der Geräteachse X (quer zur Schiene, 4096 ≙ 1 g) –
    /// wie beim Stehen auf der Schiene (Mausmodus), nur in der Hand etwas gekippt, daher großzügiger.
    /// </summary>
    private static bool IsHeldSideways(Motion a)
    {
        int x = Math.Abs((int)a.AccelX), y = Math.Abs((int)a.AccelY), z = Math.Abs((int)a.AccelZ);
        return x > 2500 && x > y + y / 2 && x > z + z / 2;
    }

    /// <summary>Wie an der Switch: L am linken und R am rechten einzelnen Joy-Con gleichzeitig = Paar.</summary>
    private void CheckPairGesture(IControllerLink source, ControllerState state)
    {
        if (!source.Kind.IsJoyCon())
            return;
        var shoulder = source.Kind.IsLeftJoyCon() ? ProButtons.L : ProButtons.R;
        if (state.Has(shoulder))
        {
            if (PairRequestTicks < 0)
            {
                PairRequestTicks = Environment.TickCount64;
                ThreadPool.QueueUserWorkItem(_ => PairRequested?.Invoke(this));
            }
        }
        else
        {
            PairRequestTicks = -1;
        }
    }

    // ---------- Sonderaktionen: Maustasten, Gyro-Maus ----------

    private SpecialAction _heldSpecials;
    private bool _gyroMouseToggled;
    private long _lastGyroTicks;
    private readonly SmoothMouse _gyroMouse = new();

    /// <summary>Ist die Gyro-Maus gerade aktiv (gehalten oder eingeschaltet)?</summary>
    public bool GyroMouseActive { get; private set; }

    private bool _gyroStickToggled;
    /// <summary>Desktop-Modus dieses Spielers (entsteht erst, wenn er gebraucht wird).</summary>
    private DesktopControl? _desktop;
    private bool _desktopUsed;

    /// <summary>Steuert der Gyro gerade den rechten Stick?</summary>
    public bool GyroStickActive { get; private set; }

    // ---------- Makros ----------

    /// <summary>Druckzeiten für Turbo (beginnt bei jedem Drücken mit „an“).</summary>
    private readonly TurboClock _turbo = new();
    /// <summary>Laufende Makros. Zugriff unter <see cref="_output"/>.</summary>
    private readonly MacroPlayer _macros = new();

    /// <summary>Maustasten nach Flanken drücken/lösen, Gyro-Maus bewegen. Aufruf unter <see cref="_output"/>.</summary>
    private void UpdateSpecials(SpecialAction wanted, Motion? motion, Settings settings)
    {
        foreach (var (flag, button) in new[]
                 {
                     (SpecialAction.MouseLeft, WindowsInput.MouseButton.Left),
                     (SpecialAction.MouseRight, WindowsInput.MouseButton.Right),
                     (SpecialAction.MouseMiddle, WindowsInput.MouseButton.Middle),
                 })
        {
            bool down = wanted.HasFlag(flag), before = _heldSpecials.HasFlag(flag);
            if (down != before)
                WindowsInput.MouseButtonState(button, down);
        }
        if (wanted.HasFlag(SpecialAction.GyroMouseToggle) && !_heldSpecials.HasFlag(SpecialAction.GyroMouseToggle))
            _gyroMouseToggled = !_gyroMouseToggled;
        if (wanted.HasFlag(SpecialAction.GyroStickToggle) && !_heldSpecials.HasFlag(SpecialAction.GyroStickToggle))
            _gyroStickToggled = !_gyroStickToggled;
        _heldSpecials = wanted;

        bool active = wanted.HasFlag(SpecialAction.GyroMouse) || _gyroMouseToggled;
        if (active != GyroMouseActive)
        {
            GyroMouseActive = active;
            _lastGyroTicks = 0;
            if (!active)
                _gyroMouse.Reset();
            ThreadPool.QueueUserWorkItem(_ => Changed?.Invoke());
        }
        if (!active || motion is not { } m)
            return;
        if (wanted.HasFlag(SpecialAction.GyroPause))
        {
            _lastGyroTicks = 0; // „Ratchet“: angehalten – beim Loslassen ohne Sprung weiter
            return;
        }

        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_lastGyroTicks != 0)
        {
            double dt = Math.Min(0.05, System.Diagnostics.Stopwatch.GetElapsedTime(_lastGyroTicks, now).TotalSeconds);
            // Gierachse (Drehen nach links/rechts) = GyroZ, Nickachse (kippen) = GyroX; 2000 °/s ≙ 32767.
            const float DegPerRaw = 2000f / 32767f;
            float yaw = m.GyroZ * DegPerRaw, pitch = m.GyroX * DegPerRaw;
            // Kleines Rauschen unterdrücken (weicher Übergang statt harter Schwelle).
            static float Soft(float v) => MathF.Abs(v) < 1.5f ? v * MathF.Abs(v) / 1.5f : v;
            float speed = settings.GyroMouseSpeedFor(Kind) * Mapping.GyroAccelFactor(MathF.Sqrt(yaw * yaw + pitch * pitch), settings);
            float dx = -Soft(yaw) * (float)dt * speed;
            float dy = -Soft(pitch) * (float)dt * speed;
            _gyroMouse.Add(settings.MouseInvertX ? -dx : dx, settings.MouseInvertY ? -dy : dy);
        }
        _lastGyroTicks = now;
    }

    // ---------- Flick-Stick ----------

    private readonly FlickStick _flick = new();
    private long _lastFlickTicks;
    private float _flickRest;

    /// <summary>
    /// Flick-Stick rechnen und als waagerechte Mausbewegung ausgeben (Drehwinkel × Counts je 360°). Direkt statt über
    /// <see cref="SmoothMouse"/>: der Flick ist schon über <see cref="Settings.FlickTime"/> verteilt, jede weitere
    /// Glättung wäre Verzögerung. Aufruf unter <see cref="_output"/>.
    /// </summary>
    private void Flick(float x, float y, Settings settings)
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        float dt = _lastFlickTicks == 0 ? 0f : (float)Math.Min(0.1, System.Diagnostics.Stopwatch.GetElapsedTime(_lastFlickTicks, now).TotalSeconds);
        _lastFlickTicks = now;
        float degrees = _flick.Update(x, y, dt, settings.FlickTime);
        if (degrees == 0f)
            return;
        float counts = degrees * settings.FlickCountsPer360 / 360f + _flickRest;
        int move = (int)counts;
        _flickRest = counts - move;
        if (move != 0)
            WindowsInput.MoveMouse(move, 0);
    }

    // ---------- Rückkanal vom Spiel: Spieler-LED, Lichtleiste ----------

    /// <summary>Xbox-Platz (0–3), den Windows dem virtuellen Controller gegeben hat; null = unbekannt bzw. DualShock 4.</summary>
    public int? GameSlot { get; private set; }

    /// <summary>Lichtleistenfarbe, die ein Spiel dem virtuellen DualShock 4 gesetzt hat; null = keine.</summary>
    public (byte R, byte G, byte B)? Lightbar { get; private set; }

    /// <summary>Spieler-LED: mit „Spieler-LED vom Spiel“ der Xbox-Platz von Windows, sonst die eigene Spielernummer.</summary>
    private int LedIndex => _settings().GameLeds && GameSlot is { } slot ? slot : Index;

    private void OnGameSlot(int slot)
    {
        if (slot is < 0 or > 3 || slot == GameSlot)
            return;
        GameSlot = slot;
        if (_settings().GameLeds)
            foreach (var link in Links)
                link.SetPlayerAsync(slot).Forget($"{link.Id}: Spieler-LED vom Spiel");
        ThreadPool.QueueUserWorkItem(_ => Changed?.Invoke());
    }

    private void OnLightbar(byte r, byte g, byte b)
    {
        if (Lightbar == (r, g, b))
            return;
        Lightbar = (r, g, b);
        if (_settings().GameLeds)
        {
            // HOME-LED (Switch 1 Pro, Joy-Con R) mit der Helligkeit der Lichtleiste – nur bei geänderter Stufe senden.
            byte level = (byte)(Math.Max(r, Math.Max(g, b)) / 17);
            if (level != _homeLevel)
            {
                _homeLevel = level;
                foreach (var link in Links)
                    link.SetHomeLightAsync(level).Forget($"{link.Id}: HOME-LED");
            }
            // Sony-Controller: die Lichtleiste direkt übernehmen (DualShock 4, DualSense).
            foreach (var link in Links.Where(l => l.Kind.IsPlayStation()))
                link.SetLightbarAsync(r, g, b).Forget($"{link.Id}: Lichtleiste vom Spiel");
        }
        ThreadPool.QueueUserWorkItem(_ => Changed?.Invoke());
    }

    private int _homeLevel = -1;

    private (float X, float Y)? _pointer;

    /// <summary>
    /// Wii-Zeiger → Mauszeiger (absolut auf dem Hauptbildschirm). Geglättet gegen das Zittern der IR-Punkte; der
    /// mittlere Bereich des Kamerabilds wird auf den ganzen Bildschirm gestreckt, damit man nicht weit zielen muss.
    /// Aufruf unter <see cref="_output"/>.
    /// </summary>
    private void MovePointer((float X, float Y) target)
    {
        const float Smoothing = 0.35f, Stretch = 1.5f;
        var (x, y) = _pointer is { } p ? (p.X + (target.X - p.X) * Smoothing, p.Y + (target.Y - p.Y) * Smoothing) : target;
        _pointer = (x, y);
        WindowsInput.MoveMouseAbsolute(0.5f + (x - 0.5f) * Stretch, 0.5f + (y - 0.5f) * Stretch);
    }

    private readonly TouchpadMouse _touchpad = new();
    private readonly SmoothMouse _touchpadMouse = new();
    private bool _touchpadUsed, _touchpadLeft, _touchpadRight;
    private float _touchpadWheel, _touchpadTilt;

    /// <summary>
    /// Touchpad eines PlayStation-Controllers als Maus (<see cref="TouchpadMouse"/>); null = aus oder keine Daten.
    /// Aufruf unter <see cref="_output"/>.
    /// </summary>
    private void MoveTouchpad(TouchState? touch, bool click)
    {
        if (touch is not { } t)
        {
            if (!_touchpadUsed)
                return;
            _touchpadUsed = false;
            _touchpad.Reset();
            _touchpadMouse.Reset();
            _touchpadWheel = _touchpadTilt = 0;
            Press(false, false);
            return;
        }
        _touchpadUsed = true;
        var step = _touchpad.Update(t, click);
        Press(step.Left, step.Right);
        if (step.MoveX != 0 || step.MoveY != 0)
            _touchpadMouse.Add(step.MoveX, step.MoveY);
        // Ein Touchpad-Schritt ≙ 1/120 Raste; Reste unter 1 kommen beim nächsten Bericht dazu.
        _touchpadWheel += step.ScrollY;
        _touchpadTilt += step.ScrollX;
        int wheel = (int)_touchpadWheel, tilt = (int)_touchpadTilt;
        _touchpadWheel -= wheel;
        _touchpadTilt -= tilt;
        WindowsInput.Wheel(wheel);
        WindowsInput.HorizontalWheel(tilt);

        void Press(bool left, bool right)
        {
            if (left != _touchpadLeft)
                WindowsInput.MouseButtonState(WindowsInput.MouseButton.Left, _touchpadLeft = left);
            if (right != _touchpadRight)
                WindowsInput.MouseButtonState(WindowsInput.MouseButton.Right, _touchpadRight = right);
        }
    }

    /// <summary>Gehaltene Maustasten lösen (beim Freigeben). Aufruf unter <see cref="_output"/>.</summary>
    private void ReleaseSpecials()
    {
        UpdateSpecials(SpecialAction.None, null, _settings());
        MoveTouchpad(null, click: false);
        _gyroMouseToggled = false;
        _gyroStickToggled = false;
        _macros.Clear();
        GyroMouseActive = false;
        _gyroMouse.Reset();
    }

    // ---------- Gyro kalibrieren ----------

    private Dictionary<IControllerLink, List<Motion>>? _gyroSamples;

    /// <summary>
    /// Misst den Gyro-Nullpunkt jedes Controllers dieses Spielers (Controller muss ruhig liegen).
    /// Ergebnis: Adresse → Nullpunkt; null, wenn der Controller bewegt wurde oder keine Daten lieferte.
    /// </summary>
    public async Task<Dictionary<string, GyroBias>?> CalibrateGyroAsync(TimeSpan duration)
    {
        lock (_gate)
        {
            if (_gyroSamples is not null)
                return null; // läuft schon (z. B. aus einem zweiten Fenster gestartet)
            _gyroSamples = _links.ToDictionary(l => l, _ => new List<Motion>());
        }
        await Task.Delay(duration);
        Dictionary<IControllerLink, List<Motion>> samples;
        lock (_gate)
        {
            samples = _gyroSamples!;
            _gyroSamples = null;
        }

        var result = new Dictionary<string, GyroBias>(StringComparer.OrdinalIgnoreCase);
        foreach (var (link, list) in samples)
        {
            if (link.Address is null || list.Count < 20)
                return null;
            // Bewegt? Abweichung vom Mittelwert darf ~3 °/s (≈ 50 Rohwerte) nicht übersteigen.
            float mx = (float)list.Average(m => m.GyroX), my = (float)list.Average(m => m.GyroY), mz = (float)list.Average(m => m.GyroZ);
            float spread = list.Max(m => Math.Max(Math.Abs(m.GyroX - mx), Math.Max(Math.Abs(m.GyroY - my), Math.Abs(m.GyroZ - mz))));
            if (spread > 50)
            {
                Log.Info($"{link.Id}: Gyro-Kalibrierung verworfen – Controller bewegt (Abweichung {spread:F0})");
                return null;
            }
            result[link.Address] = new GyroBias(mx, my, mz);
            Log.Info($"{link.Id}: Gyro-Nullpunkt gemessen ({mx:F1}, {my:F1}, {mz:F1}) aus {list.Count} Werten, " +
                     $"Werk ({link.Calibration.Gyro.X:F1}, {link.Calibration.Gyro.Y:F1}, {link.Calibration.Gyro.Z:F1})");
        }
        return result.Count > 0 ? result : null;
    }

    // ---------- Tastatur-Hotkeys ----------

    private static bool IsModifier(ushort vk) => vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C or >= 0xA0 and <= 0xA5;

    /// <summary>
    /// Gewünschte Kombinationen umsetzen. Gedrückt wird die Vereinigung aller Tasten: eine Zusatztaste (z. B. Strg),
    /// die zwei Kombinationen gemeinsam haben, bleibt gedrückt, bis keine sie mehr braucht. Aufruf unter <see cref="_output"/>.
    /// </summary>
    private void UpdateHotkeys(HashSet<string> combos)
    {
        var wanted = new List<ushort>();
        foreach (var combo in combos)
        {
            if (WindowsInput.ParseCombo(combo) is not { } keys)
                continue;
            foreach (var k in keys)
                if (!wanted.Contains(k))
                    wanted.Add(k);
        }
        // Erst lösen (normale Tasten vor Zusatztasten), dann drücken (Zusatztasten zuerst).
        var release = _heldKeys.Where(k => !wanted.Contains(k)).OrderBy(IsModifier).ToList();
        var press = wanted.Where(k => !_heldKeys.Contains(k)).OrderByDescending(IsModifier).ToList();
        if (release.Count > 0)
        {
            WindowsInput.Combo(release, down: false);
            _heldKeys.RemoveAll(release.Contains);
        }
        if (press.Count > 0)
        {
            WindowsInput.Combo(press, down: true);
            _heldKeys.AddRange(press);
        }
    }

    // ---------- virtueller Controller ----------

    /// <summary>So lange dürfen Ausgaben scheitern, bevor der virtuelle Controller ersetzt wird (kurze Aussetzer nicht).</summary>
    private const int PadFailMs = 1000;
    /// <summary>Wartezeiten vor dem Neuanlegen; danach bleibt es bei der letzten.</summary>
    private static readonly int[] PadRetryMs = [1000, 3000, 10_000, 30_000];
    /// <summary>Hält ein neuer virtueller Controller so lange, beginnen die Wartezeiten wieder von vorn.</summary>
    private const int PadStableMs = 60_000;
    /// <summary>Beginn der laufenden Fehlerfolge, −1 = keine. Zugriff unter <see cref="_output"/>.</summary>
    private long _padFailingSince = -1;
    private long _padCreated;
    private int _padRetries, _padRecovering;

    /// <summary>
    /// Stand an den virtuellen Controller geben. Scheitert das dauerhaft (ViGEmBus neu installiert o. Ä.), einmal
    /// protokollieren – nicht bei jedem Bericht – und ihn neu anlegen. Aufruf unter <see cref="_output"/>.
    /// </summary>
    private void UpdatePad(GamepadState gamepad, PadInput input)
    {
        if (_pad is not { } pad)
            return;
        try
        {
            pad.Update(gamepad, input);
            _padFailingSince = -1;
        }
        catch (Exception e)
        {
            long now = Environment.TickCount64;
            if (_padFailingSince < 0)
            {
                _padFailingSince = now;
                Log.Error($"Spieler {Index + 1}: virtueller Controller", e);
            }
            else if (now - _padFailingSince >= PadFailMs)
            {
                _padFailingSince = -1;
                if (now - _padCreated > PadStableMs)
                    _padRetries = 0;
                StopRumble();
                _pad = null;
                Task.Run(() => DisposePad(pad)).Forget($"Spieler {Index + 1}: virtuellen Controller entfernen");
                RecoverPadSoon();
            }
        }
    }

    /// <summary>Fehlenden virtuellen Controller im Hintergrund neu anlegen, mit wachsender Wartezeit, bis es klappt.</summary>
    private void RecoverPadSoon()
    {
        if (Interlocked.Exchange(ref _padRecovering, 1) == 1)
            return;
        Task.Run(async () =>
        {
            try
            {
                bool warned = false;
                while (PadMissing())
                {
                    await Task.Delay(PadRetryMs[Math.Min(_padRetries++, PadRetryMs.Length - 1)]);
                    if (!PadMissing())
                        return;
                    try
                    {
                        CreatePad(DesiredOutput(_settings()));
                        Log.Info($"Spieler {Index + 1}: virtueller Controller neu angelegt");
                    }
                    catch (Exception e)
                    {
                        Log.Warn($"Spieler {Index + 1}: virtueller Controller nicht anlegbar ({Log.Reason(e)}) – wird weiter versucht");
                        if (!warned)
                            Warning?.Invoke(PadFailedText);
                        warned = true;
                    }
                }
            }
            finally
            {
                Volatile.Write(ref _padRecovering, 0);
                if (PadMissing())
                    RecoverPadSoon(); // genau beim Beenden wieder ausgefallen
            }
        }).Forget($"Spieler {Index + 1}: virtuellen Controller neu anlegen");
    }

    internal const string PadFailedText =
        "Der virtuelle Controller ließ sich nicht anlegen. Spiele sehen den Controller noch nicht – SKZ Connect versucht es weiter.";

    private bool PadMissing()
    {
        if (WantsNoPad)
            return false;
        lock (_output)
            return _pad is null && !_disposed;
    }

    private void CreatePad(OutputMode mode)
    {
        var pad = _factory.Create(mode);
        // Vor dem Anmelden zurücksetzen: Ein schon bekannter Platz wird beim Anmelden sofort nachgeliefert.
        GameSlot = null;
        Lightbar = null;
        pad.Rumble += OnGameRumble;
        pad.PlayerIndexAssigned += OnGameSlot;
        pad.Lightbar += OnLightbar;
        IVirtualPad? old;
        lock (_output)
        {
            if (_disposed)
            {
                old = pad; // inzwischen freigegeben: neuen Controller gleich wieder entfernen
            }
            else
            {
                old = _pad;
                _pad = pad;
                Output = mode;
                _padFailingSince = -1;
                _padCreated = Environment.TickCount64;
            }
            if (old is not null)
                StopRumble(); // altes Pad weg – dessen Vibration darf nicht weiterlaufen
        }
        if (old is not null)
            DisposePad(old);
    }

    private void DisposePad(IVirtualPad pad)
    {
        pad.Rumble -= OnGameRumble;
        pad.PlayerIndexAssigned -= OnGameSlot;
        pad.Lightbar -= OnLightbar;
        pad.Dispose();
    }


    private void OnGameRumble(byte large, byte small)
    {
        var settings = _settings();
        float strength = settings.RumbleEnabled ? settings.RumbleStrengthFor(Kind) : 0f;
        if (strength <= 0f)
        {
            if ((large | small) != 0 && Interlocked.Exchange(ref _rumbleMutedLogged, 1) == 0)
                Log.Info($"Spieler {Index + 1}: Vibrationswunsch vom Spiel, aber Vibration ist in den Einstellungen aus");
            large = small = 0;
        }
        _lastRumble = (large, small, strength);
        _rumbling = (large | small) != 0;
        foreach (var link in Links)
            link.SetRumble(large, small, strength);
    }

    private void StopRumble()
    {
        _rumbling = false;
        foreach (var link in Links)
            link.SetRumble(0, 0, 0);
    }

    /// <summary>Hat mindestens ein Controller dieses Spielers Vibration?</summary>
    public bool CanRumble => Links.Any(l => l.HasRumble);

    /// <summary>Hat mindestens ein Controller dieses Spielers Bewegungssensoren?</summary>
    public bool HasMotion => Links.Any(l => l.HasMotion);

    /// <summary>Controller zur Erkennung kurz vibrieren lassen („Welcher ist Spieler 2?“).</summary>
    public async Task IdentifyAsync()
    {
        foreach (var link in Links)
            link.SetRumble(180, 180, 1f);
        await Task.Delay(400);
        if (!_rumbling)
            foreach (var link in Links)
                link.SetRumble(0, 0, 0);
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
                return;
            _disposed = true;
            foreach (var mouse in _mice.Values)
                mouse.Stop();
        }
        foreach (var link in Links)
            link.StateReceived -= OnState;
        IVirtualPad? pad;
        lock (_output)
        {
            UpdateHotkeys([]);          // keine Taste darf gedrückt bleiben
            ReleaseSpecials();          // auch keine Maustaste
            _desktop?.Leave();          // Desktop-Modus: Maustasten und Pfeiltasten loslassen
            StopRumble();
            DsuServer.Instance?.Clear(Index);
            _repeatTimer?.Dispose();
            pad = _pad;
            _pad = null;
        }
        if (pad is not null)
            DisposePad(pad);
    }
}
