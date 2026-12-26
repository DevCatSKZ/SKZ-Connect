using System.Drawing;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>
/// Seite „Was sehen Spiele?“: ob Spiele das Original oder den virtuellen Controller bekommen, was sie gerade wirklich sehen
/// (doppelte mit einem Klick beheben), welche Controller sich von selbst verbinden und ob ähnliche Programme stören.
/// </summary>
internal sealed class GameViewPage : ScrollPage
{
    private const string AutoText =
        "Automatisch: Was Steam selbst kennt (Switch-1-Controller, DualShock 4, DualSense und viele andere), bleibt im Original. Switch-2- und Wii-Controller, " +
        "eigene Belegungen und Werte bekommen den virtuellen Controller. Spiele ohne Steam sehen Originale oft nicht: Dafür " +
        "„Virtueller Controller“ wählen oder ein Profil mit eigener Ausgabe anlegen.";

    private readonly ControllerManager? _manager;
    private readonly Func<Settings> _settings;
    private readonly Action _save;
    private readonly Segmented _view = new("Automatisch", "Virtueller Controller", "Original");
    private readonly ToggleSwitch _warn = new();
    private readonly GlyphButton _fix = new("Beheben", Glyph.Check, accent: true) { Enabled = false };
    private readonly SettingRow _status, _programs;
    private readonly SettingsGroup _seen, _connect;
    private bool _loading, _reading, _fixing;
    private long _readAt;
    private string _seenSig = "\u0001", _connectSig = "\u0001";
    private List<int> _duplicates = [];

    public GameViewPage(ControllerManager? manager, Func<Settings> settings, Action save)
    {
        _manager = manager;
        _settings = settings;
        _save = save;
        Content.Controls.Add(new Heading("Was sehen Spiele?", page: true, "Welche Controller Spiele und Steam gerade finden und welche sich von selbst verbinden."));
        AddGroup("Original oder virtuell",
            Row("Spiele sehen", AutoText, _view, Glyph.Eye));
        _status = Row("Kein Controller sichtbar", null, _fix, Glyph.Info);
        _seen = AddGroup("Das sehen Spiele gerade", _status);
        _connect = AddGroup("Automatisch verbinden", new SettingRow("Welche Controller sich von selbst verbinden",
            "Gilt beim Start von Windows und SKZ Connect und bei jedem Tastendruck. Ausgeschaltete Controller warten auf „Jetzt verbinden“. " +
            "Switch-2-Controller verbinden sich auch mit der SYNC-Taste.", null, Glyph.Info));
        _programs = new SettingRow("Kein ähnliches Programm läuft",
            "DS4Windows, BetterJoy, reWASD und andere machen aus demselben Controller ebenfalls einen virtuellen. Dann erscheint er doppelt.", null, Glyph.Layers);
        AddGroup("Ähnliche Programme", _programs,
            Row("Vor ähnlichen Programmen warnen", "Meldung, sobald eines davon neben SKZ Connect läuft.", _warn, Glyph.Warning));

        _view.SelectedIndexChanged += (_, _) =>
        {
            if (_loading)
                return;
            _settings().GamesSee = _view.SelectedIndex switch { 1 => GameView.Virtual, 2 => GameView.Original, _ => GameView.Automatic };
            _save();
            _manager?.ApplyGameView(retry: true);
            _readAt = 0;
        };
        _warn.CheckedChanged += (_, _) =>
        {
            if (_loading)
                return;
            _settings().WarnSimilarPrograms = _warn.Checked;
            _save();
        };
        _fix.Click += async (_, _) => await FixAsync();
        Reload();
    }

    private static SettingRow Row(string title, string? description, Control content, string glyph)
    {
        content.BackColor = Theme.Current.Surface;
        return new SettingRow(title, description, content, glyph);
    }

    /// <summary>Werte aus den Einstellungen neu einlesen.</summary>
    public void Reload()
    {
        _loading = true;
        _view.SelectedIndex = _settings().GamesSee switch { GameView.Virtual => 1, GameView.Original => 2, _ => 0 };
        _warn.Checked = _settings().WarnSimilarPrograms;
        _loading = false;
        FillConnect();
    }

    /// <summary>Anzeige auffrischen, solange die Seite offen ist (Geräteliste höchstens alle zwei Sekunden).</summary>
    public void UpdateView()
    {
        FillConnect();
        if (_reading || _fixing || Environment.TickCount64 - _readAt < 2000)
            return;
        ReadAsync().Forget("Was sehen Spiele?");
    }

