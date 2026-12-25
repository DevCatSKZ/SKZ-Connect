using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>
/// Leiste „Spieler-Reihenfolge“ über den Controller-Karten: je verbundenem Spieler ein Chip (Nummer, Name, ‹ ›).
/// Spieler 1 ist für Windows, Steam und Spiele der erste Controller – mit den Pfeilen lässt sich festlegen, welcher
/// Controller das ist. Umsortieren übernimmt <see cref="ControllerManager.MovePlayer"/> (legt die virtuellen
/// Controller in neuer Reihenfolge an und merkt sich die Plätze).
/// </summary>
internal sealed class PlayerOrderBar : Control, ISelfTranslating, IExtraTexts
{
    // Maße in der aktuellen Skalierung; die Chiphöhe wächst mindestens mit der Schrift.
    private static int S(int v) => UiScale.Px(v);
    private static int Pad => S(12);
    private static int ChipH => Math.Max(S(34), TextRenderer.MeasureText("Ag", UiFonts.Body).Height + S(12));
    private static int Gap => S(8);
    private static int Arrow => S(24);
    private static int CaptionGap => S(6);
    private static int Circle => S(24);
    private const string Caption = "Spieler-Reihenfolge – Spieler 1 ist für Windows, Steam und Spiele der erste Controller. Mit ‹ › umsortieren.";

    private readonly Action<Player, int> _move;
    private List<(Player Player, string Name)> _players = [];
    private int _focus;
    private Rectangle? _hover;
    private string _signature = "";

    public PlayerOrderBar(Action<Player, int> move)
    {
        _move = move;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint
                 | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Dock = DockStyle.Top;
        BackColor = Theme.Backdrop;
        TabStop = true; // unsichtbar (weniger als zwei Spieler) wird sie von selbst übersprungen
    }

    public IEnumerable<string> ExtraTexts => [Caption];

    /// <summary>Spieler in Reihenfolge setzen; zeichnet nur bei Änderungen neu.</summary>
    public void SetPlayers(IReadOnlyList<Player> players, Settings settings)
    {
        var list = players.OrderBy(p => p.Index).Select(p => (p, Tr.T(p.DisplayName(settings)))).ToList();
        string signature = string.Join("|", list.Select(x => $"{x.Item1.Index}:{x.Item2}"));
        // Auch die Spieler selbst vergleichen: Zwei gleichnamige Controller ergeben nach dem Tausch dieselbe Signatur.
        if (signature == _signature && list.Select(x => x.p).SequenceEqual(_players.Select(x => x.Player)))
            return;
        _signature = signature;
        _players = list;
        UpdateHeight();
        Invalidate();
    }

    /// <summary>Einzelansicht eines Controllers: Leiste ausblenden, solange nur eine Karte gezeigt wird.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Filtered
    {
        get => _filtered;
        set
        {
            if (_filtered == value)
                return;
            _filtered = value;
            UpdateHeight();
        }
    }

