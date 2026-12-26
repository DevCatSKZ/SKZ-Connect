using System.ComponentModel;
using System.Drawing;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>Was eine Controller-Art kann (bestimmt, welche Einstellungen angeboten werden).</summary>
internal static class KindInfo
{
    public static bool HasSticks(ControllerKind k) =>
        k is not (ControllerKind.NesController or ControllerKind.SnesController or ControllerKind.MegaDrive);

    public static bool HasAnalogTriggers(ControllerKind k) =>
        k == ControllerKind.GameCube2 || k.HasTriggerButtons();

    public static bool HasRumble(ControllerKind k) =>
        k is not (ControllerKind.NesController or ControllerKind.SnesController or ControllerKind.MegaDrive);

    public static bool HasMotion(ControllerKind k) =>
        k is ControllerKind.Pro2 or ControllerKind.JoyCon2Left or ControllerKind.JoyCon2Right or ControllerKind.JoyConPair
            or ControllerKind.Pro1 or ControllerKind.JoyCon1Left or ControllerKind.JoyCon1Right or ControllerKind.WiiRemote
            or ControllerKind.DualShock4 or ControllerKind.DualSense
            or ControllerKind.Gamepad; // je nach Modell, siehe IControllerLink.HasMotion

    /// <summary>Alle Controller-Arten, für die sich eigene Belegungen und Werte festlegen lassen.</summary>
    public static readonly ControllerKind[] Configurable =
    [
        ControllerKind.Pro2, ControllerKind.JoyConPair, ControllerKind.JoyCon2Left, ControllerKind.JoyCon2Right,
        ControllerKind.GameCube2, ControllerKind.Pro1, ControllerKind.JoyCon1Left, ControllerKind.JoyCon1Right,
        ControllerKind.NesController, ControllerKind.SnesController, ControllerKind.N64Controller, ControllerKind.MegaDrive,
        ControllerKind.WiiRemote, ControllerKind.WiiUPro,
        ControllerKind.DualShock4, ControllerKind.DualSense, ControllerKind.XboxController, ControllerKind.Gamepad,
    ];
}

[Flags]
internal enum TuningParts
{
    Sticks = 1,
    Triggers = 2,
    Rumble = 4,
    GyroMouse = 8,
    All = Sticks | Triggers | Rumble | GyroMouse,
}

/// <summary>
/// Eigene Werte einer Controller-Art (Totzone, Kennlinie, Trigger, Vibration, Gyro-Maus). Ohne eigenen Wert gilt der
/// allgemeine; ↺ setzt zurück. Nur Einstellungen, die der Controller auch hat, werden gezeigt.
/// </summary>
internal sealed class TuningEditor : SettingsGroup
{
    private readonly Func<Settings> _settings;
    private readonly Action _save;
    private readonly List<Entry> _entries = [];
    private readonly ToolTip _tips = Theme.CreateToolTip();
    private ControllerKind _kind;
    private bool _loading;

    private sealed record Entry(
        SettingRow Row, Slider Slider, GlyphButton Reset, TuningParts Part,
        Func<Settings, ControllerKind, float?> Own, Func<Settings, float> General,
        Action<Settings, ControllerKind, float?> Set, float Scale, Func<int, string> Format);

