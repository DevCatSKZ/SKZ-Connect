namespace Switch2Pro.Protocol;

/// <summary>Ein Finger auf dem Touchpad. <paramref name="Id"/> (0–127) bleibt gleich, solange er aufliegt.</summary>
public readonly record struct TouchPoint(bool Down, byte Id, int X, int Y);

/// <summary>
/// Touchpad eines PlayStation-Controllers: bis zu zwei Finger, links oben = 0,0. <paramref name="Height"/> ist der
/// Wertebereich der Hochachse (DualShock 4: 942, DualSense: 1080); waagerecht sind es immer <see cref="Width"/>.
/// </summary>
public readonly record struct TouchState(TouchPoint First, TouchPoint Second, int Height)
{
    public const int Width = 1920, DualShock4Height = 942, DualSenseHeight = 1080;

    public bool Any => First.Down || Second.Down;

    /// <summary>Zwei Touchpunkte aus einem Sony-Bericht (je 4 Byte: Bit 7 = kein Finger, Kennung, X/Y je 12 Bit).</summary>
    public static TouchState Parse(ReadOnlySpan<byte> data, int height)
    {
        return new TouchState(Point(data), Point(data[4..]), height);

        static TouchPoint Point(ReadOnlySpan<byte> d) =>
            new((d[0] & 0x80) == 0, (byte)(d[0] & 0x7F), d[1] | (d[2] & 0x0F) << 8, d[2] >> 4 | d[3] << 4);
    }

    /// <summary>Auf den Wertebereich des DualShock 4 umgerechnet (virtueller Controller, DSU).</summary>
    public TouchState ToDualShock4()
    {
        int height = Math.Max(1, Height);
        return new TouchState(Scale(First), Scale(Second), DualShock4Height);

        TouchPoint Scale(TouchPoint p) => p with
        {
            X = Math.Clamp(p.X, 0, Width - 1),
            Y = Math.Clamp(p.Y * DualShock4Height / height, 0, DualShock4Height - 1),
        };
    }

    /// <summary>Touchpunkt im Format des Sony-Berichts (4 Byte) schreiben.</summary>
    internal static void Write(Span<byte> data, TouchPoint p)
    {
        data[0] = (byte)(p.Id & 0x7F | (p.Down ? 0 : 0x80));
        data[1] = (byte)p.X;
        data[2] = (byte)(p.X >> 8 & 0x0F | (p.Y & 0x0F) << 4);
        data[3] = (byte)(p.Y >> 4);
    }
}

/// <summary>Was die Maus nach einem Touchpad-Bericht tun soll (Bewegung und Scrollen in Touchpad-Schritten).</summary>
public readonly record struct TouchpadMouseStep(float MoveX, float MoveY, float ScrollX, float ScrollY, bool Left, bool Right);

/// <summary>
/// Touchpad als Maus wie am Notebook: ein Finger bewegt den Zeiger, zwei Finger scrollen (der Inhalt folgt den Fingern),
/// Klick = links, Klick mit zwei Fingern = rechts. Bei gehaltener Maustaste bewegt jeder Finger den Zeiger (Ziehen).
/// </summary>
public sealed class TouchpadMouse
{
    private TouchState? _previous;
    private bool _left, _right;

    public TouchpadMouseStep Update(TouchState touch, bool click)
    {
        if (!click)
            _left = _right = false;
        else if (!_left && !_right)
            (_left, _right) = touch.First.Down && touch.Second.Down ? (false, true) : (true, false);

        var (ax, ay, a) = Delta(touch.First);
        var (bx, by, b) = Delta(touch.Second);
        _previous = touch;

        bool both = touch.First.Down && touch.Second.Down;
        if (both && !click)
            // Nur scrollen, wenn beide Finger schon lagen – sonst springt es beim Aufsetzen des zweiten.
            return a && b ? new(0, 0, -(ax + bx) / 2f, (ay + by) / 2f, _left, _right) : new(0, 0, 0, 0, _left, _right);
        // Ein Finger, oder ziehen mit gedrückter Taste: der Finger, der sich weiter bewegt.
        bool second = Math.Abs(bx) + Math.Abs(by) > Math.Abs(ax) + Math.Abs(ay);
        return new(second ? bx : ax, second ? by : ay, 0, 0, _left, _right);
    }

    public void Reset()
    {
        _previous = null;
        _left = _right = false;
    }

    /// <summary>Weg eines Fingers seit dem letzten Bericht; 0, wenn er gerade erst aufgesetzt wurde.</summary>
    private (int X, int Y, bool Known) Delta(TouchPoint p)
    {
        if (!p.Down || _previous is not { } before)
            return (0, 0, false);
        foreach (var old in (ReadOnlySpan<TouchPoint>)[before.First, before.Second])
            if (old.Down && old.Id == p.Id)
                return (p.X - old.X, p.Y - old.Y, true);
        return (0, 0, false);
    }
}