    private bool _filtered;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateHeight();
    }

    private int ChipWidth(string name) =>
        S(10) + Circle + S(8) + Math.Min(S(260), TextRenderer.MeasureText(name, UiFonts.Body).Width) + S(8) + 2 * Arrow + S(6);

    /// <summary>Kleinste Chipbreite, ab der umgebrochen wird (lange Namen werden dann gekürzt).</summary>
    private static int MinChip => S(250);

    /// <summary>Chips in möglichst wenigen, gleich vollen Zeilen anordnen (8 Spieler: 2 × 4 statt 3 + 3 + 2). Alle gleich
    /// breit – die breiteste nötige Breite, höchstens so viel, wie in eine Zeile passt; sieht ruhiger aus.</summary>
    private List<Rectangle> Arrange(int width, out int height)
    {
        var rects = new List<Rectangle>();
        int top = S(12) + TextRenderer.MeasureText(Tr.T(Caption), UiFonts.Small, new Size(Math.Max(S(100), width - 2 * Pad), 0),
            TextFormatFlags.WordBreak).Height + CaptionGap;
        int count = _players.Count, avail = Math.Max(MinChip, width - 2 * Pad);
        int maxColumns = Math.Max(1, (avail + Gap) / (MinChip + Gap));
        int rows = Math.Max(1, (count + maxColumns - 1) / maxColumns);
        int columns = Math.Max(1, (count + rows - 1) / rows);
        int natural = count > 0 ? _players.Max(p => ChipWidth(p.Name)) : 0;
        int w = Math.Min(natural, (avail - (columns - 1) * Gap) / columns);
        for (int i = 0; i < count; i++)
            rects.Add(new Rectangle(Pad + i % columns * (w + Gap), top + i / columns * (ChipH + Gap), w, ChipH));
        height = top + rows * (ChipH + Gap) - Gap + S(6);
        return rects;
    }

    private void UpdateHeight()
    {
        if (_players.Count < 2 || _filtered)
        {
            Visible = false;
            return;
        }
        Arrange(Width, out int h);
        Visible = true;
        if (Height != h)
            Height = h;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        var p = Theme.Current;
        g.Clear(Theme.Backdrop);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var focused = Focused && ShowFocusCues && Hits() is { Count: > 0 } hits ? hits[Math.Min(_focus, hits.Count - 1)].Rect : (Rectangle?)null;
        var rects = Arrange(Width, out _);
        TextRenderer.DrawText(g, Tr.T(Caption), UiFonts.Small, new Rectangle(Pad, S(12), Width - 2 * Pad, rects.FirstOrDefault().Y - S(12)),
            p.TextMuted, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix);
        for (int i = 0; i < _players.Count; i++)
        {
            var (player, name) = _players[i];
            var r = rects[i];
            var chip = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
            using (var path = Theme.RoundedRect(chip, S(7)))
            {
                using var fill = new SolidBrush(p.Surface);
                g.FillPath(fill, path);
                // Spieler 1 (für Windows/Steam der erste Controller): Rand im Neon-Verlauf.
                using var border = i == 0 ? (Brush)Theme.LineBrush(chip) : new SolidBrush(p.Border);
                using var pen = new Pen(border, i == 0 ? 1.5f : 1f);
                g.DrawPath(pen, path);
            }
            // Spielernummer im Kreis (Spieler 1 im Neon-Verlauf)
            var circle = new Rectangle(r.X + S(10), r.Y + (ChipH - Circle) / 2, Circle, Circle);
            Theme.PaintPlayerBadge(g, circle, player.Index, UiFonts.Strong);
            int textX = circle.Right + S(8), textW = r.Right - S(6) - 2 * Arrow - S(8) - textX;
            TextRenderer.DrawText(g, name, UiFonts.Body, new Rectangle(textX, r.Y, textW, ChipH), p.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            // ‹ › – mit dem Nachbarn tauschen
            DrawArrow(g, LeftArrow(r), "‹", i > 0);
            DrawArrow(g, RightArrow(r), "›", i < _players.Count - 1);
        }
        if (focused is { } f)
            using (var path = Theme.RoundedRect(f, S(5)))
            using (var pen = new Pen(p.Text, 1.5f))
                g.DrawPath(pen, path);
    }

    private static Rectangle LeftArrow(Rectangle chip) => new(chip.Right - S(6) - 2 * Arrow, chip.Y + (ChipH - Arrow) / 2, Arrow, Arrow);
    private static Rectangle RightArrow(Rectangle chip) => new(chip.Right - S(6) - Arrow, chip.Y + (ChipH - Arrow) / 2, Arrow, Arrow);

    /// <summary>Pfeile, die etwas tun (nicht ‹ beim ersten und › beim letzten Spieler), in Lesereihenfolge.</summary>
    private List<(Rectangle Rect, Player Player, int Target, string Name)> Hits()
    {
        var hits = new List<(Rectangle, Player, int, string)>();
        var rects = Arrange(Width, out _);
        for (int i = 0; i < _players.Count; i++)
        {
            var (player, name) = _players[i];
            if (i > 0)
                hits.Add((LeftArrow(rects[i]), player, _players[i - 1].Player.Index, name));
            if (i < _players.Count - 1)
                hits.Add((RightArrow(rects[i]), player, _players[i + 1].Player.Index, name));
        }
        return hits;
    }

    // ---------- Tastatur und Bildschirmleser ----------

    /// <summary>Je Pfeil ein Knopf „Name: Spieler N“ – der Platz, auf den er den Controller setzt.</summary>
    protected override AccessibleObject CreateAccessibilityInstance() =>
        new UiListAccessible(this, AccessibleRole.Grouping, AccessibleRole.PushButton,
            () => Hits().Select((h, i) => new UiAccessItem($"{h.Name}: {Tr.T($"Spieler {h.Target + 1}")}", h.Rect, i == _focus,
                () => _move(h.Player, h.Target))).ToList()) { Label = () => Caption };

    protected override bool IsInputKey(Keys keyData) => keyData is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        var hits = Hits();
        if (hits.Count == 0)
            return;
        _focus = Math.Min(_focus, hits.Count - 1);
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Right:
                _focus = Math.Clamp(_focus + (e.KeyCode == Keys.Left ? -1 : 1), 0, hits.Count - 1);
                Invalidate();
                AccessibilityNotifyClients(AccessibleEvents.Focus, _focus);
                break;
            case Keys.Space or Keys.Enter:
                _move(hits[_focus].Player, hits[_focus].Target);
                break;
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
        AccessibilityNotifyClients(AccessibleEvents.Focus, _focus);
    }

    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    private void DrawArrow(Graphics g, Rectangle r, string glyph, bool enabled)
    {
        var p = Theme.Current;
        if (enabled && _hover == r)
            using (var path = Theme.RoundedRect(r, S(5)))
            using (var back = new SolidBrush(p.SurfaceHover))
                g.FillPath(back, path);
        TextRenderer.DrawText(g, glyph, UiFonts.Subtitle, r, enabled ? p.Text : Theme.Blend(p.Surface, p.TextMuted, 0.4f),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Rectangle? hit = Hits().FirstOrDefault(h => h.Rect.Contains(e.Location)).Rect is { IsEmpty: false } r ? r : null;
        if (hit == _hover)
            return;
        _hover = hit;
        Cursor = hit is null ? Cursors.Default : Cursors.Hand;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = null;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        foreach (var (rect, player, target, _) in Hits())
            if (rect.Contains(e.Location))
            {
                _move(player, target);
                return;
            }
    }
}
