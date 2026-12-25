using System.Buffers.Binary;
using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

/// <summary>Touchpad der PlayStation-Controller: lesen, ans Spiel weitergeben (DualShock 4, DSU) und als Maus.</summary>
public class TouchTests
{
    private static TouchPoint Finger(int id, int x, int y) => new(true, (byte)id, x, y);
    private static TouchState One(int id, int x, int y) => new(Finger(id, x, y), default, TouchState.DualShock4Height);
    private static TouchState Two(TouchPoint a, TouchPoint b) => new(a, b, TouchState.DualShock4Height);

    [Fact]
    public void Lesen_DualShock4UndDualSense()
    {
        var ds4 = new byte[64];
        ds4[0] = 0x01;
        // Finger 1: Kennung 5, X = 1919 (0x77F), Y = 941 (0x3AD); Finger 2: keiner
        new byte[] { 0x05, 0x7F, 0xD7, 0x3A, 0x80 }.CopyTo(ds4, 1 + 34);
        Assert.True(PlayStationPad.TryParseDualShock4(ds4, out var s));
        Assert.Equal(new TouchPoint(true, 5, 1919, 941), s.Touch!.Value.First);
        Assert.False(s.Touch.Value.Second.Down);
        Assert.Equal(942, s.Touch.Value.Height);

        var ds5 = new byte[64];
        ds5[0] = 0x01;
        new byte[] { 0x80, 0, 0, 0, 0x06, 0x7F, 0xD7, 0x3A }.CopyTo(ds5, 1 + 32);
        Assert.True(PlayStationPad.TryParseDualSense(ds5, out s));
        Assert.False(s.Touch!.Value.First.Down);
        Assert.Equal(new TouchPoint(true, 6, 1919, 941), s.Touch.Value.Second);
        Assert.Equal(1080, s.Touch.Value.Height);
        Assert.Equal(s.Touch, Mapping.Normalize(s, PlayStationPad.Calibration).Touch);

        // Grundbericht ohne Touchpad
        Assert.True(PlayStationPad.TryParseDualShock4(ds4, out s, bluetooth: true));
        Assert.Null(s.Touch);
    }

    [Fact]
    public void VirtuellerDualShock4_BekommtFinger()
    {
        byte counter = 7;
        var touch = new TouchState(Finger(9, 1919, 1079), default, TouchState.DualSenseHeight);
        var r = Mapping.ToDs4Report(default, new PadInput { Touch = touch }, 0, ref counter);
        Assert.Equal((1, 7), (r[32], r[33]));
        var read = TouchState.Parse(r.AsSpan(34), TouchState.DualShock4Height);
        Assert.Equal(Finger(9, 1919, 941), read.First); // Höhe umgerechnet
        Assert.False(read.Second.Down);
    }

    [Fact]
    public void VirtuellerDualShock4_OhneTouchpad_KeinPhantomfinger()
    {
        byte counter = 0;
        var r = Mapping.ToDs4Report(default, new PadInput(), 0, ref counter);
        Assert.Equal([0x80, 0, 0, 0, 0x80, 0, 0, 0], r[34..42]);
    }

    [Fact]
    public void Dsu_ZweiTouchpunkte()
    {
        var d = Dsu.PadData(1, 0, 0, 0, default, new PadInput { Touch = Two(Finger(3, 100, 200), Finger(4, 1000, 900)) }, 0).AsSpan(20);
        Assert.Equal((1, 3), (d[36], d[37]));
        Assert.Equal((100, 200), (BinaryPrimitives.ReadUInt16LittleEndian(d[38..]), BinaryPrimitives.ReadUInt16LittleEndian(d[40..])));
        Assert.Equal((1, 4), (d[42], d[43]));
        Assert.Equal((1000, 900), (BinaryPrimitives.ReadUInt16LittleEndian(d[44..]), BinaryPrimitives.ReadUInt16LittleEndian(d[46..])));
        var none = Dsu.PadData(1, 0, 0, 0, default, new PadInput(), 0).AsSpan(20);
        Assert.True(none.Slice(36, 12).IndexOfAnyExcept((byte)0) < 0);
    }

    // ---------- Maus ----------

    [Fact]
    public void Maus_EinFingerBewegt_AufsetzenSpringtNicht()
    {
        var mouse = new TouchpadMouse();
        Assert.Equal(default, mouse.Update(One(1, 500, 500), click: false));
        Assert.Equal(new TouchpadMouseStep(10, -4, 0, 0, false, false), mouse.Update(One(1, 510, 496), click: false));
        Assert.Equal(default, mouse.Update(default, click: false));
        Assert.Equal(default, mouse.Update(One(2, 1500, 100), click: false)); // neu aufgesetzt
        Assert.Equal(default, mouse.Update(One(3, 200, 800), click: false));  // anderer Finger im selben Platz
    }

    [Fact]
    public void Maus_ZweiFingerScrollen()
    {
        var mouse = new TouchpadMouse();
        mouse.Update(One(1, 500, 500), false);
        Assert.Equal(default, mouse.Update(Two(Finger(1, 520, 500), Finger(2, 900, 500)), false)); // zweiter setzt auf
        // Finger nach unten: Inhalt folgt, also Rad nach oben (+); nach rechts: Rad nach links (−).
        Assert.Equal(new TouchpadMouseStep(0, 0, -6, 30, false, false), mouse.Update(Two(Finger(1, 526, 530), Finger(2, 906, 530)), false));
    }

    [Fact]
    public void Maus_KlickLinksRechtsUndZiehen()
    {
        var mouse = new TouchpadMouse();
        mouse.Update(One(1, 500, 500), false);
        Assert.True(mouse.Update(One(1, 500, 500), true) is { Left: true, Right: false });
        // Zweiter Finger bei gehaltener Taste: weiter links, der bewegte Finger zieht.
        Assert.True(mouse.Update(Two(Finger(1, 500, 500), Finger(2, 800, 500)), true) is { Left: true, Right: false });
        Assert.Equal(new TouchpadMouseStep(25, 0, 0, 0, true, false), mouse.Update(Two(Finger(1, 500, 500), Finger(2, 825, 500)), true));
        Assert.True(mouse.Update(Two(Finger(1, 500, 500), Finger(2, 825, 500)), false) is { Left: false, Right: false });
        Assert.True(mouse.Update(Two(Finger(1, 500, 500), Finger(2, 825, 500)), true) is { Left: false, Right: true });
        mouse.Reset();
        Assert.Equal(default, mouse.Update(One(1, 100, 100), false));
    }
}
