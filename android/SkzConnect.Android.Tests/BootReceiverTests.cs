using SkzConnect.Android.Core;

namespace SkzConnect.Android.Tests;

/// <summary>
/// Autostart: Nur die beiden System-Broadcasts starten den Controller-Dienst, nicht ein expliziter
/// Intent einer anderen App (auch nicht ohne Action).
/// </summary>
public class BootReceiverTests
{
    [Theory]
    [InlineData("android.intent.action.BOOT_COMPLETED", true)]
    [InlineData("android.intent.action.MY_PACKAGE_REPLACED", true)]
    [InlineData(null, false)] // expliziter Intent ohne Action
    [InlineData("", false)]
    [InlineData("android.intent.action.LOCKED_BOOT_COMPLETED", false)] // vor dem Entsperren – Einstellungen noch nicht lesbar
    [InlineData("android.intent.action.PACKAGE_REPLACED", false)]
    [InlineData("android.intent.action.boot_completed", false)]
    [InlineData("com.example.START_SKZCONNECT", false)]
    public void NurSystemBroadcasts_StartenDenDienst(string? action, bool expected) =>
        Assert.Equal(expected, BootReceiver.StartsService(action));
}
