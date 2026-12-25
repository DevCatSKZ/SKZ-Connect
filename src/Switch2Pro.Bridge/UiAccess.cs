using System.Drawing;

namespace Switch2Pro.Bridge;

/// <summary>Name, Rolle, Zustand und Wert der selbst gezeichneten Bedienelemente für Bildschirmleser (MSAA).</summary>
internal static class UiAccess
{
    /// <summary>Vorgelesener Name: eigener <see cref="Control.AccessibleName"/>, sonst die Aufschrift, sonst der Titel der
    /// Einstellungszeile, in der das Bedienelement steht (Schalter, Regler).</summary>
    public static string Name(Control control, string? text = null)
    {
        if (!string.IsNullOrEmpty(control.AccessibleName))
            return control.AccessibleName;
        if (!string.IsNullOrEmpty(text))
            return Tr.T(text);
        for (var p = control.Parent; p is not null; p = p.Parent)
            if (p is SettingRow row)
                return Tr.T(row.Text);
        return "";
    }

    /// <summary>Auswahl- und Eingabefelder von Windows kennen ihre Zeile nicht – ihnen den Titel als Namen geben.</summary>
    public static void NameInputs(Control control, string title)
    {
        if (control is ComboBox or TextBoxBase && string.IsNullOrEmpty(control.AccessibleName))
            control.AccessibleName = Tr.T(title);
        foreach (Control child in control.Controls)
            NameInputs(child, title);
    }

    /// <summary>Klick, der etwas auslösen darf: linke Maustaste oder Tastatur/Bildschirmleser (ohne Mausdaten).</summary>
    public static bool IsPrimary(EventArgs e) => e is not MouseEventArgs mouse || mouse.Button == MouseButtons.Left;
}

/// <summary>Beschreibung eines Bedienelements für Bildschirmleser; die Angaben kommen bei jeder Abfrage frisch.</summary>
internal class UiAccessible(Control owner, AccessibleRole role) : Control.ControlAccessibleObject(owner)
{
    private readonly Control _owner = owner;

    public Func<string?>? Label { get; init; }
    public Func<string?>? Details { get; init; }
    public Func<string?>? Reading { get; init; }
    public Func<AccessibleStates>? States { get; init; }
    public Action? Invoke { get; init; }

    public override AccessibleRole Role => _owner.AccessibleRole == AccessibleRole.Default ? role : _owner.AccessibleRole;

    public override string? Name
    {
        get => UiAccess.Name(_owner, Label?.Invoke());
        set => _owner.AccessibleName = value;
    }

    public override string? Description => _owner.AccessibleDescription ?? Details?.Invoke();

    public override string? Value
    {
        get => Reading?.Invoke() ?? "";
        set { }
    }

    public override AccessibleStates State => base.State | (States?.Invoke() ?? AccessibleStates.None);

    public override void DoDefaultAction()
    {
        if (_owner.Enabled)
            Invoke?.Invoke();
    }
}

/// <summary>Ein Feld eines Umschalters bzw. ein Reiter.</summary>
internal readonly record struct UiAccessItem(string Text, Rectangle Bounds, bool Selected, Action Select);

/// <summary>Bedienelement mit mehreren Feldern (Umschalter, Reiterleiste): jedes Feld ist einzeln erreichbar.</summary>
internal sealed class UiListAccessible(Control owner, AccessibleRole role, AccessibleRole itemRole, Func<IReadOnlyList<UiAccessItem>> items)
    : UiAccessible(owner, role)
{
    private readonly Control _control = owner;
    private readonly AccessibleRole _itemRole = itemRole;
    private readonly Func<IReadOnlyList<UiAccessItem>> _items = items;

    public override int GetChildCount() => _items().Count;

    public override AccessibleObject? GetChild(int index) =>
        index >= 0 && index < _items().Count ? new Item(this, index) : null;

    public override AccessibleObject? GetSelected()
    {
        var items = _items();
        for (int i = 0; i < items.Count; i++)
            if (items[i].Selected)
                return new Item(this, i);
        return null;
    }

    public override AccessibleObject? GetFocused() => _control.Focused ? GetSelected() ?? this : null;

    private sealed class Item(UiListAccessible list, int index) : AccessibleObject
    {
        private UiAccessItem? Data => list._items() is var items && index < items.Count ? items[index] : null;

        public override AccessibleObject Parent => list;
        public override AccessibleRole Role => list._itemRole;
        public override string? Name { get => Data?.Text; set { } }
        public override Rectangle Bounds => Data is { } d ? list._control.RectangleToScreen(d.Bounds) : Rectangle.Empty;

        public override AccessibleStates State
        {
            get
            {
                var state = AccessibleStates.Focusable | AccessibleStates.Selectable;
                if (!list._control.Enabled)
                    state |= AccessibleStates.Unavailable;
                if (Data is { Selected: true })
                {
                    state |= AccessibleStates.Selected;
                    if (list._itemRole == AccessibleRole.RadioButton)
                        state |= AccessibleStates.Checked;
                    if (list._control.Focused)
                        state |= AccessibleStates.Focused;
                }
                return state;
            }
        }

        public override void DoDefaultAction()
        {
            if (list._control.Enabled)
                Data?.Select();
        }

        public override void Select(AccessibleSelection flags)
        {
            if ((flags & AccessibleSelection.TakeFocus) != 0)
                list._control.Focus();
            if ((flags & AccessibleSelection.TakeSelection) != 0)
                DoDefaultAction();
        }
    }
}
