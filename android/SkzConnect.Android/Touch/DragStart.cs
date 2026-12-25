namespace SkzConnect.Android.Touch;

/// <summary>
/// Unterscheidet Ziehen von Gedrückthalten: Auch ein ruhender Finger meldet ständig winzige Bewegungen. Erst ab
/// <paramref name="slop"/> Pixeln Abstand vom Aufsetzpunkt wird gezogen – dann bis zum Loslassen. Ohne
/// Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).
/// </summary>
public sealed class DragStart(float slop)
{
    private float _x, _y;
    private bool _dragging;

    /// <summary>Finger aufgesetzt.</summary>
    public void Down(float x, float y) => (_x, _y, _dragging) = (x, y, false);

    /// <summary>Finger bewegt; true = es wird gezogen.</summary>
    public bool Move(float x, float y) => _dragging |= MathF.Sqrt((x - _x) * (x - _x) + (y - _y) * (y - _y)) > slop;
}