    private async Task ReadAsync()
    {
        _reading = true;
        try
        {
            var settings = _settings();
            var players = _manager?.Players ?? [];
            var infos = players.Select(p => GameControllers.Describe(p, settings)).ToList();
            var reasons = players.GroupBy(p => p.Index).ToDictionary(g => g.Key, g => _manager!.ViewOf(g.First()).Reason);
            // Alles im Hintergrund: Geräteliste, HidHide und Prozessliste brauchen zusammen spürbar Zeit.
            var (seen, programs) = await Task.Run(async () => (await GameControllers.ReadAsync(infos), SimilarPrograms.Running()));
            if (IsDisposed)
                return;
            ShowSeen(seen, reasons);
            SetTitle(_programs, programs.Count == 0 ? "Kein ähnliches Programm läuft" : string.Join(", ", programs));
        }
        finally
        {
            _reading = false;
            _readAt = Environment.TickCount64;
        }
    }

    private static void SetTitle(SettingRow row, string title)
    {
        if (row.Text == title)
            return;
        row.Text = title;
        row.Invalidate();
    }

    internal static string Describe(SeenController seen, GameViewReason? reason) => seen.As switch
    {
        SeenAs.Virtual => (seen.Pad == OutputMode.DualShock4 ? "Virtueller DualShock 4 von SKZ Connect." : "Virtueller Xbox-360-Controller von SKZ Connect.")
            + reason switch
            {
                GameViewReason.NotSupported => " Windows und Steam kennen diesen Controller nicht.",
                GameViewReason.Switch2Cable => " Am Kabel kennt ihn nur Steam, und das nicht überall.",
                GameViewReason.NoSteam => " Steam ist nicht installiert, viele Spiele sähen das Original nicht.",
                GameViewReason.OwnSettings => " Eigene Belegung und Werte wirken nur so.",
                _ => "",
            },
        SeenAs.Original => "Original-Controller. SKZ Connect verwaltet ihn nur.",
        SeenAs.Duplicate => "Doppelt: das Original zusätzlich zum virtuellen Controller.",
        SeenAs.OtherProgram => "Virtueller Controller eines anderen Programms.",
        _ => "Wird von SKZ Connect nicht verwaltet.",
    };

    internal static string Summary(int seen, int duplicates) => duplicates switch
    {
        1 => "Ein Controller erscheint doppelt",
        > 1 => "Mehrere Controller erscheinen doppelt",
        _ => seen == 0 ? "Kein Controller sichtbar" : "Kein Controller erscheint doppelt",
    };

    internal void ShowSeen(IReadOnlyList<SeenController> seen, IReadOnlyDictionary<int, GameViewReason> reasons)
    {
        _duplicates = [.. seen.Where(s => s is { As: SeenAs.Duplicate, Player: not null }).Select(s => s.Player!.Value).Distinct()];
        _fix.Enabled = _duplicates.Count > 0;
        SetTitle(_status, Summary(seen.Count, _duplicates.Count));
        var rows = seen.Select(s => (Title: s.Player is { } p ? $"{p + 1} · {Tr.T(s.Name)}" : Tr.T(s.Name),
            Text: Describe(s, s.Player is { } i && reasons.TryGetValue(i, out var r) ? r : null), s.As)).ToList();
        string sig = string.Join('\u001f', rows);
        if (sig == _seenSig)
            return;
        _seenSig = sig;
        Rebuild(_seen, rows.Select(r => new SettingRow(r.Title, r.Text, null, r.As is SeenAs.Duplicate ? Glyph.Warning : Glyph.Gamepad)));
    }

    /// <summary>Alle Zeilen einer Gruppe außer der ersten ersetzen.</summary>
    private static void Rebuild(SettingsGroup group, IEnumerable<SettingRow> rows)
    {
        group.SuspendLayout();
        foreach (var old in group.Controls.Cast<Control>().Skip(1).ToList())
        {
            group.Controls.Remove(old);
            old.Dispose();
        }
        foreach (var row in rows)
            group.Controls.Add(row);
        Theme.ApplyControls(group);
        group.ResumeLayout(true);
        group.Parent?.PerformLayout();
    }

