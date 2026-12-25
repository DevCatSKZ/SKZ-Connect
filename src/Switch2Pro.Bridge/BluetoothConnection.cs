using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Switch2Pro.Bridge.Links;
using Switch2Pro.Bridge.Usb;

namespace Switch2Pro.Bridge;

/// <summary>
/// Verbindung eines gekoppelten klassischen Bluetooth-Geräts (Sony, Wii, Switch 1) abfragen und beenden. Windows hält sie
/// auch dann, wenn SKZ Connect das HID-Gerät schließt – der Controller bliebe an und würde weiter Akku verbrauchen. Die
/// Kopplung bleibt erhalten; Wii-, DualShock-4- und DualSense-Controller schalten sich nach dem Trennen selbst aus.
/// </summary>
internal static partial class BluetoothConnection
{
    /// <summary>IOCTL_BTH_DISCONNECT_DEVICE (bthioctl.h): Verbindung zur Adresse (BTH_ADDR, 8 Byte) beenden.</summary>
    private const uint IoctlDisconnectDevice = 0x41000C;

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemTime { public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DeviceInfo
    {
        public int Size;
        public ulong Address;
        public uint ClassOfDevice;
        public int Connected, Remembered, Authenticated;
        public SystemTime LastSeen, LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 248)]
        public string Name;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct FindRadioParams { public int Size; }

    [DllImport("BluetoothApis.dll", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstRadio(ref FindRadioParams p, out IntPtr radio);

    [DllImport("BluetoothApis.dll", SetLastError = true)]
    private static extern bool BluetoothFindNextRadio(IntPtr find, out IntPtr radio);

    [DllImport("BluetoothApis.dll", SetLastError = true)]
    private static extern bool BluetoothFindRadioClose(IntPtr find);

    [DllImport("BluetoothApis.dll", SetLastError = true)]
    private static extern uint BluetoothGetDeviceInfo(IntPtr radio, ref DeviceInfo info);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool DeviceIoControl(IntPtr device, uint code, ref ulong input, int inputSize, IntPtr output,
        int outputSize, out uint returned, IntPtr overlapped);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);

    /// <summary>„AA:BB:CC:DD:EE:FF“ → Zahl; null bei anderen Kennungen (z. B. „HID:…“ bei Nachbauten ohne Adresse).</summary>
    internal static ulong? Parse(string? address) =>
        address?.Replace(":", "") is { Length: 12 } hex
        && ulong.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ulong value) && value != 0 ? value : null;

    /// <summary>
    /// Bluetooth-Adresse eines HID-Controllers: aus der Verbindung oder, wenn die sie nicht kennt, aus dem Gerätebaum
    /// (Elternknoten des HID-Geräts). Nur aufrufen, solange das Gerät noch da ist.
    /// </summary>
    public static string? AddressOf(IControllerLink link)
    {
        if (Parse(link.Address) is not null)
            return link.Address;
        var id = UsbNative.GetInstanceId(link.Id);
        for (int depth = 0; id is not null && depth < 4; depth++)
        {
            if (AddressFromInstanceId(id) is { } address)
                return address;
            id = UsbNative.GetParentInstanceId(id);
        }
        return null;
    }

    /// <summary>Adresse aus „BTHENUM\{…}_VID&amp;…\7&amp;…&amp;0&amp;AABBCCDDEEFF_C00000000“; null bei anderen Knoten.</summary>
    internal static string? AddressFromInstanceId(string id) =>
        id.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase) && InstanceAddress().Match(id) is { Success: true } m
            ? m.Groups[1].Value : null;

    [GeneratedRegex("&([0-9A-F]{12})_C[0-9A-F]{8}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstanceAddress();

    /// <summary>Steht die Verbindung? null = unbekannt (kein Adapter, Gerät nicht gekoppelt, keine Adresse).</summary>
    public static bool? IsConnected(string? address)
    {
        if (Parse(address) is not { } target)
            return null;
        bool? connected = null;
        ForEachRadio(radio =>
        {
            var info = new DeviceInfo { Size = Marshal.SizeOf<DeviceInfo>(), Address = target };
            if (BluetoothGetDeviceInfo(radio, ref info) == 0)
                connected = connected == true || info.Connected != 0;
        });
        return connected;
    }

    /// <summary>Verbindung beenden; false, wenn keine bestand oder Windows ablehnt.</summary>
    public static bool Disconnect(string? address)
    {
        if (Parse(address) is not { } target)
            return false;
        bool done = false;
        ForEachRadio(radio =>
        {
            ulong value = target;
            done |= DeviceIoControl(radio, IoctlDisconnectDevice, ref value, sizeof(ulong), IntPtr.Zero, 0, out _, IntPtr.Zero);
        });
        return done;
    }

    private static void ForEachRadio(Action<IntPtr> action)
    {
        var p = new FindRadioParams { Size = Marshal.SizeOf<FindRadioParams>() };
        var find = BluetoothFindFirstRadio(ref p, out var radio);
        if (find == IntPtr.Zero)
            return;
        try
        {
            do
            {
                try { action(radio); }
                finally { CloseHandle(radio); }
            }
            while (BluetoothFindNextRadio(find, out radio));
        }
        finally
        {
            BluetoothFindRadioClose(find);
        }
    }
}
