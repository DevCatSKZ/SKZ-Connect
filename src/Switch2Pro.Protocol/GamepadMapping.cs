// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

using System.Globalization;

namespace Switch2Pro.Protocol;

/// <summary>Woher ein Bedienelement seinen Wert nimmt.</summary>
public enum PadSourceKind
{
    Button,
    Axis,
    Hat,
}

/// <summary>
/// Quelle eines Bedienelements in der Zählweise von SDL: Taste <c>b3</c>, Achse <c>a2</c> (mit <c>+</c>/<c>-</c> nur eine
/// Hälfte, mit <c>~</c> umgekehrt) oder Richtung eines Steuerkreuzes <c>h0.4</c>.
/// </summary>
/// <param name="Half">−1/+1 = nur die negative/positive Hälfte der Achse, 0 = ganze Achse.</param>
/// <param name="HatMask">1 = hoch, 2 = rechts, 4 = runter, 8 = links.</param>
public readonly record struct PadSource(PadSourceKind Kind, int Index, int Half = 0, bool Inverted = false, int HatMask = 0)
{
    public static bool TryParse(ReadOnlySpan<char> text, out PadSource source)
    {
        source = default;
        int half = 0;
        if (text.Length > 0 && text[0] is '+' or '-')
        {
            half = text[0] == '+' ? 1 : -1;
            text = text[1..];
        }
        bool inverted = text.Length > 0 && text[^1] == '~';
        if (inverted)
            text = text[..^1];
        if (text.Length < 2)
            return false;
        var rest = text[1..];
        switch (text[0])
        {
            case 'b' when Number(rest, out int button):
                source = new PadSource(PadSourceKind.Button, button);
                return true;
            case 'a' when Number(rest, out int axis):
                source = new PadSource(PadSourceKind.Axis, axis, half, inverted);
                return true;
            case 'h' when rest.IndexOf('.') is > 0 and int dot && Number(rest[..dot], out int hat) && Number(rest[(dot + 1)..], out int mask):
                source = new PadSource(PadSourceKind.Hat, hat, HatMask: mask);
                return true;
            default:
                return false;
        }

        static bool Number(ReadOnlySpan<char> s, out int value) =>
            int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value < 1024;
    }
}

/// <summary>Bedienelemente eines Gamepads (Namen wie in SDL), auf die eine Quelle zeigen kann.</summary>
public enum PadElement
{
    /// <summary>Tasten nach Lage: A unten, B rechts, X links, Y oben (Xbox-Namen).</summary>
    A, B, X, Y,
    Back, Guide, Start, LeftStick, RightStick, LeftShoulder, RightShoulder,
    DpUp, DpDown, DpLeft, DpRight,
    /// <summary>Zusatztaste (Aufnahme/Teilen) bzw. Touchpad-Klick.</summary>
    Misc1, Touchpad,
    /// <summary>Rücktasten: 1 und 3 rechts, 2 und 4 links.</summary>
    Paddle1, Paddle2, Paddle3, Paddle4,
    LeftX, LeftY, RightX, RightY, LeftTrigger, RightTrigger,
}

/// <summary>Ein Bedienelement und seine Quelle. <paramref name="Half"/>: Taste, die einen Stick ganz nach −1/+1 auslenkt.</summary>
public readonly record struct PadBinding(PadElement Element, PadSource Source, int Half = 0);

/// <summary>
/// Zuordnung der rohen Tasten und Achsen eines Gamepads zu seinen Bedienelementen, z. B. aus der SDL_GameControllerDB
/// (siehe <see cref="GamepadDatabase"/>). <see cref="Decode"/> macht daraus den einheitlichen Zustand.
/// </summary>
public sealed class GamepadMapping
{
    private readonly PadBinding[] _bindings;

    public string Name { get; }
    public IReadOnlyList<PadBinding> Bindings => _bindings;
    public bool HasAnalogTriggers { get; }

    public GamepadMapping(string name, IEnumerable<PadBinding> bindings)
    {
        Name = name;
        _bindings = [.. bindings];
        HasAnalogTriggers = _bindings.Any(b =>
            b.Element is PadElement.LeftTrigger or PadElement.RightTrigger && b.Source.Kind == PadSourceKind.Axis);
    }

    public bool Has(PadElement element) => _bindings.Any(b => b.Element == element);

    /// <summary>Kalibrierung zu <see cref="Decode"/>: Sticks auf 0…4095, Mitte 2048.</summary>
    public static DeviceCalibration Calibration => XboxPad.Calibration;

    /// <summary>Ab hier gilt ein analoger Trigger zugleich als gedrückte Taste (wie XINPUT_GAMEPAD_TRIGGER_THRESHOLD).</summary>
    public const int TriggerPressed = 30;

