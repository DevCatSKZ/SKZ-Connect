using SkzConnect.Android.Touch;

namespace SkzConnect.Android.Tests;

/// <summary>Touch-Editor: Zittern beim Gedrückthalten (Punkt entfernen) darf nicht als Ziehen gelten.</summary>
public class DragStartTests
{
    [Fact]
    public void RuhenderFinger_ZiehtNicht()
    {
        var drag = new DragStart(16);
        drag.Down(500, 300);
        Assert.False(drag.Move(501, 299));
        Assert.False(drag.Move(510, 310));
        Assert.False(drag.Move(500, 316));
    }

    [Fact]
    public void AbDerSchwelle_ZiehtBisZumLoslassen()
    {
        var drag = new DragStart(16);
        drag.Down(500, 300);
        Assert.True(drag.Move(517, 300));
        Assert.True(drag.Move(500, 300)); // zurück am Anfang: immer noch gezogen
        drag.Down(500, 300);
        Assert.False(drag.Move(501, 300));
    }
}
