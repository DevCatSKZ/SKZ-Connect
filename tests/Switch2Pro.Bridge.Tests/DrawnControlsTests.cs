using System.ComponentModel;
using System.Drawing;
using System.Reflection;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Tests;

/// <summary>Selbst gezeichnete Bedienelemente: Bedienung, Angaben für Bildschirmleser, Neuzeichnen und Lesbarkeit.</summary>
[Collection(LanguageCollection.Name)]
public sealed class DrawnControlsTests : IDisposable
{
    private readonly string _language = Tr.Lang;
    private readonly string _scheme = Theme.ActiveScheme.Id;
    private readonly bool _dark = Theme.Dark;

    public DrawnControlsTests() => Tr.SetLanguage("de");

    public void Dispose()
    {
        Tr.SetLanguage(_language);
        Theme.Init(_dark ? "dark" : "light", false, _scheme);
    }

    private static void Sta(Action test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try { test(); }
            catch (Exception ex) { failure = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)));
        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    /// <summary>Geschützte Ereignismethode aufrufen (OnClick, OnKeyDown …), ohne ein Fenster zu zeigen.</summary>
    private static object? Call(object target, string method, params object[] args) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
            args.Select(a => a.GetType()).ToArray())!.Invoke(target, args);

    private static MouseEventArgs Mouse(MouseButtons button) => new(button, 1, 5, 5, 0);

    [Fact]
    public void OnlyLeftClicksAndKeysTriggerAndFastClicksAreNotSwallowed() => Sta(() =>
    {
        using var toggle = new ToggleSwitch();
        Call(toggle, "OnClick", Mouse(MouseButtons.Right));
        Assert.False(toggle.Checked);
        Call(toggle, "OnClick", Mouse(MouseButtons.Left));
        Assert.True(toggle.Checked);
        Call(toggle, "OnClick", EventArgs.Empty);
        Assert.False(toggle.Checked);

        using var button = new GlyphButton("Test");
        using var sub = new NavSubItem("Test", null);
        using var row = new SettingRow("Test", null, null) { Navigates = true };
        foreach (var control in new Control[] { button, sub, row })
        {
            int clicks = 0;
            control.Click += (_, _) => clicks++;
            Call(control, "OnClick", Mouse(MouseButtons.Right));
            Assert.Equal(0, clicks);
            Call(control, "OnClick", Mouse(MouseButtons.Left));
            Assert.Equal(1, clicks);
        }
        foreach (var control in new Control[] { toggle, button, sub, row })
            Assert.False((bool)Call(control, "GetStyle", ControlStyles.StandardDoubleClick)!, control.GetType().Name);

        int selected = 0;
        using var nav = new NavItem("Test", Glyph.Gamepad, () => selected++);
        Call(nav, "OnMouseDown", Mouse(MouseButtons.Right));
        Assert.Equal(0, selected);
        Call(nav, "OnMouseDown", Mouse(MouseButtons.Left));
        Assert.Equal(1, selected);
    });

    [Fact]
    public void NavigatingRowWorksWithTheKeyboard() => Sta(() =>
    {
        using var plain = new SettingRow("Test", null, null);
        Assert.False(plain.TabStop);
        using var row = new SettingRow("Test", null, null) { Navigates = true };
        Assert.True(row.TabStop);
        int clicks = 0;
        row.Click += (_, _) => clicks++;
        Call(row, "OnKeyDown", new KeyEventArgs(Keys.Enter));
        Call(row, "OnKeyDown", new KeyEventArgs(Keys.Space));
        Call(row, "OnKeyDown", new KeyEventArgs(Keys.A));
        Assert.Equal(2, clicks);
    });

    [Fact]
    public void ScreenReadersGetRoleNameStateAndValue() => Sta(() =>
    {
        Tr.SetLanguage("en");
        var toggle = new ToggleSwitch { Checked = true };
        using var row = new SettingRow("Vibration", null, toggle);
        var a = toggle.AccessibilityObject;
        Assert.Equal(AccessibleRole.CheckButton, a.Role);
        Assert.Equal(Tr.T("Vibration"), a.Name);
        Assert.Equal(Tr.T("Ein"), a.Value);
        Assert.True(a.State.HasFlag(AccessibleStates.Checked));
        a.DoDefaultAction();
        Assert.False(toggle.Checked);
        Assert.False(a.State.HasFlag(AccessibleStates.Checked));

        var combo = new ComboBox();
        using var comboRow = new SettingRow("Sprache", null, combo);
        Assert.Equal(Tr.T("Sprache"), combo.AccessibilityObject.Name);

        using var segmented = new Segmented("Quer", "Hochkant");
        var list = segmented.AccessibilityObject;
        Assert.Equal(2, list.GetChildCount());
        Assert.Equal(Tr.T("Hochkant"), list.GetChild(1)!.Name);
        Assert.Equal(AccessibleRole.RadioButton, list.GetChild(1)!.Role);
        Assert.False(list.GetChild(1)!.State.HasFlag(AccessibleStates.Checked));
        list.GetChild(1)!.DoDefaultAction();
        Assert.Equal(1, segmented.SelectedIndex);
        Assert.True(list.GetChild(1)!.State.HasFlag(AccessibleStates.Checked));

        using var icon = new GlyphButton("", Glyph.Undo) { AccessibleName = "Zurück" };
        Assert.Equal(AccessibleRole.PushButton, icon.AccessibilityObject.Role);
        Assert.Equal("Zurück", icon.AccessibilityObject.Name);
    });

    /// <summary>Tastenbelegung: jede Zeile nennt Taste und Funktion, ihre Knöpfe sind einzeln erreichbar.</summary>
    [Fact]
    public void MappingRowsAreReadable() => Sta(() =>
    {
        var settings = new Settings { Profiles = new() { [ControllerKind.Pro2] = new() { [ProButtons.A] = "Key:Ctrl+C" } } };
        using var editor = new MappingEditor(new MappingContext(() => settings, () => { }, () => null), ControllerKind.Pro2) { Width = 900 };
        static IEnumerable<Control> All(Control c) => c.Controls.Cast<Control>().SelectMany(All).Prepend(c);
        var rows = All(editor).Where(c => c.GetType().Name == "MapRow").Select(c => c.AccessibilityObject).ToList();
        Assert.NotEmpty(rows);
        Assert.All(rows, r => Assert.StartsWith(r.Name + ": ", r.GetChild(0)!.Name));
        var own = Assert.Single(rows, r => r.GetChildCount() == 3); // nur sie lässt sich zurücksetzen
        Assert.Contains("C", own.GetChild(0)!.Name);
        own.GetChild(2)!.DoDefaultAction();
        Assert.False(settings.Profiles.GetValueOrDefault(ControllerKind.Pro2)?.ContainsKey(ProButtons.A) ?? false);
    });

    [Fact]
    public void SchemesAndStatusAreReadable() => Sta(() =>
    {
        using var schemes = new SchemePicker();
        Assert.Equal(Theme.Schemes.Length, schemes.AccessibilityObject.GetChildCount());
        schemes.AccessibilityObject.GetChild(1)!.DoDefaultAction();
        Assert.Equal(1, schemes.SelectedIndex);
        Assert.Equal(Theme.Schemes[1].Name, schemes.AccessibilityObject.Value);

        using var status = new StatusBand();
        status.SetTiles([new(Glyph.Gamepad, "Verbunden", "2 / 8"), new(Glyph.Bluetooth, "Bluetooth", "bereit")]);
        Assert.Equal("Verbunden: 2 / 8, Bluetooth: bereit", status.AccessibilityObject.Name);
    });

    /// <summary>Schmales Fenster oder hohe Skalierung: Die Kacheln brechen um, keine wird abgeschnitten.</summary>
    [Fact]
    public void SchemePickerWrapsToTheAvailableWidth() => Sta(() =>
    {
        using var schemes = new SchemePicker();
        var full = schemes.Size;
        using var row = new SettingRow("Farbschema", null, schemes, Glyph.Palette);
        row.Size = new Size(full.Width * 2 / 3, row.HeightFor(full.Width * 2 / 3));
        row.PerformLayout();
        Assert.True(schemes.Width < full.Width);
        Assert.True(schemes.Height > full.Height);
        Assert.InRange(schemes.Right, 1, row.Width);
        Assert.InRange(schemes.Bottom, 1, row.Height);
        row.Size = new Size(full.Width * 2, row.HeightFor(full.Width * 2));
        row.PerformLayout();
        Assert.Equal(full, schemes.Size);
    });

    [Fact]
    public void TextFieldKeepsThePositionOfItsBox() => Sta(() =>
    {
        var box = new TextBox { Location = new Point(12, 40), Width = 300 };
        using var field = new TextField(box);
        Assert.Equal(new Point(12, 40), field.Location);
    });

    [Fact]
    public void InputViewRepaintsOnlyWhenThePictureChanges() => Sta(() =>
    {
        using var view = new InputView { Size = new Size(290, 215) };
        _ = view.Handle;
        int count = 0;
        view.Invalidated += (_, _) => count++;
        int Repaints(Action action)
        {
            count = 0;
            action();
            return count;
        }
        void Paint()
        {
            using var bitmap = new Bitmap(view.Width, view.Height);
            view.DrawToBitmap(bitmap, view.ClientRectangle);
        }
        void Show(ProButtons buttons = ProButtons.None, float x = 0)
        {
            var input = new PadInput { Kind = ControllerKind.Pro2, Buttons = buttons, LeftX = x };
            view.Show(input, Mapping.ToGamepad(input, new Settings()));
        }
        Show();
        Paint();
        Assert.Equal(0, Repaints(() => Show()));
        Assert.True(Repaints(() => Show(ProButtons.A)) > 0);
        Assert.True(Repaints(() => view.PlayerIndex = 2) > 0);
        Assert.Equal(0, Repaints(() => view.PlayerIndex = 2));
        Assert.True(Repaints(() => view.SetColors(0x102030, null, null)) > 0);

        // Stickkappe gleitet nach: weiter zeichnen, bis sie angekommen ist – dann Ruhe.
        Show(x: 0.5f);
        Paint();
        Show(x: 1f);
        Paint();
        Assert.True(Repaints(() => Show(x: 1f)) > 0);
        for (int i = 0; i < 30; i++)
        {
            Show(x: 1f);
            Paint();
        }
        Assert.Equal(0, Repaints(() => Show(x: 1f)));

        InputView.JoyConPart[] Part(ProButtons buttons) =>
            [new(ControllerKind.JoyCon2Left, new ControllerState { Buttons = buttons }, DeviceCalibration.Default, new ControllerInfo(), false)];
        var pad = new PadInput { Kind = ControllerKind.JoyCon2Left };
        Assert.True(Repaints(() => view.ShowJoyCons(Part(ProButtons.None), pad)) > 0);
        Paint();
        Assert.Equal(0, Repaints(() => view.ShowJoyCons(Part(ProButtons.None), pad)));
        Assert.True(Repaints(() => view.ShowJoyCons(Part(ProButtons.Up), pad)) > 0);

        Paint();
        Theme.Init(Theme.Dark ? "light" : "dark", false, Theme.ActiveScheme.Id);
        Assert.True(Repaints(() => view.ShowJoyCons(Part(ProButtons.Up), pad)) > 0);
    });

    [Fact]
    public void InputViewTextDoesNotGrowWithTheDpiOfTheScreen() => Sta(() =>
    {
        foreach (var kind in new[] { ControllerKind.Pro2, ControllerKind.JoyCon2Left })
        {
            Color[] Render(float dpi)
            {
                using var view = new InputView { Size = new Size(290, 215) };
                var input = new PadInput { Kind = kind, Buttons = ProButtons.A | ProButtons.L };
                view.Show(input, Mapping.ToGamepad(input, new Settings()));
                using var bitmap = new Bitmap(view.Width, view.Height);
                bitmap.SetResolution(dpi, dpi);
                using (var g = Graphics.FromImage(bitmap))
                using (var e = new PaintEventArgs(g, view.ClientRectangle))
                    Call(view, "OnPaint", e);
                return (from y in Enumerable.Range(0, bitmap.Height) from x in Enumerable.Range(0, bitmap.Width) select bitmap.GetPixel(x, y)).ToArray();
            }
            Assert.True(Render(96).SequenceEqual(Render(192)), kind.ToString());
        }
    });

    [Fact]
    public void WidgetMenuOpensTheFirstTime() => Sta(() =>
    {
        using var widget = new ControllerWidget(null, () => new Settings(), () => { }, () => { });
        var e = new CancelEventArgs(cancel: true); // so meldet WinForms ein noch leeres Menü
        typeof(ToolStripDropDown).GetMethod("OnOpening", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(widget.ContextMenuStrip, [e]);
        Assert.False(e.Cancel);
        Assert.NotEmpty(widget.ContextMenuStrip!.Items);
    });

    [Fact]
    public void OverlayTakesTheFirstFreeSlot()
    {
        Assert.Equal(0, ConnectOverlay.FreeSlot([]));
        Assert.Equal(2, ConnectOverlay.FreeSlot([0, 1]));
        Assert.Equal(0, ConnectOverlay.FreeSlot([1])); // die obere ist schon weg
        Assert.Equal(1, ConnectOverlay.FreeSlot([0, 2]));
    }

    [Fact]
    public void BluetoothProblemAndHintAreBothTranslated()
    {
        const string problem = "Bluetooth nicht verfügbar: Zugriff verweigert";
        string hint = ControllerManager.AdapterHint(problem);
        foreach (string language in new[] { "en", "fr", "es", "it", "pl" })
        {
            Tr.SetLanguage(language);
            Assert.NotEqual(hint, Tr.T(hint));
            Assert.Equal(Tr.T(problem) + " " + Tr.T(hint), Tr.T(problem + " " + hint));
        }
    }

    [Fact]
    public void PressedButtonsAreNamedLikeOnTheController()
    {
        IReadOnlyList<string> Names(ControllerKind kind) => ControllerOverview.PressedNames(
            new PadInput { Kind = kind, Buttons = ProButtons.B }, [FakeLink.Create(kind)]);
        Assert.Equal(["B"], Names(ControllerKind.Pro2));
        Assert.Equal(["A"], Names(ControllerKind.XboxController));
        Assert.Equal(["Kreuz"], Names(ControllerKind.DualSense));
        Assert.Empty(ControllerOverview.PressedNames(null, []));
    }

    [Theory]
    [InlineData(ControllerKind.JoyCon1Left, ProButtons.Plus, "−")]
    [InlineData(ControllerKind.JoyCon2Right, ProButtons.Plus, "+")]
    [InlineData(ControllerKind.Pro2, ProButtons.Minus, "−")]
    [InlineData(ControllerKind.Pro1, ProButtons.Plus, "+")]
    [InlineData(ControllerKind.GameCube2, ProButtons.Plus, "START/PAUSE")]
    [InlineData(ControllerKind.NesController, ProButtons.Minus, "SELECT")]
    [InlineData(ControllerKind.N64Controller, ProButtons.Plus, "START")]
    [InlineData(ControllerKind.MegaDrive, ProButtons.Minus, "MODE")]
    [InlineData(ControllerKind.Gamepad, ProButtons.Plus, "START")]
    public void PlusAndMinusAreNamedLikeOnTheController(ControllerKind kind, ProButtons button, string name) =>
        Assert.Equal(name, ControllerOverview.ButtonName(button, kind));

    [Fact]
    public void SelectedListEntriesAreReadableInEveryScheme()
    {
        foreach (var scheme in Theme.Schemes)
            foreach (string mode in new[] { "dark", "light" })
            {
                Theme.Init(mode, false, scheme.Id);
                Assert.True(Theme.Contrast(Theme.SelectionText, Theme.Accent) >= 4.5f, $"{scheme.Id}/{mode}");
            }
    }
}

/// <summary>Verbindung, von der nur die Art bekannt ist.</summary>
internal class FakeLink : DispatchProxy
{
    private ControllerKind _kind;

    public static IControllerLink Create(ControllerKind kind)
    {
        var link = Create<IControllerLink, FakeLink>();
        ((FakeLink)(object)link)._kind = kind;
        return link;
    }

    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        method?.Name == "get_Kind" ? _kind : throw new NotSupportedException(method?.Name);
}
