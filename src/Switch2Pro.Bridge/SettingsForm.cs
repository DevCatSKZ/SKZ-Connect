using System.ComponentModel;
using System.Drawing;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>
/// Hauptfenster im Stil der Windows-11-Einstellungen: links die Navigation, rechts Seiten aus Einstellungszeilen.
/// Seite „Controller“ zeigt die verbundenen Controller (mit eigenen Einstellungen je Controller), die übrigen Seiten
/// die allgemeinen Werte. Alle Änderungen gelten sofort.
/// </summary>
internal sealed class SettingsForm : UiForm
{
    private readonly Settings _settings;
    private readonly Action<bool> _changed; // true = Ausgabeart geändert
    private readonly ControllerManager? _manager;
    private readonly Action? _wiiPairing;
    /// <summary>Öffnet das Fenster „Kopplungsdaten“ (Switch-SD-Karte, anderer PC).</summary>
    private readonly Action? _pairingData;
    private readonly MappingContext _mapping;
    private readonly ControllerOverview _overview;
    private readonly System.Windows.Forms.Timer _liveTimer = new() { Interval = 16 }; // ~60 Bilder/s: Anzeige ohne spürbare Verzögerung
    private readonly ToolTip _tips = Theme.CreateToolTip();
    private bool _loading;

    // ---------- Seiten und Navigation ----------
    public const int PageControllers = 0, PageMapping = 1, PageSticks = 2, PageGyro = 3, PageJoyCon = 4, PageGeneral = 5, PageGames = 6;
    private readonly List<(NavItem Nav, Control Page, List<NavSubItem> Subs)> _pages = [];
    private readonly Panel _host = new() { Dock = DockStyle.Fill };
    private int _page = -1;

    // ---------- Allgemein ----------
    private readonly ComboBox _output = Combo(260, "Xbox-360-Controller (empfohlen)", "PlayStation DualShock 4");
    private readonly Segmented _layout = new("Xbox", "Nintendo");
    private readonly ToggleSwitch _hideOriginals = new();
    private readonly ToggleSwitch _autoReconnect = new();
    private readonly ToggleSwitch _autoPair = new();
    private readonly ToggleSwitch _connectFeedback = new();
    private readonly ToggleSwitch _connectOverlay = new();
    private readonly ToggleSwitch _desktopMode = new();
    private readonly Slider _desktopSpeed = Bar(25, 300, v => $"{v} %", step: 5);
    private readonly ToggleSwitch _widget = new();
    private readonly ToggleSwitch _widgetOnTop = new();
    private readonly ToggleSwitch _widgetCompact = new();
    private readonly Slider _widgetOpacity = Bar(40, 100, v => $"{v} %", step: 5);
    private readonly ComboBox _notifyMode = Combo(240, "SKZ Connect (empfohlen)", "Windows", "SKZ Connect und Windows", "Keine");
    private readonly ComboBox _inactivity = Combo(160);
    private static readonly int[] InactivityChoices = [0, 5, 10, 15, 30, 60];
    private readonly List<int> _inactivityValues = [];
    private readonly ToggleSwitch _autostart = new();
    private readonly ComboBox _themeMode = Combo(200, "Dunkel", "Hell", "Wie Windows");
    private readonly ToggleSwitch _transparency = new();
    private readonly SchemePicker _scheme = new();
    private readonly ComboBox _language = Combo(220, "Automatisch (wie Windows)", "Deutsch", "English", "Español",
        "Français", "Italiano", "Português", "Nederlands", "Polski", "Русский", "日本語", "中文 (简体)", "한국어");

    /// <summary>Sprachcodes passend zu den Einträgen der Sprachliste („auto“ = Automatisch, siehe <see cref="LanguageCode"/>).</summary>
    private static readonly string[] LanguageCodes =
        ["auto", "de", "en", "es", "fr", "it", "pt", "nl", "pl", "ru", "ja", "zh", "ko"];
    private readonly ToggleSwitch _dsu = new();
    private readonly ToggleSwitch _updates = new();
    private readonly ToggleSwitch _hidHideUpdates = new();

    // ---------- Sticks & Vibration ----------
    private readonly Slider _deadzone = Bar(0, 30, v => $"{v} %");
    private readonly Slider _stickCurve = Bar(50, 250, v => v == 100 ? "linear" : $"{v / 100f:0.00}", step: 5);
    private readonly Slider _triggerDeadzone = Bar(0, 50, v => $"{v} %");
    private readonly Slider _triggerFull = Bar(50, 100, v => $"{v} %");
    private readonly ToggleSwitch _rumble = new();
    private readonly Slider _rumbleStrength = Bar(0, 100, v => $"{v} %", step: 5);
    private readonly Slider _turboRate = Bar(2, 30, v => $"{v}/s");
    private readonly ComboBox _tuneKind = Combo(300);
    private readonly TuningEditor _tuning;

    // ---------- Gyro & Maus ----------
    private readonly ComboBox _gyroStickMode = Combo(330, "Aus (nur per Taste „Gyro-Stick“)", "Immer", "Beim Zielen (solange ZL / LT gedrückt)");
    private readonly Slider _gyroStickSpeed = Bar(40, 600, v => $"{v} °/s", step: 10);
    private readonly Slider _gyroStickMin = Bar(0, 40, v => $"{v} %");
    private readonly ToggleSwitch _gyroStickInvert = new();
    private readonly Slider _gyroMouseSpeed = Bar(2, 80, v => $"{v}");
    private readonly ToggleSwitch _invertX = new();
    private readonly ToggleSwitch _invertY = new();
    private readonly Slider _gyroAccel = Bar(100, 400, v => v <= 100 ? "aus" : $"{v / 100f:0.0#}×", step: 10);
    private readonly ToggleSwitch _flick = new();
    private readonly Slider _flickCounts = Bar(500, 20000, v => $"{v}", step: 100);
    private readonly Slider _flickTime = Bar(0, 300, v => $"{v} ms", step: 10);
    private readonly GlyphButton _flickTest = new("Testdrehung (360°)", Glyph.Rotate);
    private readonly ToggleSwitch _gameLeds = new();

    // ---------- Joy-Con, Wii & PlayStation ----------
    private readonly ToggleSwitch _combine = new();
    private readonly ComboBox _gyroSource = Combo(240, "Rechter Joy-Con (wie Switch)", "Linker Joy-Con");
    private readonly ToggleSwitch _mouse = new();
    private readonly Slider _mouseSpeed = Bar(1, 50, v => $"{v / 10f:0.0}×");
    private readonly ToggleSwitch _wiiPointer = new();
    private readonly ToggleSwitch _touchpadMouse = new();
    private readonly ToggleSwitch _xboxRemap = new();
    private readonly ToggleSwitch _otherGamepads = new();
    private readonly ToggleSwitch _switchCardHint = new();

    // ---------- Tastenbelegung ----------
    private readonly ComboBox _profileSelect = Combo(240);
    private readonly GlyphButton _profileNew = new("Neu", Glyph.Add);
    private readonly GlyphButton _profileMore = new("", Glyph.More) { Width = UiScale.Px(36) };
    private readonly ContextMenuStrip _profileMenu = new();
    private readonly TextBox _programs = new() { Width = UiScale.Px(300), PlaceholderText = "z. B. Cemu.exe, Ryujinx.exe" };
    private readonly GlyphButton _programAdd = new("Wählen …", Glyph.Folder);
    private readonly ComboBox _mapKind = Combo(300);
    private readonly Segmented _layer = new("Normal", "Shift-Ebene");
    private readonly MappingEditor _mapEditor;
    private readonly ComboBox _profileOutput = Combo(300, "Wie sonst", "Original", "Xbox 360", "DualShock 4");
    private readonly ComboBox _profileGyro = Combo(300, "Wie sonst", "Aus (nur per Taste „Gyro-Stick“)", "Immer", "Beim Zielen (solange ZL / LT gedrückt)");
    private readonly TuningEditor _profileValues;
    private readonly GameViewPage _games;
    private readonly List<ControllerKind> _mapKinds = [], _tuneKinds = [];

    public SettingsForm(Settings settings, Action<bool> changed, ControllerManager? manager, Action? wiiPairing = null, Action? pairingData = null)
    {
        _settings = settings;
        _changed = changed;
        _manager = manager;
        _wiiPairing = wiiPairing;
        _pairingData = pairingData;
        _mapping = new MappingContext(() => _settings, () => _changed(false), () => this);
        _overview = new ControllerOverview(manager, () => _settings, _mapping, OverviewSaved, page => SelectPage(page), wiiPairing);
        _mapEditor = new MappingEditor(_mapping, ControllerKind.Pro2);
        _tuning = new TuningEditor(() => _settings, () => _changed(false), ControllerKind.Pro2);
        _profileValues = new TuningEditor(_mapping);
        _games = new GameViewPage(manager, () => _settings, () => _changed(false));

        Text = "SKZ Connect";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(UiScale.Px(1280), UiScale.Px(880));
        MinimumSize = new Size(UiScale.Px(1060), UiScale.Px(660));
        Font = UiFonts.Body;
        AutoScaleDimensions = UiScale.Dimensions;
        AutoScaleMode = AutoScaleMode.None;

        Controls.Add(_host);
        Controls.Add(BuildNavigation());
        AddPage("Controller", Glyph.Gamepad, BuildOverviewPage());
        AddPage("Tastenbelegung", Glyph.Keyboard, BuildMappingPage());
        AddPage("Sticks & Vibration", Glyph.Stick, BuildSticksPage());
        AddPage("Gyro & Maus", Glyph.Rotate, BuildGyroPage());
        AddPage("Joy-Con, Wii & PlayStation", Glyph.Swap, BuildJoyConPage());
        AddPage("Allgemein", Glyph.Settings, BuildGeneralPage());
        AddPage("Was sehen Spiele?", Glyph.Eye, _games);

        WireEvents();
        RefreshControllerSubs();
        LoadValues();
        Theme.Apply(this);
        Tr.Apply(this);
        Tr.Apply(_profileMenu.Items);
        _mapping.Changed += OnMappingChanged;
        _liveTimer.Tick += (_, _) => Live();
        _liveTimer.Start();
        Shown += (_, _) => PrepareHiddenPages();
        ShowPage(Environment.GetCommandLineArgs().Contains("--settings") ? PageGeneral : PageControllers);
    }