    private async Task FixAsync()
    {
        if (_manager is null || _duplicates.Count == 0 || !HidHide.OfferDownload(FindForm()))
            return;
        _fixing = true;
        _fix.Enabled = false;
        try
        {
            await _manager.FixDuplicatesAsync([.. _manager.Players.Where(p => _duplicates.Contains(p.Index))]);
            await Task.Delay(3000); // Neuanmelden abwarten, dann neu einlesen
        }
        finally
        {
            _fixing = false;
            _readAt = 0;
        }
    }

    // ---------- Automatisch verbinden ----------

    internal sealed record Known(string Address, string Name, bool Connected, bool Automatic);

    /// <summary>
    /// Controller, für die sich „von selbst verbinden“ einstellen lässt: verbundene, bekannte und schon ausgeschaltete. Xbox
    /// über XInput fehlt – dessen Verbindung gehört Windows.
    /// </summary>
    internal static List<Known> KnownFor(Settings settings, IEnumerable<(string Address, string Name)> connected)
    {
        var result = new Dictionary<string, Known>(StringComparer.OrdinalIgnoreCase);
        foreach (var (address, name) in connected)
            result.TryAdd(address, new(address, name, true, settings.ConnectsAutomatically(address)));
        foreach (string address in settings.ManualConnect.Keys.Concat(settings.ControllerKinds.Keys).Concat(settings.KnownControllers.Select(a => a.Trim())))
        {
            if (result.ContainsKey(address))
                continue;
            string? kind = settings.ControllerKinds.TryGetValue(address, out var k) && k != ControllerKind.XboxController ? k.DisplayName() : null;
            if (kind is null && settings.ControllerKinds.ContainsKey(address))
                continue; // Xbox
            string name = settings.NameFor(address) ?? settings.ManualConnect.GetValueOrDefault(address) ?? kind ?? "Controller";
            result[address] = new(address, name, false, settings.ConnectsAutomatically(address));
        }
        return [.. result.Values.OrderByDescending(k => k.Connected).ThenBy(k => k.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(k => k.Address)];
    }

    private readonly Dictionary<string, long> _requested = new(StringComparer.OrdinalIgnoreCase);

    private void FillConnect()
    {
        var settings = _settings();
        var connected = (_manager?.Players ?? []).SelectMany(p => p.Links).Where(l => l is not (XInputLink or DemoLink) && l.Address is not null)
            .Select(l => (l.Address!, settings.NameFor(l.Address) ?? l.ProductName ?? l.Kind.DisplayName()));
        var known = KnownFor(settings, connected);
        long now = Environment.TickCount64;
        string sig = string.Join('\u001f', known.Select(k => $"{k}{Waiting(k)}"));
        if (sig == _connectSig)
            return;
        _connectSig = sig;
        Rebuild(_connect, known.Select(ConnectRow));

        bool Waiting(Known k) => !k.Connected && _requested.TryGetValue(k.Address, out long until) && now < until;

        SettingRow ConnectRow(Known k)
        {
            var toggle = new ToggleSwitch { Checked = k.Automatic, BackColor = Theme.Current.Surface };
            toggle.CheckedChanged += (_, _) =>
            {
                _settings().SetConnectsAutomatically(k.Address, k.Name, toggle.Checked);
                _save();
                BeginInvoke(FillConnect);
            };
            var button = new GlyphButton("Jetzt verbinden", Glyph.Bluetooth) { Enabled = !k.Connected && !k.Automatic && _manager is not null };
            button.Click += (_, _) =>
            {
                _manager?.RequestConnect(k.Address);
                _requested[k.Address] = Environment.TickCount64 + ControllerManager.ConnectRequestMs;
                BeginInvoke(FillConnect);
            };
            var box = new Panel { BackColor = Theme.Current.Surface, Size = new Size(button.Width + UiScale.Px(12) + toggle.Width, Math.Max(button.Height, toggle.Height)) };
            button.Location = new Point(0, (box.Height - button.Height) / 2);
            toggle.Location = new Point(button.Width + UiScale.Px(12), (box.Height - toggle.Height) / 2);
            box.Controls.AddRange([button, toggle]);
            string state = k.Connected ? "Verbunden"
                : Waiting(k) ? "Jetzt am Controller eine Taste drücken (eine Minute lang)"
                : k.Automatic ? "Verbindet sich von selbst" : "Wartet auf „Jetzt verbinden“";
            return new SettingRow(k.Name, state, box, Glyph.Gamepad);
        }
    }
}
