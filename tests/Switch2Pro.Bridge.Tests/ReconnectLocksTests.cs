using static Switch2Pro.Bridge.ReconnectLocks;

namespace Switch2Pro.Bridge.Tests;

/// <summary>
/// „Trennen“ muss halten: Die USB-Suche löschte die Sperre der Xbox-Controller (nach ~2 s wieder verbunden), und
/// HID-Controller (Sony, Switch 1 am Kabel, HORI) waren gar nicht gesperrt (nach ~10 s wieder verbunden).
/// </summary>
public sealed class ReconnectLocksTests
{
    private const string Hid = @"\\?\hid#vid_054c&pid_09cc&mi_03#8&1&0&0000#{4d1e55b2-f16f-11cf-88cb-001111000030}";
    private const string Address = "00:11:22:33:44:55";

    [Fact]
    public void UsbSuche_LaesstXInputUndHidGesperrt()
    {
        var locks = new ReconnectLocks();
        locks.Add("XINPUT:0", Source.XInput);
        locks.Add(Hid, Source.HidCable);
        locks.Add(@"USB\VID_057E&PID_2069\1", Source.Usb);
        locks.Release(Source.Usb, _ => false);
        Assert.True(locks.Contains("XINPUT:0"));
        Assert.True(locks.Contains(Hid));
        Assert.False(locks.Contains(@"USB\VID_057E&PID_2069\1"));
        locks.Release(Source.XInput, _ => true);
        Assert.True(locks.Contains("XINPUT:0"));
        locks.Release(Source.XInput, _ => false);
        Assert.False(locks.Contains("XINPUT:0"));
    }

    [Fact]
    public void Kabel_GesperrtBisDerPfadVerschwindet()
    {
        var locks = new ReconnectLocks();
        locks.Add(Hid, Source.HidCable);
        locks.ReleaseHid([Hid.ToUpperInvariant()], _ => null);
        Assert.True(locks.Contains(Hid));
        locks.ReleaseHid([], _ => null); // Abfrage fehlgeschlagen: nichts ändern
        Assert.True(locks.Contains(Hid));
        locks.ReleaseHid(["anderes Gerät"], _ => null);
        Assert.False(locks.Contains(Hid));
    }

    /// <summary>Windows behält den HID-Pfad eines gekoppelten, ausgeschalteten Controllers oft – die Verbindung zählt.</summary>
    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    [InlineData(null, false)] // unbekannt: nie dauerhaft aussperren
    public void Bluetooth_GesperrtSolangeDieVerbindungSteht(bool? connected, bool locked)
    {
        var locks = new ReconnectLocks();
        locks.Add(Hid, Source.HidBluetooth, Address);
        locks.ReleaseHid([Hid], a => a == Address ? connected : null);
        Assert.Equal(locked, locks.Contains(Hid));
    }

    [Fact]
    public void Bluetooth_OhneAdresse_WirdFreigegeben()
    {
        var locks = new ReconnectLocks();
        locks.Add(Hid, Source.HidBluetooth);
        locks.ReleaseHid([Hid], _ => true);
        Assert.False(locks.Contains(Hid));
    }

    [Fact]
    public void BluetoothAdresse()
    {
        Assert.Equal(0x001122334455UL, BluetoothConnection.Parse(Address));
        Assert.Null(BluetoothConnection.Parse("HID:VID_057E"));
        Assert.Null(BluetoothConnection.Parse(null));
        Assert.Equal("001122AABBCC", BluetoothConnection.AddressFromInstanceId(
            @"BTHENUM\{00001124-0000-1000-8000-00805F9B34FB}_VID&0002054C_PID&09CC\7&1A2B3C&0&001122AABBCC_C00000000"));
        Assert.Null(BluetoothConnection.AddressFromInstanceId(@"HID\VID_054C&PID_09CC\8&1&0&001122AABBCC_C00000000"));
    }
}