    public TuningEditor(Func<Settings> settings, Action save, ControllerKind kind, TuningParts parts = TuningParts.All)
    {
        _settings = settings;
        _save = save;
        _kind = kind;
        static string Percent(int v) => $"{v} %";
        if (parts.HasFlag(TuningParts.Sticks))
        {
            Add("Stick-Totzone", Glyph.Stick, TuningParts.Sticks, 0, 30, 1, 100f, Percent,
                (s, k) => s.Deadzones.TryGetValue(k, out var d) ? d : null, s => s.StickDeadzone,
                (s, k, v) =>
                {
                    var map = new Dictionary<ControllerKind, float>(s.Deadzones);
                    if (v is { } x) map[k] = x; else map.Remove(k);
                    s.Deadzones = map;
                });
            Add("Stick-Kennlinie", Glyph.Sliders, TuningParts.Sticks, 50, 250, 5, 100f, v => v == 100 ? "linear" : $"{v / 100f:0.00}",
                (s, k) => s.Tuning.GetValueOrDefault(k)?.StickCurve, s => s.StickCurve,
                (s, k, v) => s.SetTuning(k, t => t with { StickCurve = v }));
        }
        if (parts.HasFlag(TuningParts.Triggers))
        {
            Add("Trigger-Totzone", Glyph.Gauge, TuningParts.Triggers, 0, 50, 1, 100f, Percent,
                (s, k) => s.Tuning.GetValueOrDefault(k)?.TriggerDeadzone, s => s.TriggerDeadzone,
                (s, k, v) => s.SetTuning(k, t => t with { TriggerDeadzone = v }));
            Add("Trigger voll gedrückt ab", Glyph.Gauge, TuningParts.Triggers, 50, 100, 1, 100f, Percent,
                (s, k) => s.Tuning.GetValueOrDefault(k)?.TriggerFullAt, s => s.TriggerFullAt,
                (s, k, v) => s.SetTuning(k, t => t with { TriggerFullAt = v }));
        }
        if (parts.HasFlag(TuningParts.Rumble))
            Add("Vibrationsstärke", Glyph.Vibrate, TuningParts.Rumble, 0, 100, 5, 100f, Percent,
                (s, k) => s.Tuning.GetValueOrDefault(k)?.RumbleStrength, s => s.RumbleStrength,
                (s, k, v) => s.SetTuning(k, t => t with { RumbleStrength = v }));
        if (parts.HasFlag(TuningParts.GyroMouse))
            Add("Gyro-Maus-Geschwindigkeit", Glyph.Mouse, TuningParts.GyroMouse, 2, 80, 1, 1f, v => $"{v}",
                (s, k) => s.Tuning.GetValueOrDefault(k)?.GyroMouseSpeed, s => s.GyroMouseSpeed,
                (s, k, v) => s.SetTuning(k, t => t with { GyroMouseSpeed = v }));
        Reload();
    }

    /// <summary>Werte eines Profils (<see cref="ProfileValues"/>) statt einer Controller-Art. Im Profil „Standard“ gesperrt.</summary>
    public TuningEditor(MappingContext context)
    {
        _settings = () => context.Settings;
        _save = context.Save;
        _profile = context;
        static string Percent(int v) => $"{v} %";
        Add("Stick-Totzone", Glyph.Stick, 0, 30, 1, 100f, Percent, v => v.StickDeadzone, s => s.StickDeadzone, (p, v) => p with { StickDeadzone = v });
        Add("Stick-Kennlinie", Glyph.Sliders, 50, 250, 5, 100f, v => v == 100 ? "linear" : $"{v / 100f:0.00}",
            v => v.StickCurve, s => s.StickCurve, (p, v) => p with { StickCurve = v });
        Add("Trigger-Totzone", Glyph.Gauge, 0, 50, 1, 100f, Percent, v => v.TriggerDeadzone, s => s.TriggerDeadzone, (p, v) => p with { TriggerDeadzone = v });
        Add("Trigger voll gedrückt ab", Glyph.Gauge, 50, 100, 1, 100f, Percent, v => v.TriggerFullAt, s => s.TriggerFullAt, (p, v) => p with { TriggerFullAt = v });
        Add("Vibrationsstärke", Glyph.Vibrate, 0, 100, 5, 100f, Percent, v => v.RumbleStrength, s => s.RumbleStrength, (p, v) => p with { RumbleStrength = v });
        Add("Gyro-Stick-Empfindlichkeit", Glyph.Rotate, 40, 600, 10, 1f, v => $"{v} °/s",
            v => v.GyroStickFullSpeed, s => s.GyroStickFullSpeed, (p, v) => p with { GyroStickFullSpeed = v });
        Add("Gyro-Maus-Geschwindigkeit", Glyph.Mouse, 2, 80, 1, 1f, v => $"{v}", v => v.GyroMouseSpeed, s => s.GyroMouseSpeed, (p, v) => p with { GyroMouseSpeed = v });
        Reload();

        void Add(string title, string glyph, int min, int max, int step, float scale, Func<int, string> format,
            Func<ProfileValues, float?> own, Func<Settings, float> general, Func<ProfileValues, float?, ProfileValues> set) =>
            this.Add(title, glyph, TuningParts.All, min, max, step, scale, format,
                (_, _) => context.Profile?.Values is { } values ? own(values) : null, general, (_, _, v) => context.SetValues(p => set(p, v)));
    }