    // ---------- Aufbau ----------

    private static ComboBox Combo(int width, params string[] items)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
        combo.Items.AddRange(items);
        return combo;
    }

    private static Slider Bar(int min, int max, Func<int, string> format, int step = 1) =>
        new() { Minimum = min, Maximum = max, Format = format, SmallChange = step, Width = UiScale.Px(300) };

    private readonly FlowLayoutPanel _navList = new()
    {
        FlowDirection = FlowDirection.TopDown, WrapContents = false, Dock = DockStyle.Fill, Padding = new Padding(UiScale.Px(10), UiScale.Px(6), UiScale.Px(10), 0),
    };

    private Control BuildNavigation()
    {
        var rail = new Panel { Dock = DockStyle.Left, Width = UiScale.Px(286), BackColor = Theme.Backdrop };
        var header = new Panel { Dock = DockStyle.Top, Height = UiScale.Px(62), BackColor = Theme.Backdrop };
        header.Controls.Add(new Wordmark { Location = new Point(UiScale.Px(22), UiScale.Px(14)), BackColor = Theme.Backdrop });
        var version = new Label
        {
            Dock = DockStyle.Bottom, Height = UiScale.Px(36), Padding = new Padding(UiScale.Px(22), 0, 0, UiScale.Px(10)), TextAlign = ContentAlignment.MiddleLeft,
            Text = $"Version {UpdateCheck.Label}", Tag = Theme.MutedTag, ForeColor = SystemColors.GrayText,
        };
        _navList.BackColor = Theme.Backdrop;
        rail.Controls.Add(_navList);
        rail.Controls.Add(version);
        rail.Controls.Add(header);
        return rail;
    }

    private void AddPage(string title, string glyph, Control page)
    {
        int index = _pages.Count;
        var nav = new NavItem(title, glyph, () => SelectPage(index)) { Width = UiScale.Px(258), BackColor = Theme.Backdrop };
        nav.ExpandToggled += () => ToggleSubs(index);
        _navList.Controls.Add(nav);
        var subs = new List<NavSubItem>();
        // Unterpunkte = die Gruppenüberschriften der Seite; die Controller-Seite bekommt stattdessen
        // dynamisch je einen Eintrag pro verbundenem Controller (RefreshControllerSubs).
        if (page is ScrollPage scroll)
            foreach (var heading in scroll.Content.Controls.OfType<Heading>().Where(h => !h.IsPage))
            {
                string section = heading.Text;
                var sub = new NavSubItem(section, () => SelectPage(index, section))
                    { Width = UiScale.Px(258), BackColor = Theme.Backdrop, Visible = false };
                _navList.Controls.Add(sub);
                subs.Add(sub);
            }
        nav.Expandable = subs.Count > 0 || index == PageControllers;
        page.Dock = DockStyle.Fill;
        page.Visible = false;
        _host.Controls.Add(page);
        _pages.Add((nav, page, subs));
    }

    /// <summary>Seite wählen – klappt ihre Unterpunkte auf. Mit <paramref name="section"/> (Unterpunkt) nur
    /// diese Gruppe zeigen, ohne die ganze Seite; Unterpunkt markieren, alle anderen abwählen.</summary>
    private void SelectPage(int page, string? section = null, Player? onlyPlayer = null)
    {
        if (_pages[page].Nav is { Expandable: true, Expanded: false })
            ToggleSubs(page);
        // Erst filtern, dann einblenden: sonst zeichnet die Seite einmal komplett und baut sich sichtbar um.
        if (_pages[page].Page is ScrollPage scroll)
            scroll.ShowOnly(section);
        if (page == PageControllers)
            _overview.ShowOnlyCard(onlyPlayer);
        ShowPage(page);
        foreach (var (_, _, subs) in _pages)
            foreach (var sub in subs)
                sub.Selected = false;
        foreach (var sub in _controllerSubs)
            sub.Selected = false;
        if (section is not null)
            if (_pages[page].Subs.FirstOrDefault(s => s.Text == section) is { } chosen)
                chosen.Selected = true;
    }

    /// <summary>Unterpunkte einer Seite auf- bzw. zuklappen.</summary>
    private void ToggleSubs(int page)
    {
        var nav = _pages[page].Nav;
        nav.Expanded = !nav.Expanded;
        _navList.SuspendLayout();
        foreach (var sub in _pages[page].Subs)
            sub.Visible = nav.Expanded;
        if (page == PageControllers)
            foreach (var sub in _controllerSubs)
                sub.Visible = nav.Expanded;
        _navList.ResumeLayout(true);
    }

    /// <summary>Unterpunkte der Controller-Seite: je verbundenem Controller ein Eintrag, der zu seiner Karte springt.</summary>
    private readonly List<NavSubItem> _controllerSubs = [];
    /// <summary>Spieler zu <see cref="_controllerSubs"/>, gleiche Reihenfolge.</summary>
    private List<Player> _controllerSubPlayers = [];
    private string _controllerSig = "\u0001";

    private void RefreshControllerSubs()
    {
        var players = _manager?.Players;
        string sig = players is null ? "?" : string.Join("\u001f", players.Select(p => $"{p.Index}:{p.DisplayName(_settings)}"));
        // Auch die Spieler selbst vergleichen: Zwei gleichnamige Controller ergeben nach dem Tausch dieselbe Signatur.
        if (sig == _controllerSig && _controllerSubPlayers.SequenceEqual(players ?? []))
            return;
        _controllerSig = sig;
        int selected = _controllerSubs.FindIndex(s => s.Selected);
        var selectedPlayer = selected >= 0 && selected < _controllerSubPlayers.Count ? _controllerSubPlayers[selected] : null;
        _controllerSubPlayers = [.. players ?? []];
        _navList.SuspendLayout();
        foreach (var sub in _controllerSubs)
        {
            _navList.Controls.Remove(sub);
            sub.Dispose();
        }
        _controllerSubs.Clear();
        var nav = _pages[PageControllers].Nav;
        int pos = _navList.Controls.GetChildIndex(nav) + 1;
        if (players is { Count: > 0 })
            foreach (var player in players)
            {
                var p = player;
                NavSubItem sub = null!;
                sub = new NavSubItem($"{p.Index + 1} · {p.DisplayName(_settings)}",
                        () => { SelectPage(PageControllers, onlyPlayer: p); sub.Selected = true; })
                    { Width = UiScale.Px(258), BackColor = Theme.Backdrop, Visible = nav.Expanded };
                sub.Selected = p == selectedPlayer;
                _navList.Controls.Add(sub);
                _navList.Controls.SetChildIndex(sub, pos++);
                _controllerSubs.Add(sub);
            }
        else
        {
            var sub = new NavSubItem("Kein Controller verbunden", null)
                { Width = UiScale.Px(258), BackColor = Theme.Backdrop, Visible = nav.Expanded };
            _navList.Controls.Add(sub);
            _navList.Controls.SetChildIndex(sub, pos);
            _controllerSubs.Add(sub);
        }
        _navList.ResumeLayout();
    }

    private Control BuildOverviewPage()
    {
        var page = new Panel { BackColor = Theme.Backdrop, Padding = new Padding(UiScale.Px(16), UiScale.Px(12), UiScale.Px(12), UiScale.Px(8)) };
        page.Controls.Add(_overview);
        page.Controls.Add(new Heading("Controller", page: true,
            "Verbundene Controller mit Live-Anzeige. Über „Einstellungen“ an einem Controller passt du genau diesen an.")
        { Dock = DockStyle.Top, Height = UiScale.Px(74), Padding = new Padding(UiScale.Px(12), 0, 0, 0) });
        return page;
    }

    private static ScrollPage NewPage(string title, string subtitle)
    {
        var page = new ScrollPage();
        page.Content.Controls.Add(new Heading(title, page: true, subtitle));
        return page;
    }

    private SettingRow Row(string title, string? description, Control content, string? glyph = null)
    {
        if (content is ToggleSwitch or Slider or Segmented)
            content.BackColor = Theme.Current.Surface;
        return new SettingRow(title, description, content, glyph);
    }

    private Control BuildMappingPage()
    {
        var page = NewPage("Tastenbelegung",
            "Jede Taste kann ein Gamepad-Knopf, eine Tastaturtaste, ein Mausklick, Turbo oder ein Makro sein. " +
            "Tipp: Drückst du eine Taste am Controller, wird ihre Zeile hervorgehoben.");

        var profileBox = Inline(_profileSelect, _profileNew, _profileMore);
        _profileMenu.Renderer = Theme.MenuRenderer();
        _profileMenu.ForeColor = Theme.Current.Text;
        _profileMenu.Items.Add("Umbenennen …", null, (_, _) => RenameProfile());
        _profileMenu.Items.Add("Löschen", null, (_, _) => DeleteProfile());
        _profileMenu.Items.Add(new ToolStripSeparator());
        _profileMenu.Items.Add("Exportieren …", null, (_, _) => ExportProfile());
        _profileMenu.Items.Add("Importieren …", null, (_, _) => ImportProfile());
        _profileMore.Click += (_, _) => _profileMenu.Show(_profileMore, new Point(0, _profileMore.Height));
        _tips.SetToolTip(_profileMore, Tr.T("Umbenennen, löschen, exportieren, importieren"));

        page.AddGroup("Profil",
            Row("Profil", "Ein eigenes Profil gilt automatisch, solange eines seiner Programme im Vordergrund ist – sonst „Standard“.",
                profileBox, Glyph.Layers),
            Row("Aktiv bei Programm", "Programmdateien, bei denen dieses Profil gilt (mit Komma trennen).",
                Inline(new TextField(_programs), _programAdd), Glyph.Folder));
        page.AddGroup("Bearbeiten",
            Row("Controller", "Jeder Controller hat seine eigene Belegung.", _mapKind, Glyph.Gamepad),
            Row("Ebene", "Die Shift-Ebene gilt, solange eine Taste mit „Shift-Ebene“ gehalten wird.", _layer, Glyph.Layers));
        page.Content.Controls.Add(new Heading("Tasten"));
        page.Content.Controls.Add(_mapEditor);
        page.AddGroup("Werte des Profils",
            Row("Spiele sehen", "Nur in eigenen Profilen einstellbar. Gilt, solange eines der Programme läuft, auch wenn du kurz auf den Desktop wechselst.",
                _profileOutput, Glyph.Eye),
            Row("Gyro als rechter Stick", "Zum Beispiel nur im Shooter „Beim Zielen“.", _profileGyro, Glyph.Rotate));
        page.Content.Controls.Add(new Panel { Height = UiScale.Px(8), BackColor = Theme.Backdrop });
        page.Content.Controls.Add(_profileValues);
        return page;
    }

    /// <summary>Mehrere Bedienelemente nebeneinander (rechts in einer Zeile).</summary>
    private static Panel Inline(params Control[] controls)
    {
        var panel = new Panel { BackColor = Theme.Current.Surface };
        int x = 0, h = controls.Max(c => c.Height);
        foreach (var c in controls)
        {
            c.Location = new Point(x, (h - c.Height) / 2);
            panel.Controls.Add(c);
            x += c.Width + UiScale.Px(8);
        }
        panel.Size = new Size(x - UiScale.Px(8), h);
        return panel;
    }

    private Control BuildSticksPage()
    {
        var page = NewPage("Sticks & Vibration",
            "Standardwerte für alle Controller. Eigene Werte für einzelne Controller stellst du unten oder in der Übersicht ein.");
        page.AddGroup("Sticks",
            Row("Totzone", "So weit lässt sich ein Stick bewegen, bevor er wirkt (gegen Abdriften).", _deadzone, Glyph.Stick),
            Row("Kennlinie", "„linear“ = gleichmäßig. Höher = feiner um die Mitte (präzises Zielen), niedriger = schneller.", _stickCurve, Glyph.Sliders));
        page.AddGroup("Analoge Trigger",
            Row("Totzone", "So weit lässt sich ein Trigger drücken, bevor er wirkt.", _triggerDeadzone, Glyph.Gauge),
            Row("Voll gedrückt ab", "Ab hier gilt der Trigger als ganz gedrückt (100 % = erst am Anschlag).", _triggerFull, Glyph.Gauge));
        page.AddGroup("Vibration",
            Row("Vibration", "Spiele dürfen den Controller vibrieren lassen.", _rumble, Glyph.Vibrate),
            Row("Stärke", null, _rumbleStrength, Glyph.Volume));
        page.AddGroup("Turbo",
            Row("Turbo-Geschwindigkeit", "Wie oft pro Sekunde Tasten mit „Turbo“ auslösen.", _turboRate, Glyph.Timer));
        page.AddGroup("Eigene Werte je Controller",
            Row("Controller", "Werte nur für diesen Controller – ohne eigenen Wert gilt der allgemeine.", _tuneKind, Glyph.Gamepad));
        page.Content.Controls.Add(new Panel { Height = UiScale.Px(8), BackColor = Theme.Backdrop });
        page.Content.Controls.Add(_tuning);
        return page;
    }

    private Control BuildGyroPage()
    {
        var page = NewPage("Gyro & Maus", "Bewegungssteuerung: Zielen per Gyro und den Controller als Maus nutzen.");
        page.AddGroup("Gyro als rechter Stick",
            Row("Modus", "Zum Zielen in Spielen ohne eigene Gyro-Steuerung. „Gyro-Stick“ kann auch einer Taste zugewiesen werden.", _gyroStickMode, Glyph.Rotate),
            Row("Empfindlichkeit", "Drehgeschwindigkeit für vollen Stick-Ausschlag – kleiner = empfindlicher.", _gyroStickSpeed, Glyph.Gauge),
            Row("Mindestausschlag", "Überwindet die Stick-Totzone des Spiels bei kleinen Bewegungen.", _gyroStickMin, Glyph.Sliders),
            Row("Hoch/runter umkehren", null, _gyroStickInvert, Glyph.Swap));
        page.AddGroup("Gyro-Maus",
            Row("Geschwindigkeit", "Mauszeiger per Bewegung – über eine Taste mit „Gyro-Maus“ (Tastenbelegung).", _gyroMouseSpeed, Glyph.Mouse));
        page.AddGroup("Mausrichtung (Gyro-Maus und Joy-Con-Maus)",
            Row("Links/rechts umkehren", null, _invertX, Glyph.Swap),
            Row("Hoch/runter umkehren", null, _invertY, Glyph.Swap));
        page.AddGroup("Gyro-Beschleunigung",
            Row("Bei schneller Drehung", "Langsame Bewegungen bleiben fein, schnelle drehen weiter (wie JoyShockMapper). " +
                "Voll ab 120 °/s, unter 20 °/s normal. Gilt für Gyro-Stick und Gyro-Maus.", _gyroAccel, Glyph.Gauge));
        page.AddGroup("Flick-Stick (Spiele mit Maussteuerung)",
            Row("Flick-Stick", "Rechten Stick in eine Richtung schieben = Kamera dreht sofort dorthin; am Rand drehen = Kamera dreht mit. " +
                "Zielen dann per Gyro. Der rechte Stick geht nicht mehr ans Spiel.", _flick, Glyph.Stick),
            Row("Mausbewegung je Umdrehung", "Je Spiel einmal einstellen: „Testdrehung“ klicken, ins Spiel wechseln – nach 3 s dreht " +
                "die Kamera einmal. Genau eine volle Drehung = richtig.", _flickCounts, Glyph.Mouse),
            Row("Testdrehung", null, _flickTest, Glyph.Rotate),
            Row("Flick-Dauer", "So lange dauert die Drehung beim Flick (0 = sofort).", _flickTime, Glyph.Timer));
        var toMapping = new SettingRow("Gyro-Funktionen einer Taste zuweisen",
            "Gyro-Maus oder Gyro-Stick ein/aus bzw. solange gehalten, „Gyro anhalten“ (Ratchet: Controller zurückführen, ohne dass sich das Ziel bewegt)",
            null, Glyph.Keyboard) { Navigates = true };
        toMapping.Click += (_, _) => SelectPage(PageMapping);
        page.AddGroup(null, toMapping);
        return page;
    }

    private Control BuildJoyConPage()
    {
        var page = NewPage("Joy-Con, Wii & PlayStation", "Joy-Con als Paar oder einzeln, Joy-Con 2 als Maus, Wii-Controller und PlayStation-Touchpad.");
        page.AddGroup("Joy-Con",
            Row("Zu einem Controller zusammenfassen", "Ein linker und ein rechter Joy-Con werden automatisch ein Paar.", _combine, Glyph.Swap),
            Row("Gyro beim Paar vom", null, _gyroSource, Glyph.Rotate),
            new SettingRow("Paar lösen oder verbinden",
                "Einen Joy-Con quer halten und SL oder SR drücken löst ihn aus dem Paar. L am linken und R am rechten Joy-Con " +
                "gleichzeitig drücken verbindet sie wieder. Die Wahl wird je Joy-Con gemerkt.", null, Glyph.Info));
        page.AddGroup("Joy-Con 2 als Maus",
            Row("Als Maus, wenn er auf dem Tisch liegt", "Joy-Con 2 auf die Seite legen und wie eine Maus schieben.", _mouse, Glyph.Mouse),
            Row("Mausgeschwindigkeit", null, _mouseSpeed, Glyph.Gauge),
            new SettingRow("Tasten im Mausmodus",
                "R/L = Linksklick, ZR/ZL = Rechtsklick, Stick drücken = Mittelklick, Stick hoch/runter = Scrollen.", null, Glyph.Info));
        page.AddGroup("Wii",
            Row("Zeiger steuert die Maus", "Wii-Fernbedienung auf die Sensorleiste richten, um den Mauszeiger zu bewegen.", _wiiPointer, Glyph.Pointer));
        page.AddGroup("PlayStation",
            Row("Touchpad steuert die Maus", "Ein Finger bewegt den Zeiger, zwei Finger scrollen, Klick = Linksklick, Klick mit zwei Fingern = " +
                "Rechtsklick. Das Touchpad geht dann nicht ans Spiel.", _touchpadMouse, Glyph.Mouse));
        var pairing = new GlyphButton("Kopplungsdaten von der Switch übernehmen", Glyph.Import) { Enabled = _pairingData is not null };
        pairing.Click += (_, _) => _pairingData?.Invoke();
        page.AddGroup("Kopplungsdaten",
            Row("Kopplungen übernehmen oder weitergeben", "Von der Switch-SD-Karte (Bluepick_RCM/hekate) oder von einem anderen PC übernehmen, " +
                "oder für einen anderen PC exportieren.", pairing, Glyph.Sync),
            Row("Bei Switch-SD-Karte nachfragen", "Steckt eine SD-Karte der Switch im PC (Kartenleser oder hekate „USB Tools“), " +
                "bietet SKZ Connect die Übernahme an. Die Karte wird nur gelesen.", _switchCardHint, Glyph.Folder));
        return page;
    }

    /// <summary>Ohne HidHide käme jede Eingabe doppelt an – dann nicht einschaltbar (ausschalten geht immer).</summary>
    private void EnableXboxRemap() =>
        _xboxRemap.Enabled = _settings.XboxRemap || _settings.HideFromGames && HidHide.IsInstalled;

    private Control BuildGeneralPage()
    {
        var page = NewPage("Allgemein", "Wie Spiele die Controller sehen, Verbindung, Darstellung und Programm.");
        Control hideContent = _hideOriginals;
        if (!HidHide.IsInstalled)
        {
            var install = new GlyphButton("HidHide installieren …", Glyph.Export);
            install.Click += (_, _) =>
            {
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(HidHide.Download) { UseShellExecute = true }); }
                catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException) { Log.Warn($"Öffnen fehlgeschlagen: {e.Message}"); }
            };
            hideContent = install;
        }
        page.AddGroup("Ausgabe",
            Row("Controller erscheint als", "Xbox 360 läuft mit fast allen Spielen und Steam. DualShock 4 bietet zusätzlich Bewegungssteuerung " +
                "(Steam, Emulatoren). Gilt für alle Controller ohne eigene Einstellung (Karte → Einstellungen → Tasten).", _output, Glyph.Gamepad),
            Row("Tastenanordnung A/B/X/Y", "Xbox: nach Position (untere Taste = A). Nintendo: nach Beschriftung (A bleibt A).", _layout, Glyph.Swap),
            Row("Original-Controller verstecken", HidHide.IsInstalled
                ? "Empfohlen: Steam und viele Spiele kennen Switch-1-, NSO- und USB-Controller selbst und sähen sie sonst doppelt. " +
                  "Läuft nach der Installation ohne Rückfrage (sonst fragt Windows nach Adminrechten)."
                : "Steam und viele Spiele sehen Switch-1-, NSO- und USB-Controller sonst doppelt. Dafür wird das kostenlose " +
                  "HidHide gebraucht (bei der SKZ-Connect-Installation dabei, hier nachträglich).", hideContent, Glyph.Eye),
            Row("Belegung bei Xbox-Controllern im Spiel", "Tastenbelegung, Profile und Turbo wirken auch im Spiel. Spiele sehen dafür nur noch den " +
                "virtuellen Controller – ohne laufendes SKZ Connect also keinen. Braucht HidHide und „Original-Controller verstecken“. Höchstens " +
                "zwei Xbox-Controller gleichzeitig, ohne Vibration in den Triggern.", _xboxRemap, Glyph.Swap),
            Row("Weitere Gamepads verwenden", "Controller von 8BitDo, Google (Stadia), Logitech und vielen anderen, die sich nicht als Xbox-, " +
                "PlayStation- oder Nintendo-Controller melden.", _otherGamepads, Glyph.Gamepad),
            Row("Spieler-LED und Lichtleiste vom Spiel", "Die Spieler-LEDs zeigen den Xbox-Platz, den Windows vergibt. Bei DualShock 4 " +
                "steuert die Lichtleiste des Spiels die HOME-LED (Switch 1 Pro Controller, rechter Joy-Con).", _gameLeds, Glyph.Flash));
        var pair = new GlyphButton("Controller koppeln …", Glyph.Bluetooth) { Enabled = _wiiPairing is not null };
        pair.Click += (_, _) => _wiiPairing?.Invoke();
        page.AddGroup("Verbinden",
            Row("Controller im Hintergrund suchen", "Nach SYNC koppelt SKZ Connect bekannte Controller von selbst. Neue meldet es nur – ein Klick " +
                "auf die Meldung öffnet das Koppeln. Gesucht wird nur, solange niemand spielt.", _autoPair, Glyph.Bluetooth),
            Row("Gezielt suchen", "Sucht eine Minute lang nach Controllern im Kopplungsmodus.", pair, Glyph.Bluetooth),
            Row("Per Tastendruck verbinden", "Gekoppelte Controller verbinden sich ohne SYNC-Taste.", _autoReconnect, Glyph.Bluetooth),
            Row("Beim Verbinden kurz vibrieren", null, _connectFeedback, Glyph.Vibrate),
            Row("Einblendung beim Verbinden", "Kurze Anzeige am Bildschirmrand mit Spieler, Controller und Akkustand.", _connectOverlay, Glyph.Info),
            Row("Meldung bei Verbinden", "Wer meldet, wenn ein Controller verbunden oder getrennt wird. „SKZ Connect“ zeigt den " +
                "echten Controller-Namen und schaltet die Gerätemeldungen von Windows ab.", _notifyMode, Glyph.Info),
            Row("Ohne Eingabe trennen nach", "Spart Akku, wenn ein Controller liegen bleibt.", _inactivity, Glyph.Timer),
            Row("Mit Windows starten", "SKZ Connect startet unsichtbar im Infobereich.", _autostart, Glyph.Power));
        page.AddGroup("Desktop-Modus",
            Row("Desktop-Modus", "Läuft kein Spiel, steuert der Controller Windows: linker Stick = Maus, rechter Stick = Scrollen, " +
                "A = Klick, B = Rechtsklick, X = Taskansicht, Y = Bildschirmtastatur, Steuerkreuz = Pfeiltasten, LB/RB = zurück/vor, " +
                "Start = Enter, Back = Esc, HOME = Startmenü. Back + Start 1 Sekunde halten pausiert ihn. In Vollbildspielen und " +
                "Programmen mit eigenem Profil ist er automatisch aus.", _desktopMode, Glyph.Mouse),
            Row("Zeigergeschwindigkeit", "RT gedrückt halten macht den Zeiger langsam und genau.", _desktopSpeed, Glyph.Pointer));
        page.AddGroup("Desktop-Widget",
            Row("Desktop-Widget", "Kleines Kärtchen auf dem Desktop: verbundene Controller, Akku, Verbindung und Ausgabe auf einen Blick. " +
                "Mit der Maus verschieben, Rechtsklick für Optionen, Doppelklick öffnet SKZ Connect.", _widget, Glyph.Layers),
            Row("Immer im Vordergrund", "Widget bleibt über allen Fenstern sichtbar (sonst nur auf dem Desktop).", _widgetOnTop, Glyph.Eye),
            Row("Kompakte Ansicht", "Eine Zeile je Controller: Spieler, Name und Akku.", _widgetCompact, Glyph.Sliders),
            Row("Deckkraft", null, _widgetOpacity, Glyph.Palette));
        page.AddGroup("Darstellung und Sprache",
            Row("Farbmodus", null, _themeMode, Glyph.Palette),
            Row("Farbschema", "Farben für Akzente, Knöpfe, Flächen und Ränder.", _scheme, Glyph.Palette),
            Row("Mica-Effekt", "Durchscheinende Titelleiste (ab Windows 11).", _transparency, Glyph.Palette),
            Row("Sprache / Language", null, _language, Glyph.Globe));
        bool kodi = KodiIntegration.KodiFound;
        var kodiSetup = new GlyphButton(kodi ? "In Kodi einrichten" : "Kodi herunterladen …", kodi ? Glyph.Layers : Glyph.Export);
        kodiSetup.Click += async (_, _) =>
        {
            if (!KodiIntegration.KodiFound)
            {
                KodiIntegration.Open(KodiIntegration.KodiDownloadPage);
                return;
            }
            kodiSetup.Enabled = false;
            try
            {
                await KodiIntegration.InstallRepositoryAsync();
                Tr.Show(this, "Das DevCatSKZ Repository liegt jetzt in Kodi. Starte Kodi (neu) und schalte es ein: " +
                    "Add-ons → Meine Add-ons → Add-on-Repository → DevCatSKZ Repository → Aktivieren.", "SKZ Connect",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException)
            {
                Log.Warn($"Kodi-Repository einrichten: {Log.Reason(e)}");
                Tr.Show(this, "Download fehlgeschlagen – bitte die Internetverbindung prüfen.", "SKZ Connect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                Log.Warn($"Kodi-Repository einrichten: {Log.Reason(e)}");
                Tr.Show(this, "Einrichten fehlgeschlagen – der Kodi-Ordner ist nicht beschreibbar. Nutze „Repository herunterladen“.",
                    "SKZ Connect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                kodiSetup.Enabled = true;
            }
        };
        GlyphButton KodiDownload(bool plugin)
        {
            var button = new GlyphButton("Herunterladen …", Glyph.Export);
            button.Click += async (_, _) =>
            {
                button.Enabled = false;
                try
                {
                    KodiIntegration.ShowInExplorer(await KodiIntegration.SaveToDownloadsAsync(plugin));
                }
                catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException or IOException or UnauthorizedAccessException)
                {
                    Log.Warn($"Kodi-Download: {Log.Reason(e)}");
                    Tr.Show(this, "Download fehlgeschlagen – bitte die Internetverbindung prüfen.", "SKZ Connect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    button.Enabled = true;
                }
            };
            return button;
        }
        bool kodiPlugin = KodiIntegration.FindDataDirs().Count > 0;
        page.AddGroup("Kodi",
            Row("DevCatSKZ Repository in Kodi einrichten", kodi
                ? "Kodi ist auf diesem PC installiert. Legt das Repository direkt in Kodi ab. Darüber kommen unsere " +
                  "Kodi-Plugins mit automatischen Updates. Danach in Kodi: Add-ons → Meine Add-ons → Add-on-Repository → " +
                  "DevCatSKZ Repository → Aktivieren."
                : "Kodi ist auf diesem PC nicht installiert. Mit Kodi für Windows funktionieren deine Controller auch ohne Plugin – " +
                  "sie erscheinen dort als Xbox-Controller.", kodiSetup, Glyph.Layers),
            new SettingRow("Braucht Kodi ein Plugin?",
                "Nur auf anderen Geräten: Kodi für Windows braucht keins – deine Controller erscheinen dort als " +
                "Xbox-Controller. Auf Raspberry Pi, LibreELEC und anderen Kodi-Geräten zeigt das Plugin verbundene " +
                "Controller und Akkustand.", null, Glyph.Info),
            Row("Repository herunterladen", "Speichert repository.devcatskz.zip im Download-Ordner – zum Installieren auf einem anderen " +
                "Gerät über „Aus ZIP-Datei installieren“.", KodiDownload(plugin: false), Glyph.Export),
            Row(kodiPlugin ? "Kodi-Plugin für LibreELEC (installiert)" : "Kodi-Plugin für LibreELEC",
                "Für Raspberry Pi und andere Geräte mit LibreELEC: SKZ Connect als Kodi-Plugin (alle Geräte). " +
                "Am einfachsten über das DevCatSKZ Repository.", KodiDownload(plugin: true), Glyph.Export));
        var reset = new GlyphButton("Zurücksetzen", Glyph.Refresh);
        reset.Click += (_, _) => ResetAll();
        var diagnose = new GlyphButton("Exportieren …", Glyph.Export);
        diagnose.Click += (_, _) => ExportDiagnostics();
        var notices = new GlyphButton("Öffnen", Glyph.Info);
        notices.Click += (_, _) => OpenThirdPartyNotices();
        page.AddGroup("Erweitert",
            Row("Diagnose exportieren", "Protokoll, Einstellungen und Systeminfos als ZIP-Datei – zum Anhängen an eine Fehlermeldung. " +
                "Enthält keine Kopplungsschlüssel.", diagnose, Glyph.Info),
            Row("Gyro für Emulatoren (DSU)", "Cemuhook-Server auf Port 26760 – wirkt nach einem Neustart von SKZ Connect.", _dsu, Glyph.Rotate),
            Row("Nach Updates suchen", "Beim Start auf GitHub nach einer neuen Version suchen.", _updates, Glyph.Sync),
            Row("HidHide aktuell halten", "Beim Start nach einer neuen HidHide-Version suchen. Installiert wird nur nach Rückfrage " +
                "(geprüfter Download vom Hersteller, Neustart nötig).", _hidHideUpdates, Glyph.Sync),
            Row("Lizenzen Dritter", "Open-Source-Software und übernommener Code in SKZ Connect – mit Lizenzen und " +
                "Copyright-Vermerken.", notices, Glyph.Info),
            Row("Alles auf Standard", "Tastenbelegungen und Werte zurücksetzen. Gekoppelte Controller bleiben erhalten.", reset, Glyph.Refresh));
        return page;
    }

    /// <summary>Diagnose-ZIP speichern (Vorschlag: Desktop) und den Ordner mit der markierten Datei öffnen.</summary>
    private void ExportDiagnostics()
    {
        using var dialog = new SaveFileDialog
        {
            Title = Tr.T("Diagnose exportieren"),
            Filter = "ZIP (*.zip)|*.zip",
            FileName = $"SKZ-Connect-Diagnose-{DateTime.Now:yyyyMMdd-HHmm}.zip",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            Diagnostics.Export(dialog.FileName, _manager);
            Log.Info($"Diagnose exportiert: {dialog.FileName}");
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{dialog.FileName}\"")
                { UseShellExecute = true });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Log.Warn($"Diagnose exportieren: {Log.Reason(e)}");
            Tr.Show(this, $"Speichern fehlgeschlagen: {e.Message}", "SKZ Connect", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Lizenzhinweise neben der EXE (Setup: Programmordner, portable: im ZIP).</summary>
    internal const string NoticesFile = "THIRD-PARTY-NOTICES.md";
    private const string NoticesUrl = "https://github.com/DevCatSKZ/SKZ-Connect/blob/main/THIRD-PARTY-NOTICES.md";

    /// <summary>
    /// THIRD-PARTY-NOTICES.md öffnen: im Programm, das für .md eingestellt ist, sonst im Editor (Windows kennt .md
    /// nicht von sich aus). Fehlt die Datei (z. B. nur die EXE kopiert), die Fassung auf GitHub.
    /// </summary>
    private static void OpenThirdPartyNotices()
    {
        string file = Path.Combine(AppContext.BaseDirectory, NoticesFile);
        try
        {
            if (!File.Exists(file))
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(NoticesUrl) { UseShellExecute = true });
                return;
            }
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file) { UseShellExecute = true });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe", $"\"{file}\"") { UseShellExecute = true });
            }
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Warn($"Lizenzhinweise öffnen: {Log.Reason(e)}");
        }
    }

    // ---------- Seiten ----------

    /// <summary>Seite zeigen (siehe Page…-Konstanten).</summary>
    internal void ShowPage(int page)
    {
        if (page < 0 || page >= _pages.Count || page == _page)
            return;
        long start = Environment.TickCount64;
        _page = page;
        if (page == PageControllers)
            _overview.RefreshTuning(); // allgemeine Werte können sich auf den anderen Seiten geändert haben
        else if (_valuesStale)
            LoadValues();
        _host.SuspendLayout();
        for (int i = 0; i < _pages.Count; i++)
        {
            _pages[i].Page.Visible = i == page;
            _pages[i].Nav.Selected = i == page;
        }
        _host.ResumeLayout(true);
        if (page == PageControllers)
            _overview.UpdateView();
        if (page is PageMapping or PageSticks)
            FillKinds(); // verbundene Controller zuerst
        Update();
        long ms = Environment.TickCount64 - start;
        if (ms > 300)
            Log.Warn($"Seite {page} brauchte {ms} ms zum Anzeigen");
    }

    /// <summary>Seiten für die Prüfhilfe (--render-ui): Name und Inhalt.</summary>
    internal IReadOnlyList<(string Name, Control Page)> Pages => _pages.Select(p => (p.Nav.Text, p.Page)).ToList();

    internal ControllerOverview Overview => _overview;

    /// <summary>
    /// Steuerelemente der übrigen Seiten schon im Voraus erzeugen – je Seite ein kurzer Schritt, damit die Übersicht
    /// flüssig bleibt. Sonst dauert der erste Seitenwechsel spürbar.
    /// </summary>
    private void PrepareHiddenPages()
    {
        var pending = new Queue<Control>(_pages.Select(p => p.Page));
        var timer = new System.Windows.Forms.Timer { Interval = 60 };
        timer.Tick += (_, _) =>
        {
            if (IsDisposed || pending.Count == 0)
            {
                timer.Dispose();
                return;
            }
            CreateHandles(pending.Dequeue());
        };
        timer.Start();

        static void CreateHandles(Control c)
        {
            _ = c.Handle;
            foreach (Control child in c.Controls)
                CreateHandles(child);
        }
    }

    private const int LiveMs = 16, LiveBackgroundMs = 100, LiveCoveredMs = 1000;

    /// <summary>
    /// Takt der Live-Anzeige: flüssig nur, solange ein Fenster von SKZ Connect vorn ist. Dahinter – meist läuft dann ein
    /// Spiel – genügen 10 Bilder/s (zweiter Bildschirm), ganz verdeckt eines je Sekunde.
    /// </summary>
    internal static int LiveInterval(bool active, bool covered) => active ? LiveMs : covered ? LiveCoveredMs : LiveBackgroundMs;

    /// <summary>Verdeckt das Fenster im Vordergrund (z. B. ein Vollbildspiel) dieses ganz?</summary>
    private bool CoveredByForeground()
    {
        var front = GetForegroundWindow();
        return front != IntPtr.Zero && front != Handle && GetWindowRect(front, out var r)
               && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom).Contains(Bounds);
    }

    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        _liveTimer.Interval = LiveMs; // nicht erst den langen Takt abwarten
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct WindowRect { public int Left, Top, Right, Bottom; }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    [return: System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out WindowRect rect);

    /// <summary>Live-Anzeige (~60-mal pro Sekunde): Übersicht bzw. gedrückte Tasten in der Tastenbelegung.</summary>
    private void Live()
    {
        int pace = LiveInterval(ActiveForm is not null, CoveredByForeground());
        if (_liveTimer.Interval != pace)
            _liveTimer.Interval = pace;
        if (WindowState == FormWindowState.Minimized)
            return;
        RefreshControllerSubs();
        if (_page == PageControllers)
            _overview.UpdateView();
        else if (_page == PageGames)
            _games.UpdateView();
        else if (_page == PageMapping)
        {
            var player = _manager?.Players.FirstOrDefault(p => p.Kind == _mapEditor.Kind);
            var input = player is null ? null : ControllerOverview.LiveInput(player, _settings).Input;
            _mapEditor.Highlight(input?.Buttons ?? ProButtons.None);
        }
    }

    // ---------- Werte ----------

    private void WireEvents()
    {
        _output.SelectedIndexChanged += (_, _) => SetOutput(_output.SelectedIndex == 1 ? OutputMode.DualShock4 : OutputMode.Xbox360);
        _layout.SelectedIndexChanged += (_, _) => SetLayout(_layout.SelectedIndex == 1 ? FaceButtonLayout.Switch2 : FaceButtonLayout.Xbox);
        _rumble.CheckedChanged += (_, _) => { Apply(() => _settings.RumbleEnabled = _rumble.Checked); _rumbleStrength.Enabled = _rumble.Checked; };
        _rumbleStrength.ValueChanged += (_, _) => Apply(() => _settings.RumbleStrength = _rumbleStrength.Value / 100f);
        _deadzone.ValueChanged += (_, _) => { Apply(() => _settings.StickDeadzone = _deadzone.Value / 100f); RefreshTuning(); };
        _connectFeedback.CheckedChanged += (_, _) => Apply(() => _settings.ConnectFeedback = _connectFeedback.Checked);
        _connectOverlay.CheckedChanged += (_, _) => Apply(() => _settings.ConnectOverlay = _connectOverlay.Checked);
        _desktopMode.CheckedChanged += (_, _) => { Apply(() => _settings.DesktopMode = _desktopMode.Checked); _desktopSpeed.Enabled = _desktopMode.Checked; };
        _desktopSpeed.ValueChanged += (_, _) => Apply(() => _settings.DesktopPointerSpeed = _desktopSpeed.Value);
        _widget.CheckedChanged += (_, _) => { Apply(() => _settings.DesktopWidget = _widget.Checked); EnableWidgetRows(); };
        _widgetOnTop.CheckedChanged += (_, _) => Apply(() => _settings.WidgetOnTop = _widgetOnTop.Checked);
        _widgetCompact.CheckedChanged += (_, _) => Apply(() => _settings.WidgetCompact = _widgetCompact.Checked);
        _widgetOpacity.ValueChanged += (_, _) => Apply(() => _settings.WidgetOpacity = _widgetOpacity.Value);
        _notifyMode.SelectedIndexChanged += (_, _) =>
            Apply(() => _settings.ConnectNotify = (ConnectNotifications)Math.Max(0, _notifyMode.SelectedIndex));
        _autoReconnect.CheckedChanged += (_, _) => Apply(() => _settings.AutoReconnect = _autoReconnect.Checked);
        _autoPair.CheckedChanged += (_, _) => Apply(() => _settings.AutoPair = _autoPair.Checked);
        _hideOriginals.CheckedChanged += (_, _) =>
        {
            Apply(() => _settings.HideFromGames = _hideOriginals.Checked);
            if (_loading)
                return;
            if (_hideOriginals.Checked)
                _manager?.HideConnected(); // schon verbundene Controller gleich mit verstecken
            else
                _manager?.ReleaseHidden(); // sonst blieben sie für alle anderen Programme unsichtbar
            EnableXboxRemap();
            if (_settings.XboxRemap)
                _manager?.ApplyXboxMode();
        };
        _xboxRemap.CheckedChanged += (_, _) =>
        {
            Apply(() => _settings.XboxRemap = _xboxRemap.Checked);
            if (_loading)
                return;
            _manager?.ApplyXboxMode();
            EnableXboxRemap();
        };
        _otherGamepads.CheckedChanged += (_, _) =>
        {
            Apply(() => _settings.OtherGamepads = _otherGamepads.Checked);
            if (!_loading)
                _manager?.ApplyOtherGamepads();
        };
        _autostart.CheckedChanged += (_, _) => { if (!_loading) Autostart.Set(_autostart.Checked); };
        _dsu.CheckedChanged += (_, _) => Apply(() => _settings.DsuServer = _dsu.Checked);
        _updates.CheckedChanged += (_, _) => Apply(() => _settings.CheckForUpdates = _updates.Checked);
        _hidHideUpdates.CheckedChanged += (_, _) => Apply(() => _settings.CheckHidHideUpdates = _hidHideUpdates.Checked);
        _language.SelectedIndexChanged += (_, _) => ChangeLanguage();
        _themeMode.SelectedIndexChanged += (_, _) => ChangeTheme();
        _transparency.CheckedChanged += (_, _) => ChangeTheme();
        _scheme.SelectedIndexChanged += (_, _) => ChangeTheme();
        _combine.CheckedChanged += (_, _) => Apply(() => _settings.CombineJoyCons = _combine.Checked);
        _mouse.CheckedChanged += (_, _) => Apply(() => _settings.JoyConMouse = _mouse.Checked);
        _mouseSpeed.ValueChanged += (_, _) => Apply(() => _settings.MouseSpeed = _mouseSpeed.Value / 10f);
        _invertX.CheckedChanged += (_, _) => Apply(() => _settings.MouseInvertX = _invertX.Checked);
        _invertY.CheckedChanged += (_, _) => Apply(() => _settings.MouseInvertY = _invertY.Checked);
        _wiiPointer.CheckedChanged += (_, _) => Apply(() => _settings.WiiPointerMouse = _wiiPointer.Checked);
        _touchpadMouse.CheckedChanged += (_, _) => Apply(() => _settings.TouchpadMouse = _touchpadMouse.Checked);
        _switchCardHint.CheckedChanged += (_, _) => Apply(() => _settings.SwitchCardDetection = _switchCardHint.Checked);
        _inactivity.SelectedIndexChanged += (_, _) =>
            Apply(() => _settings.InactivityMinutes = _inactivityValues[Math.Max(0, _inactivity.SelectedIndex)]);
        _gyroSource.SelectedIndexChanged += (_, _) =>
            Apply(() => _settings.PairGyroSource = _gyroSource.SelectedIndex == 1 ? GyroSource.Left : GyroSource.Right);
        _gyroMouseSpeed.ValueChanged += (_, _) => { Apply(() => _settings.GyroMouseSpeed = _gyroMouseSpeed.Value); RefreshTuning(); };
        _gyroStickMode.SelectedIndexChanged += (_, _) => Apply(() => _settings.GyroStick = (GyroStickMode)Math.Max(0, _gyroStickMode.SelectedIndex));
        _gyroStickSpeed.ValueChanged += (_, _) => Apply(() => _settings.GyroStickFullSpeed = _gyroStickSpeed.Value);
        _gyroStickMin.ValueChanged += (_, _) => Apply(() => _settings.GyroStickAntiDeadzone = _gyroStickMin.Value / 100f);
        _gyroStickInvert.CheckedChanged += (_, _) => Apply(() => _settings.GyroStickInvertY = _gyroStickInvert.Checked);
        _gyroAccel.ValueChanged += (_, _) => Apply(() => _settings.GyroAcceleration = _gyroAccel.Value / 100f);
        _flick.CheckedChanged += (_, _) => Apply(() => _settings.FlickStick = _flick.Checked);
        _flickCounts.ValueChanged += (_, _) => Apply(() => _settings.FlickCountsPer360 = _flickCounts.Value);
        _flickTime.ValueChanged += (_, _) => Apply(() => _settings.FlickTime = _flickTime.Value / 1000f);
        _flickTest.Click += async (_, _) => await FlickTestAsync();
        _gameLeds.CheckedChanged += (_, _) => Apply(() => _settings.GameLeds = _gameLeds.Checked);
        _stickCurve.ValueChanged += (_, _) => { Apply(() => _settings.StickCurve = _stickCurve.Value / 100f); RefreshTuning(); };
        _triggerDeadzone.ValueChanged += (_, _) => { Apply(() => _settings.TriggerDeadzone = _triggerDeadzone.Value / 100f); RefreshTuning(); };
        _triggerFull.ValueChanged += (_, _) => { Apply(() => _settings.TriggerFullAt = _triggerFull.Value / 100f); RefreshTuning(); };
        _rumbleStrength.ValueChanged += (_, _) => RefreshTuning();
        _turboRate.ValueChanged += (_, _) => Apply(() => _settings.TurboRate = _turboRate.Value);

        _profileSelect.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading)
                _mapping.SelectProfile(_profileSelect.SelectedIndex <= 0 ? null : _profileSelect.SelectedItem as string);
        };
        _profileNew.Click += (_, _) => NewProfile();
        _programs.Validated += (_, _) => SavePrograms();
        _profileOutput.SelectedIndexChanged += (_, _) => Apply(() => _mapping.SetValues(v => v with
        {
            Output = _profileOutput.SelectedIndex switch { 1 => ProfileOutput.Original, 2 => ProfileOutput.Xbox360, 3 => ProfileOutput.DualShock4, _ => null },
        }), output: true);
        _profileGyro.SelectedIndexChanged += (_, _) => Apply(() => _mapping.SetValues(v => v with
        {
            GyroStick = _profileGyro.SelectedIndex > 0 ? (GyroStickMode)(_profileGyro.SelectedIndex - 1) : null,
        }));
        _programAdd.Click += (_, _) => AddProgram();
        _layer.SelectedIndexChanged += (_, _) => { if (!_loading) _mapping.SetShift(_layer.SelectedIndex == 1); };
        _mapKind.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading && _mapKind.SelectedIndex >= 0)
                _mapEditor.Kind = _mapKinds[_mapKind.SelectedIndex];
        };
        _tuneKind.SelectedIndexChanged += (_, _) =>
        {
            if (!_loading && _tuneKind.SelectedIndex >= 0)
                _tuning.Kind = _tuneKinds[_tuneKind.SelectedIndex];
        };
        NoWheel(this);
    }

    /// <summary>
    /// Auswahllisten nicht per Mausrad verstellen: Das Rad (auch das Scrollen eines Joy-Con im Mausmodus) würde sonst
    /// unbemerkt Einstellungen ändern. Offene Listen bleiben scrollbar.
    /// </summary>
    private static void NoWheel(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is ComboBox)
                c.MouseWheel += (sender, e) =>
                {
                    if (sender is ComboBox { DroppedDown: true })
                        return;
                    if (e is HandledMouseEventArgs handled)
                        handled.Handled = true;
                };
            NoWheel(c);
        }
    }

    /// <summary>In einer Controller-Karte oder im Gyro-Assistenten geändert: Felder vor dem nächsten Zeigen neu einlesen.</summary>
    private bool _valuesStale;

    private void OverviewSaved()
    {
        _changed(false);
        _valuesStale = true;
    }

    private void LoadValues()
    {
        _loading = true;
        _valuesStale = false;
        static int Clamp(Slider s, float v) => Math.Clamp((int)MathF.Round(v), s.Minimum, s.Maximum);
        _output.SelectedIndex = _settings.OutputMode == OutputMode.DualShock4 ? 1 : 0;
        _layout.SelectedIndex = _settings.Layout == FaceButtonLayout.Switch2 ? 1 : 0;
        _rumble.Checked = _settings.RumbleEnabled;
        _rumbleStrength.Enabled = _settings.RumbleEnabled;
        _rumbleStrength.Value = Clamp(_rumbleStrength, _settings.RumbleStrength * 100);
        _deadzone.Value = Clamp(_deadzone, _settings.StickDeadzone * 100);
        _connectFeedback.Checked = _settings.ConnectFeedback;
        _connectOverlay.Checked = _settings.ConnectOverlay;
        _desktopMode.Checked = _settings.DesktopMode;
        _desktopSpeed.Value = _settings.DesktopPointerSpeed;
        _desktopSpeed.Enabled = _settings.DesktopMode;
        _widget.Checked = _settings.DesktopWidget;
        _widgetOnTop.Checked = _settings.WidgetOnTop;
        _widgetCompact.Checked = _settings.WidgetCompact;
        _widgetOpacity.Value = _settings.WidgetOpacity;
        EnableWidgetRows();
        _notifyMode.SelectedIndex = Math.Clamp((int)_settings.ConnectNotify, 0, _notifyMode.Items.Count - 1);
        _autoReconnect.Checked = _settings.AutoReconnect;
        _autoPair.Checked = _settings.AutoPair;
        _hideOriginals.Checked = _settings.HideFromGames;
        _xboxRemap.Checked = _settings.XboxRemap;
        _otherGamepads.Checked = _settings.OtherGamepads;
        EnableXboxRemap();
        _autostart.Checked = Autostart.IsEnabled || Autostart.IsEnabledForAllUsers;
        _autostart.Enabled = !Autostart.IsEnabledForAllUsers; // alte Installation: für alle Benutzer eingetragen
        _dsu.Checked = _settings.DsuServer;
        _updates.Checked = _settings.CheckForUpdates;
        _hidHideUpdates.Checked = _settings.CheckHidHideUpdates;
        _language.SelectedIndex = Math.Max(0, Array.IndexOf(LanguageCodes, _settings.Language)); // null (nie gewählt) = Automatisch
        _themeMode.SelectedIndex = _settings.Theme switch { "light" => 1, "system" => 2, _ => 0 };
        _transparency.Checked = _settings.Transparency;
        _scheme.SelectedIndex = Math.Max(0, Array.IndexOf(Theme.Schemes, Theme.SchemeById(_settings.ColorScheme)));
        _combine.Checked = _settings.CombineJoyCons;
        _mouse.Checked = _settings.JoyConMouse;
        _mouseSpeed.Value = Clamp(_mouseSpeed, _settings.MouseSpeed * 10);
        _invertX.Checked = _settings.MouseInvertX;
        _invertY.Checked = _settings.MouseInvertY;
        _wiiPointer.Checked = _settings.WiiPointerMouse;
        _touchpadMouse.Checked = _settings.TouchpadMouse;
        _switchCardHint.Checked = _settings.SwitchCardDetection;
        // Auswahl jedes Mal neu aufbauen; ein von Hand eingetragener Wert (z. B. 20) erscheint als eigener Eintrag.
        _inactivityValues.Clear();
        _inactivityValues.AddRange(InactivityChoices);
        if (!_inactivityValues.Contains(_settings.InactivityMinutes))
            _inactivityValues.Add(_settings.InactivityMinutes);
        _inactivity.Items.Clear();
        foreach (int minutes in _inactivityValues)
            _inactivity.Items.Add(Tr.T(minutes == 0 ? "nie" : $"{minutes} Minuten"));
        _inactivity.SelectedIndex = _inactivityValues.IndexOf(_settings.InactivityMinutes);
        _gyroSource.SelectedIndex = _settings.PairGyroSource == GyroSource.Left ? 1 : 0;
        _gyroMouseSpeed.Value = Clamp(_gyroMouseSpeed, _settings.GyroMouseSpeed);
        _gyroStickMode.SelectedIndex = (int)_settings.GyroStick;
        _gyroStickSpeed.Value = Clamp(_gyroStickSpeed, _settings.GyroStickFullSpeed);
        _gyroStickMin.Value = Clamp(_gyroStickMin, _settings.GyroStickAntiDeadzone * 100);
        _gyroStickInvert.Checked = _settings.GyroStickInvertY;
        _gyroAccel.Value = Clamp(_gyroAccel, _settings.GyroAcceleration * 100);
        _flick.Checked = _settings.FlickStick;
        _flickCounts.Value = Clamp(_flickCounts, _settings.FlickCountsPer360);
        _flickTime.Value = Clamp(_flickTime, _settings.FlickTime * 1000);
        _gameLeds.Checked = _settings.GameLeds;
        _stickCurve.Value = Clamp(_stickCurve, _settings.StickCurve * 100);
        _triggerDeadzone.Value = Clamp(_triggerDeadzone, _settings.TriggerDeadzone * 100);
        _triggerFull.Value = Clamp(_triggerFull, _settings.TriggerFullAt * 100);
        _turboRate.Value = Clamp(_turboRate, _settings.TurboRate);
        FillKinds();
        FillProfiles();
        _loading = false;
        _tuning.Reload();
        _games.Reload();
    }

    private void RefreshTuning()
    {
        if (_loading)
            return;
        _tuning.Reload();
        _profileValues.Reload();
    }

    /// <summary>Controller-Auswahl: verbundene Controller zuerst (mit Hinweis), dann alle übrigen.</summary>
    private void FillKinds()
    {
        bool was = _loading;
        _loading = true;
        var connected = _manager?.Players.Select(p => p.Kind).Distinct().ToList() ?? [];
        Fill(_mapKind, _mapKinds, _mapEditor.Kind);
        Fill(_tuneKind, _tuneKinds, _tuning.Kind);
        _loading = was;
        if (_mapKinds.Count > 0 && _mapEditor.Kind != _mapKinds[_mapKind.SelectedIndex])
            _mapEditor.Kind = _mapKinds[_mapKind.SelectedIndex];
        if (_tuneKinds.Count > 0 && _tuning.Kind != _tuneKinds[_tuneKind.SelectedIndex])
            _tuning.Kind = _tuneKinds[_tuneKind.SelectedIndex];

        void Fill(ComboBox combo, List<ControllerKind> order, ControllerKind current)
        {
            var newOrder = connected.Where(KindInfo.Configurable.Contains).ToList();
            newOrder.AddRange(KindInfo.Configurable.Where(k => !newOrder.Contains(k)));
            var labels = newOrder.Select(k => Tr.T(k.DisplayName() + (connected.Contains(k) ? "  (verbunden)" : ""))).ToList();
            if (order.SequenceEqual(newOrder) && combo.Items.Cast<string>().SequenceEqual(labels))
                return;
            order.Clear();
            order.AddRange(newOrder);
            combo.Items.Clear();
            combo.Items.AddRange(labels.ToArray<object>());
            // Vorher gewählten Controller behalten; beim ersten Mal den ersten verbundenen nehmen.
            int index = order.IndexOf(current);
            combo.SelectedIndex = connected.Count > 0 && combo.Tag is null ? 0 : Math.Max(0, index);
            combo.Tag = true;
        }
    }

    /// <summary>Profil oder Ebene wurde (auch in einer Controller-Karte) gewechselt: Auswahl hier angleichen.</summary>
    private void OnMappingChanged()
    {
        if (IsDisposed)
            return;
        bool was = _loading;
        _loading = true;
        int index = _mapping.EditProfile is null ? 0 : _settings.NamedProfiles.FindIndex(p => p.Name == _mapping.EditProfile) + 1;
        if (index != _profileSelect.SelectedIndex && index >= 0 && index < _profileSelect.Items.Count)
            _profileSelect.SelectedIndex = index;
        _layer.SelectedIndex = _mapping.Shift ? 1 : 0;
        LoadProfileFields();
        _loading = was;
    }

    // ---------- Profile ----------

    private void FillProfiles()
    {
        bool was = _loading;
        _loading = true;
        _profileSelect.Items.Clear();
        _profileSelect.Items.Add(Tr.T("Standard"));
        foreach (var p in _settings.NamedProfiles)
            _profileSelect.Items.Add(p.Name);
        int index = _mapping.EditProfile is null ? 0 : _settings.NamedProfiles.FindIndex(p => p.Name == _mapping.EditProfile) + 1;
        _profileSelect.SelectedIndex = Math.Max(0, index);
        _profileSelect.Tag = Tr.UserData;
        _layer.SelectedIndex = _mapping.Shift ? 1 : 0;
        LoadProfileFields();
        _loading = was;
    }

    private void LoadProfileFields()
    {
        var profile = _mapping.Profile;
        bool was = _loading;
        _loading = true;
        _programs.Text = profile is null ? "" : string.Join(", ", profile.Programs);
        _programs.Enabled = _programAdd.Enabled = profile is not null;
        _profileMenu.Items[0].Enabled = _profileMenu.Items[1].Enabled = profile is not null;
        _profileOutput.Enabled = _profileGyro.Enabled = profile is not null;
        _profileOutput.SelectedIndex = profile?.Values?.Output switch
            { ProfileOutput.Original => 1, ProfileOutput.Xbox360 => 2, ProfileOutput.DualShock4 => 3, _ => 0 };
        _profileGyro.SelectedIndex = profile?.Values?.GyroStick is { } gyro ? (int)gyro + 1 : 0;
        _profileValues.Reload();
        _programs.PlaceholderText = Tr.T(profile is null ? "Standard gilt für alle Programme" : "z. B. Cemu.exe, Ryujinx.exe");
        _loading = was;
    }

    private static Dictionary<ControllerKind, Dictionary<ProButtons, string>> Copy(Dictionary<ControllerKind, Dictionary<ProButtons, string>> maps) =>
        maps.ToDictionary(m => m.Key, m => new Dictionary<ProButtons, string>(m.Value));

    /// <summary>Name schon vergeben? <paramref name="self"/> = Profil, das umbenannt wird (darf nur die Schreibweise ändern).</summary>
    internal static bool NameTaken(IEnumerable<NamedProfile> profiles, string name, string? self = null) =>
        name == "Standard" || profiles.Any(p => p.Name != self && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private void NewProfile()
    {
        var name = Prompt.Ask(this, "Neues Profil", "Name des Profils (z. B. der Spielname):", "");
        if (name is null)
            return;
        if (NameTaken(_settings.NamedProfiles, name))
        {
            Tr.Show(this, "Ein Profil mit diesem Namen gibt es schon.", Text);
            return;
        }
        // Startet als Kopie der gerade bearbeiteten Belegung.
        var current = _mapping.Profile;
        var profile = new NamedProfile
        {
            Name = name,
            Buttons = Copy(current?.Buttons ?? _settings.Profiles),
            ShiftButtons = Copy(current?.ShiftButtons ?? _settings.ShiftProfiles),
            Values = current?.Values,
        };
        Apply(() => _settings.NamedProfiles = [.. _settings.NamedProfiles, profile]);
        SelectProfile(name);
        _programs.Focus();
    }

    private void SelectProfile(string? name)
    {
        _mapping.SelectProfile(name);
        FillProfiles();
    }

    private void RenameProfile()
    {
        if (_mapping.Profile is not { } profile)
            return;
        var name = Prompt.Ask(this, "Profil umbenennen", "Neuer Name:", profile.Name);
        if (name is null || name == profile.Name)
            return;
        if (NameTaken(_settings.NamedProfiles, name, profile.Name))
        {
            Tr.Show(this, "Ein Profil mit diesem Namen gibt es schon.", Text);
            return;
        }
        Apply(() =>
        {
            _mapping.ReplaceProfile(profile, profile with { Name = name });
            if (_settings.ForcedProfile == profile.Name)
                _settings.ForcedProfile = name;
        });
        SelectProfile(name);
    }

    private void DeleteProfile()
    {
        if (_mapping.Profile is not { } profile)
            return;
        if (Tr.Show(this, $"Profil „{profile.Name}“ löschen?", Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        Apply(() =>
        {
            _mapping.ReplaceProfile(profile, null);
            if (_settings.ForcedProfile == profile.Name)
                _settings.ForcedProfile = null;
        });
        SelectProfile(null);
    }

    private const string ProfileFilter = "Controller-Profil (*.ncprofile.json)|*.ncprofile.json|JSON (*.json)|*.json";

    /// <summary>Gerade gewähltes Profil als Datei speichern (Standard wird als Profil „Standard“ exportiert).</summary>
    private void ExportProfile()
    {
        var profile = _mapping.Profile ?? new NamedProfile
        {
            Name = "Standard", Buttons = _settings.Profiles, ShiftButtons = _settings.ShiftProfiles,
        };
        using var dialog = new SaveFileDialog
        {
            Title = Tr.T("Profil exportieren"), Filter = Tr.T(ProfileFilter),
            FileName = string.Concat(profile.Name.Split(Path.GetInvalidFileNameChars())) + ".ncprofile.json",
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        try
        {
            File.WriteAllText(dialog.FileName, profile.ToJson());
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tr.Show(this, $"Speichern fehlgeschlagen: {e.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    /// <summary>Profil aus einer Datei hinzufügen (bei gleichem Namen mit Zusatz „(2)“ usw.).</summary>
    private void ImportProfile()
    {
        using var dialog = new OpenFileDialog { Title = Tr.T("Profil importieren"), Filter = Tr.T(ProfileFilter) };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        NamedProfile? profile;
        try
        {
            profile = NamedProfile.FromJson(File.ReadAllText(dialog.FileName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Tr.Show(this, $"Lesen fehlgeschlagen: {e.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (profile is null)
        {
            Tr.Show(this, "Die Datei enthält kein gültiges Controller-Profil.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string name = profile.Name, baseName = profile.Name;
        for (int n = 2; NameTaken(_settings.NamedProfiles, name); n++)
            name = $"{baseName} ({n})";
        var imported = profile with { Name = name };
        Apply(() => _settings.NamedProfiles = [.. _settings.NamedProfiles, imported]);
        SelectProfile(name);
        Tr.Show(this, $"Profil „{name}“ importiert" +
            (imported.Programs.Count > 0 ? $" – aktiv bei: {string.Join(", ", imported.Programs)}." : "."), Text);
    }

    private void SavePrograms()
    {
        if (_loading || _mapping.Profile is not { } profile)
            return;
        var programs = _programs.Text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(p => p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? p : p + ".exe")
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _programs.Modified = false;
        if (programs.SequenceEqual(profile.Programs))
            return;
        Apply(() => _mapping.ReplaceProfile(profile, profile with { Programs = programs }));
        _loading = true;
        _programs.Text = string.Join(", ", programs);
        _loading = false;
    }

    private void AddProgram()
    {
        using var dialog = new OpenFileDialog
        {
            Title = Tr.T("Spiel oder Programm wählen"), Filter = Tr.T("Programme (*.exe)|*.exe"),
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        };
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return;
        var exe = Path.GetFileName(dialog.FileName);
        _programs.Text = string.IsNullOrWhiteSpace(_programs.Text) ? exe : $"{_programs.Text}, {exe}";
        SavePrograms();
    }

    // ---------- Übernehmen ----------

    /// <summary>
    /// Flick-Stick einstellen (wie JoyShockMapper): 3 s Zeit, ins Spiel zu wechseln, dann eine volle Drehung
    /// (eingestellte Counts) über 0,5 s als Mausbewegung. Dreht die Kamera genau einmal, stimmt der Wert.
    /// </summary>
    private async Task FlickTestAsync()
    {
        _flickTest.Enabled = false;
        try
        {
            for (int s = 3; s > 0; s--)
            {
                _flickTest.Text = Tr.T($"Ins Spiel wechseln … {s}");
                await Task.Delay(1000);
            }
            _flickTest.Text = Tr.T("Dreht …");
            int total = _settings.FlickCountsPer360, steps = 50, sent = 0;
            for (int i = 1; i <= steps; i++)
            {
                int target = total * i / steps;
                WindowsInput.MoveMouse(target - sent, 0);
                sent = target;
                await Task.Delay(10);
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                _flickTest.Text = Tr.T("Testdrehung (360°)");
                _flickTest.Enabled = true;
            }
        }
    }

    private void SetOutput(OutputMode mode)
    {
        if (_loading || _settings.OutputMode == mode)
            return;
        _settings.OutputMode = mode;
        _changed(true);
    }

    private void SetLayout(FaceButtonLayout layout)
    {
        if (_loading)
            return;
        _settings.Layout = layout;
        _changed(false);
        _mapping.Refresh(); // „Standard: …“ neu beschriften
    }

    /// <summary>Widget-Optionen nur bedienbar, solange das Widget eingeschaltet ist.</summary>
    private void EnableWidgetRows() =>
        _widgetOnTop.Enabled = _widgetCompact.Enabled = _widgetOpacity.Enabled = _widget.Checked;

    private void Apply(Action change, bool output = false)
    {
        if (_loading)
            return;
        change();
        _changed(output);
    }

    /// <summary>
    /// Wert für <see cref="Settings.Theme"/> zum Eintrag der Auswahl (Dunkel, Hell, Wie Windows). „Dunkel“ wird
    /// ausdrücklich gespeichert: null heißt „nie gewählt“ – nur dann darf der Installer einmalig vorgeben.
    /// </summary>
    internal static string ThemeMode(int selectedIndex) => selectedIndex switch { 1 => "light", 2 => "system", _ => "dark" };

    /// <summary>Darstellung wechseln: speichern und das Fenster in der neuen Darstellung neu öffnen.</summary>
    private void ChangeTheme()
    {
        if (_loading)
            return;
        string mode = ThemeMode(_themeMode.SelectedIndex);
        string? scheme = _scheme.SelectedIndex == 0 ? null : _scheme.SelectedId; // erstes Schema = Standard, nicht speichern
        if (mode == _settings.Theme && _transparency.Checked == _settings.Transparency && scheme == _settings.ColorScheme)
            return;
        _settings.Theme = mode;
        _settings.Transparency = _transparency.Checked;
        _settings.ColorScheme = scheme;
        _changed(false);
        Theme.Init(mode, _transparency.Checked, scheme);
        Reopen();
    }

    /// <summary>
    /// Wert für <see cref="Settings.Language"/> zum Eintrag der Sprachliste. „Automatisch“ wird wie „Dunkel“
    /// ausdrücklich gespeichert („auto“): null heißt „nie gewählt“ – nur dann darf der Installer vorgeben.
    /// </summary>
    internal static string LanguageCode(int selectedIndex) =>
        selectedIndex >= 0 && selectedIndex < LanguageCodes.Length ? LanguageCodes[selectedIndex] : LanguageCodes[0];

    /// <summary>Sprache wechseln: speichern und das Fenster in der neuen Sprache neu öffnen.</summary>
    private void ChangeLanguage()
    {
        if (_loading)
            return;
        string language = LanguageCode(_language.SelectedIndex);
        if (language == _settings.Language)
            return;
        _settings.Language = language;
        _changed(false);
        Tr.Init(language);
        Reopen();
    }

    /// <summary>Fenster schließen; die App öffnet es über das Signal sofort neu (auf derselben Seite).</summary>
    private void Reopen() =>
        BeginInvoke(() =>
        {
            ReopenPage = _page;
            Close();
            Program.ShowSignal?.Set();
        });

    /// <summary>Prüfhilfe: Fenster zeigen, ohne den Fokus zu übernehmen (Tastatureingaben bleiben beim Benutzer).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal bool ShowInactive { get; init; }

    protected override bool ShowWithoutActivation => ShowInactive || base.ShowWithoutActivation;

    /// <summary>Seite, auf der ein neu geöffnetes Fenster starten soll (nach Sprach-/Darstellungswechsel).</summary>
    public static int? ReopenPage { get; set; }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e); // hier hat WinForms Größe und Mindestgröße schon auf die Skalierung des Bildschirms gebracht
        if (UiForm.Offscreen)
            return;
        // Bei hoher Skalierung (z. B. 150 % auf Full HD) wäre das Fenster größer als der Bildschirm: auf den
        // Arbeitsbereich (ohne Taskleiste) begrenzen und mittig setzen.
        var area = Screen.FromPoint(Cursor.Position).WorkingArea;
        int width = Math.Min(Width, area.Width - 24), height = Math.Min(Height, area.Height - 24);
        MinimumSize = new Size(Math.Min(MinimumSize.Width, width), Math.Min(MinimumSize.Height, height));
        if (width != Width || height != Height)
        {
            Size = new Size(width, height);
            Location = new Point(area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2);
        }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (ReopenPage is { } page)
        {
            ReopenPage = null;
            ShowPage(page);
        }
    }

    /// <summary>Nach dem Neuladen der Datei (von außen geändert) alle Felder neu befüllen.</summary>
    public void ReloadValues()
    {
        if (IsDisposed)
            return;
        // Gerade getippte, noch nicht übernommene Programmliste nicht verlieren (z. B. Schalter im Tray-Menü umgelegt).
        string? typed = _programs.Modified && _mapping.Profile is not null ? _programs.Text : null;
        string? profile = _mapping.EditProfile;
        LoadValues();
        _mapping.Refresh();
        _overview.RefreshTuning();
        if (typed is not null && _mapping.EditProfile == profile)
        {
            _programs.Text = typed;
            _programs.SelectionStart = typed.Length;
            _programs.Modified = true;
        }
    }

    /// <summary>
    /// Standardwerte für „Alles auf Standard“: Bekannte Controller mit Namen, Art, Spielerplatz und Kopplungsdaten,
    /// Freigaben, gemessene Werte (Gyro, Sticks) sowie Darstellung und Sprache bleiben erhalten.
    /// </summary>
    internal static Settings DefaultsKeeping(Settings current) => new()
    {
        KnownControllers = current.KnownControllers,
        AllowedControllers = current.AllowedControllers,
        SingleJoyCons = current.SingleJoyCons,
        UprightJoyCons = current.UprightJoyCons,
        ControllerNames = current.ControllerNames,
        ControllerKinds = current.ControllerKinds,
        PlayerSlots = current.PlayerSlots,
        ImportedPairings = current.ImportedPairings,
        GyroCalibration = current.GyroCalibration,
        StickCalibrations = current.StickCalibrations,
        HiddenDevices = current.HiddenDevices,
        KeepVisible = current.KeepVisible,
        HidHideVersion = current.HidHideVersion,
        GamesSee = GameView.Automatic, // wie nach einer neuen Installation
        GameViewHintShown = current.GameViewHintShown,
        ConsoleHintShown = current.ConsoleHintShown,
        AutostartConfigured = current.AutostartConfigured,
        Theme = current.Theme,
        Transparency = current.Transparency,
        ColorScheme = current.ColorScheme,
        CompactCards = current.CompactCards,
        ShowControllerImages = current.ShowControllerImages,
        Language = current.Language,
    };

    private void ResetAll()
    {
        if (Tr.Show(this, "Alle Einstellungen und Tastenbelegungen auf Standard zurücksetzen?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        var before = ControllerManager.AccessOptions.Of(_settings);
        _settings.CopyFrom(DefaultsKeeping(_settings));
        _programs.Modified = false;
        _mapping.SelectProfile(null);
        ReloadValues();
        _changed(true); // auch eigene Ausgabearten je Controller sind zurückgesetzt – nur Abweichende werden neu angelegt
        _manager?.ApplyAccessOptions(before);
    }


    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _liveTimer.Dispose();
        _tips.Dispose();
        _mapping.Changed -= OnMappingChanged;
        base.OnFormClosed(e);
    }
}