    /// <summary>
    /// Rohwerte → einheitlicher Zustand. <paramref name="buttons"/>: gedrückt?, <paramref name="axes"/>: −1…1 (unten
    /// bzw. rechts positiv), <paramref name="hats"/>: Richtungsbits wie bei <see cref="PadSource"/>. Fehlende Einträge
    /// gelten als nicht gedrückt bzw. Mitte.
    /// </summary>
    public ControllerState Decode(ReadOnlySpan<bool> buttons, ReadOnlySpan<float> axes, ReadOnlySpan<byte> hats,
        ControllerKind kind = ControllerKind.Gamepad)
    {
        var pressed = ProButtons.None;
        Span<float> stick = stackalloc float[4];
        stick.Clear();
        float left = 0f, right = 0f;
        foreach (var (element, source, half) in _bindings)
        {
            switch (element)
            {
                case PadElement.LeftX or PadElement.LeftY or PadElement.RightX or PadElement.RightY:
                    if (half != 0)
                        stick[element - PadElement.LeftX] += IsPressed(source, buttons, axes, hats) ? half : 0f;
                    else if (source.Kind == PadSourceKind.Axis)
                        stick[element - PadElement.LeftX] = Axis(source, axes);
                    break;
                case PadElement.LeftTrigger:
                    left = Math.Max(left, Trigger(source, buttons, axes, hats));
                    break;
                case PadElement.RightTrigger:
                    right = Math.Max(right, Trigger(source, buttons, axes, hats));
                    break;
                default:
                    if (IsPressed(source, buttons, axes, hats))
                        pressed |= Button(element);
                    break;
            }
        }
        int lt = (int)MathF.Round(left * 255f), rt = (int)MathF.Round(right * 255f);
        if (lt > TriggerPressed) pressed |= ProButtons.ZL;
        if (rt > TriggerPressed) pressed |= ProButtons.ZR;
        return new ControllerState
        {
            Kind = kind,
            Buttons = pressed,
            // Unser Modell: Y wächst nach oben.
            LeftX = Stick(stick[0]), LeftY = Stick(-stick[1]), RightX = Stick(stick[2]), RightY = Stick(-stick[3]),
            // Nur digitale Trigger: kein Analogwert, dann zählen allein die Tasten ZL/ZR.
            LeftTrigger = HasAnalogTriggers ? lt : -1,
            RightTrigger = HasAnalogTriggers ? rt : -1,
        };
    }

    private static int Stick(float v) => Math.Clamp((int)MathF.Round(2048f + v * 2047f), 0, 4095);

    private static float Axis(PadSource s, ReadOnlySpan<float> axes)
    {
        float v = s.Index < axes.Length ? Math.Clamp(axes[s.Index], -1f, 1f) : 0f;
        return s.Inverted ? -v : v;
    }

    /// <summary>Trigger 0…1: ganze Achse von −1 (los) bis 1, halbe Achse ab der Mitte, Taste ganz oder gar nicht.</summary>
    private static float Trigger(PadSource s, ReadOnlySpan<bool> buttons, ReadOnlySpan<float> axes, ReadOnlySpan<byte> hats)
    {
        if (s.Kind != PadSourceKind.Axis)
            return IsPressed(s, buttons, axes, hats) ? 1f : 0f;
        if (s.Index >= axes.Length)
            return 0f;
        float v = Axis(s, axes);
        return s.Half == 0 ? (v + 1f) / 2f : Math.Max(0f, v * s.Half);
    }

    private static bool IsPressed(PadSource s, ReadOnlySpan<bool> buttons, ReadOnlySpan<float> axes, ReadOnlySpan<byte> hats) => s.Kind switch
    {
        PadSourceKind.Button => s.Index < buttons.Length && buttons[s.Index],
        PadSourceKind.Hat => s.Index < hats.Length && (hats[s.Index] & s.HatMask) != 0,
        _ => s.Half == 0 ? Axis(s, axes) > 0f : Axis(s, axes) * s.Half > 0.5f,
    };

    private static ProButtons Button(PadElement element) => element switch
    {
        PadElement.A => ProButtons.B,
        PadElement.B => ProButtons.A,
        PadElement.X => ProButtons.Y,
        PadElement.Y => ProButtons.X,
        PadElement.Back => ProButtons.Minus,
        PadElement.Guide => ProButtons.Home,
        PadElement.Start => ProButtons.Plus,
        PadElement.LeftStick => ProButtons.LeftStick,
        PadElement.RightStick => ProButtons.RightStick,
        PadElement.LeftShoulder => ProButtons.L,
        PadElement.RightShoulder => ProButtons.R,
        PadElement.DpUp => ProButtons.Up,
        PadElement.DpDown => ProButtons.Down,
        PadElement.DpLeft => ProButtons.Left,
        PadElement.DpRight => ProButtons.Right,
        PadElement.Misc1 or PadElement.Touchpad => ProButtons.Capture,
        PadElement.Paddle1 or PadElement.Paddle3 => ProButtons.GR,
        PadElement.Paddle2 or PadElement.Paddle4 => ProButtons.GL,
        _ => ProButtons.None,
    };
}