    /// <summary>Gesetzt = Werte des hier bearbeiteten Profils.</summary>
    private readonly MappingContext? _profile;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ControllerKind Kind
    {
        get => _kind;
        set
        {
            _kind = value;
            Reload();
        }
    }

    /// <summary>Gibt es für diesen Controller überhaupt eine Einstellung?</summary>
    public bool HasAny => _entries.Any(e => Applies(e.Part));

    private bool Applies(TuningParts part) => part switch
    {
        TuningParts.Sticks => KindInfo.HasSticks(_kind),
        TuningParts.Triggers => KindInfo.HasAnalogTriggers(_kind),
        TuningParts.Rumble => KindInfo.HasRumble(_kind),
        TuningParts.GyroMouse => KindInfo.HasMotion(_kind),
        _ => true,
    };

    private void Add(string title, string glyph, TuningParts part, int min, int max, int step, float scale, Func<int, string> format,
        Func<Settings, ControllerKind, float?> own, Func<Settings, float> general, Action<Settings, ControllerKind, float?> set)
    {
        var slider = new Slider { Minimum = min, Maximum = max, SmallChange = step, Format = format, Width = UiScale.Px(280) };
        var reset = new GlyphButton("", Glyph.Undo) { Width = UiScale.Px(36), Margin = Padding.Empty };
        var box = new Panel { Size = new Size(slider.Width + UiScale.Px(8) + reset.Width, UiScale.Px(32)) };
        slider.Location = new Point(0, 0);
        reset.Location = new Point(slider.Width + UiScale.Px(8), 0);
        box.Controls.AddRange([slider, reset]);
        var row = new SettingRow(title, null, box, glyph);
        slider.BackColor = reset.BackColor = Theme.Current.Surface;
        reset.AccessibleName = Tr.T("Eigenen Wert entfernen – es gilt wieder der allgemeine Wert");
        _tips.SetToolTip(reset, reset.AccessibleName);
        var entry = new Entry(row, slider, reset, part, own, general, set, scale, format);
        _entries.Add(entry);
        slider.ValueChanged += (_, _) =>
        {
            if (_loading)
                return;
            // Auf den allgemeinen Wert gestellt = kein eigener Wert mehr.
            entry.Set(_settings(), _kind, slider.Value == ToSlider(entry, entry.General(_settings())) ? null : slider.Value / scale);
            _save();
            Describe(entry);
        };
        reset.Click += (_, _) =>
        {
            entry.Set(_settings(), _kind, null);
            _save();
            Reload();
        };
        Controls.Add(row);
    }

    private static int ToSlider(Entry e, float value) => Math.Clamp((int)MathF.Round(value * e.Scale), e.Slider.Minimum, e.Slider.Maximum);

    private void Describe(Entry e)
    {
        var s = _settings();
        bool own = e.Own(s, _kind) is not null;
        string general = e.Format(ToSlider(e, e.General(s)));
        e.Row.Description = own ? $"Eigener Wert · allgemein: {general}" : $"Allgemeiner Wert ({general}) – Regler verschieben für einen eigenen";
        e.Reset.Enabled = own;
        e.Slider.Enabled = _profile is null || _profile.Profile is not null;
    }

    /// <summary>Werte neu einlesen (anderer Controller, Einstellungen neu geladen).</summary>
    public void Reload()
    {
        var s = _settings();
        _loading = true;
        foreach (var e in _entries)
        {
            SetShown(e.Row, Applies(e.Part));
            e.Slider.Value = ToSlider(e, e.Own(s, _kind) ?? e.General(s));
            Describe(e);
        }
        _loading = false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _tips.Dispose();
        base.Dispose(disposing);
    }
}
