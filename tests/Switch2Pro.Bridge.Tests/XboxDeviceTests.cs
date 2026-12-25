namespace Switch2Pro.Bridge.Tests;

/// <summary>
/// „Belegung im Spiel“ bei Xbox-Controllern: Versteckt wird nur, wenn das Gerät hinter dem XInput-Platz eindeutig ist –
/// sonst wäre der falsche Controller im Spiel weg.
/// </summary>
public sealed class XboxDeviceTests
{
    private static XboxDevice Device(ushort vendor, ushort product, string id = "A") => new(id, vendor, product, [id]);

    private static readonly XboxDevice Series = Device(0x045E, 0x0B12, "S"), Series2 = Device(0x045E, 0x0B12, "S2"), Hori = Device(0x0F0D, 0x0063, "H");

    [Theory]
    [InlineData(@"USB\VID_045E&PID_028E\1234567", 0x045E, 0x028E)] // Xbox 360 am Kabel
    [InlineData(@"USB\VID_045E&PID_02FF&IG_00\01&00&0000123456789ABC", 0x045E, 0x02FF)] // Xbox One/Series (GIP)
    [InlineData(@"HID\VID_045E&PID_02FF&IG_00\8&2a1b3c4d&0&0000", 0x045E, 0x02FF)]
    [InlineData(@"HID\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002045E_PID&02E0&IG_00\9&3a&0&0000", 0x045E, 0x02E0)] // Xbox One S per Bluetooth
    [InlineData(@"HID\{00001812-0000-1000-8000-00805F9B34FB}&DEV_VID&02045E_PID&0B13_REV&0509_001122334455&IG_00\A&1&0&0000", 0x045E, 0x0B13)] // Series per Bluetooth LE
    [InlineData(@"BTHLEDEVICE\{00001812-0000-1000-8000-00805F9B34FB}_DEV_VID&02045E_PID&0B13_REV&0509_001122334455\9&1&0&0018", 0x045E, 0x0B13)]
    public void InstanzIds_EchterXboxController(string id, int vendor, int product)
    {
        Assert.Equal(((ushort)vendor, (ushort)product), XboxDevice.ParseInstance(id));
        Assert.True(HidHide.IsReleasable(id));
    }

    [Theory]
    [InlineData(@"HID\VID_045E&PID_07A5&MI_01\8&2a1b3c4d&0&0000")] // Microsoft-Tastatur: kein „IG_“
    [InlineData(@"HID\VID_045E&PID_0719&IG_00\8&2a1b3c4d&0&0000")] // Funkempfänger für vier Controller
    [InlineData(@"USB\VID_8086&PID_0001\1")]
    [InlineData("USB\\VID_045E&PID_028E\\1\" --cloak-off \"")]
    [InlineData(@"USB\VID_045E&PID_028E\1 --cloak-off")]
    [InlineData(@"USB\VID_045E&PID_028E\1\")]
    [InlineData("USB\\VID_045E&PID_028E\\1\n")]
    [InlineData("")]
    public void AnderesUndEingeschleustes_IstKeinXboxController(string id)
    {
        Assert.Null(XboxDevice.ParseInstance(id));
        Assert.False(HidHide.IsReleasable(id));
    }

    [Fact]
    public void EinController_WirdUebernommen()
    {
        Assert.Same(Series, XboxDevice.Pick([Series], slots: 1, freeSlots: 3, (0x045E, 0x0B12)));
        Assert.Same(Series, XboxDevice.Pick([Series], 1, 1, (0x045E, 0x02FF))); // Windows nennt per Kabel oft ein Ersatzmodell
        Assert.Same(Series, XboxDevice.Pick([Series], 1, 1, null));
        Assert.Null(XboxDevice.Pick([Series], 1, 1, (0x0F0D, 0x0063)));
    }

    [Fact]
    public void Mehrere_NurMitGenauemModell()
    {
        Assert.Same(Hori, XboxDevice.Pick([Series, Hori], 2, 2, (0x0F0D, 0x0063)));
        Assert.Same(Series, XboxDevice.Pick([Series, Series2], 2, 2, (0x045E, 0x0B12)));
        Assert.Null(XboxDevice.Pick([Series, Hori], 2, 2, null));
        Assert.Null(XboxDevice.Pick([Series, Hori], 2, 2, (0x045E, 0x02FF)));
    }

    [Fact]
    public void Unklar_BleibtUnveraendert()
    {
        Assert.Null(XboxDevice.Pick([], 1, 3, null));
        Assert.Null(XboxDevice.Pick([Series], 2, 2, (0x045E, 0x0B12))); // fremdes virtuelles Pad auf einem Platz
        Assert.Null(XboxDevice.Pick([Series], 1, 0, (0x045E, 0x0B12))); // kein Platz für den virtuellen Controller
        Assert.Null(XboxDevice.Pick([Series, Hori, Series2], 3, 1, (0x0F0D, 0x0063)));
        Assert.Null(XboxDevice.Pick([Device(0, 0)], 1, 3, null)); // unbekannter Aufbau, z. B. Funkempfänger
    }
}
