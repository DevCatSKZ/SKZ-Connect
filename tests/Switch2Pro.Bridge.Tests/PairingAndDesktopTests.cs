namespace Switch2Pro.Bridge.Tests;

/// <summary>Kopplung im Hintergrund und Vollbild-Erkennung: die reinen Entscheidungen, ohne Bluetooth und Fenster.</summary>
public sealed class PairingAndDesktopTests
{
    [Fact]
    public void EbenAusgeschalteterController_BehaeltSeineKopplung()
    {
        Assert.False(ControllerPairing.InPairingMode(answeredNow: false, connectedRecently: true, seenRecently: true));
        Assert.True(ControllerPairing.InPairingMode(answeredNow: true, connectedRecently: true, seenRecently: true)); // SYNC gedrückt
        Assert.True(ControllerPairing.InPairingMode(answeredNow: false, connectedRecently: false, seenRecently: true));
        Assert.False(ControllerPairing.InPairingMode(answeredNow: false, connectedRecently: false, seenRecently: false));
    }

    [Fact]
    public void NeuerController_WirdJeKopplungsversuchEinmalGemeldet()
    {
        var notices = new NewControllerNotices();
        Assert.True(notices.ShouldReport(1, 0));
        for (long t = 6_000; t <= 120_000; t += 6_000)
            Assert.False(notices.ShouldReport(1, t)); // bleibt sichtbar
        Assert.True(notices.ShouldReport(1, 200_000)); // später erneut SYNC
        Assert.False(notices.ShouldReport(2, 210_000)); // Pause zwischen zwei Meldungen
        Assert.True(notices.ShouldReport(2, 231_000)); // wird nachgeholt
    }

    [Fact]
    public void MaximiertesFenster_IstKeinVollbild()
    {
        var monitor = Rect(1920, 0, 3840, 1080);
        // Ohne Taskleiste auf dem Monitor ragt das maximierte Fenster ringsum über den Rand.
        Assert.False(DesktopControl.IsFullscreen(Rect(1912, -8, 3848, 1088), monitor, maximizedWithCaption: true));
        Assert.True(DesktopControl.IsFullscreen(monitor, monitor, maximizedWithCaption: false));
        Assert.True(DesktopControl.IsFullscreen(monitor, monitor, maximizedWithCaption: true));
        Assert.False(DesktopControl.IsFullscreen(Rect(1920, 0, 3840, 1040), monitor, maximizedWithCaption: false));
    }

    private static DesktopControl.Rect Rect(int left, int top, int right, int bottom) =>
        new() { Left = left, Top = top, Right = right, Bottom = bottom };
}
