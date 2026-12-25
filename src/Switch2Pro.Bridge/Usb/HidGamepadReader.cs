using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge.Usb;

/// <summary>
/// Liest Tasten, Achsen und Steuerkreuz eines beliebigen HID-Gamepads anhand seiner HID-Beschreibung (HidP_*). Die
/// Reihenfolge entspricht der von DirectInput, damit die Zuordnungen der <see cref="GamepadDatabase"/> passen.
/// </summary>
internal sealed class HidGamepadReader : IDisposable
{
    private const int StatusSuccess = 0x00110000, HidpInput = 0, CapsSize = 72;
    private const ushort ButtonPage = 0x09;

    [DllImport("hid.dll", SetLastError = true)]
    private static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr preparsed);
    [DllImport("hid.dll")]
    private static extern bool HidD_FreePreparsedData(IntPtr preparsed);
    [DllImport("hid.dll")]
    private static extern int HidP_GetButtonCaps(int reportType, byte[] caps, ref ushort count, IntPtr preparsed);
    [DllImport("hid.dll")]
    private static extern int HidP_GetValueCaps(int reportType, byte[] caps, ref ushort count, IntPtr preparsed);
    [DllImport("hid.dll")]
    private static extern int HidP_GetUsages(int reportType, ushort page, ushort collection, ushort[] usages, ref uint count,
        IntPtr preparsed, byte[] report, uint length);
    [DllImport("hid.dll")]
    private static extern int HidP_GetUsageValue(int reportType, ushort page, ushort collection, ushort usage, out uint value,
        IntPtr preparsed, byte[] report, uint length);

    /// <summary>Ein Eintrag aus HIDP_BUTTON_CAPS bzw. HIDP_VALUE_CAPS (gleich aufgebaut, 72 Byte).</summary>
    internal readonly record struct Caps(ushort Page, byte ReportId, ushort Collection, ushort UsageMin, ushort UsageMax, HidPadValue Value);

    private readonly object _gate = new();
    private IntPtr _preparsed;
    private readonly List<Caps> _values;
    private readonly Dictionary<ushort, int> _buttonOf;
    private readonly HashSet<byte> _buttonReports;
    private readonly ushort[] _usages;

    public HidGamepadLayout Layout { get; }
    public int ButtonCount => _buttonOf.Count;
    public bool[] Buttons { get; }
    public float[] Axes { get; }
    public byte[] Hats { get; }

    public HidGamepadReader(SafeFileHandle device, CapsCount counts)
    {
        if (!HidD_GetPreparsedData(device, out _preparsed))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "HID-Beschreibung nicht lesbar");
        var buttons = Read(HidP_GetButtonCaps, counts.Buttons).Where(c => c.Page == ButtonPage).ToList();
        _values = [.. Read(HidP_GetValueCaps, counts.Values).SelectMany(Expand)];
        _buttonOf = ButtonOrder(buttons);
        _buttonReports = [.. buttons.Select(b => b.ReportId)];
        _usages = new ushort[Math.Max(1, _buttonOf.Count) * 2];
        Layout = new HidGamepadLayout([.. _values.Select(v => v.Value)]);
        Buttons = new bool[_buttonOf.Count];
        Axes = new float[Layout.AxisCount];
        Hats = new byte[Layout.HatCount];
    }

    /// <summary>Anzahl der Einträge laut HIDP_CAPS.</summary>
    public readonly record struct CapsCount(ushort Buttons, ushort Values);

    private delegate int GetCaps(int reportType, byte[] caps, ref ushort count, IntPtr preparsed);

    private List<Caps> Read(GetCaps get, ushort count)
    {
        if (count == 0)
            return [];
        var buffer = new byte[count * CapsSize];
        return get(HidpInput, buffer, ref count, _preparsed) == StatusSuccess ? Parse(buffer, count) : [];
    }

    internal static List<Caps> Parse(ReadOnlySpan<byte> buffer, int count)
    {
        var result = new List<Caps>();
        for (int i = 0; i < count; i++)
        {
            var c = buffer.Slice(i * CapsSize, CapsSize);
            if (c[3] != 0)
                continue; // zweiter Name für dasselbe Feld
            ushort page = BitConverter.ToUInt16(c), min = BitConverter.ToUInt16(c[56..]);
            ushort max = c[12] != 0 ? BitConverter.ToUInt16(c[58..]) : min; // IsRange
            result.Add(new Caps(page, c[2], BitConverter.ToUInt16(c[6..]), min, Math.Max(min, max),
                new HidPadValue(page, min, BitConverter.ToInt32(c[40..]), BitConverter.ToInt32(c[44..]), BitConverter.ToUInt16(c[18..]))));
        }
        return result;
    }

    private static IEnumerable<Caps> Expand(Caps c) =>
        Enumerable.Range(c.UsageMin, Math.Min(c.UsageMax - c.UsageMin, 31) + 1).Select(u => c with
        {
            UsageMin = (ushort)u, UsageMax = (ushort)u, Value = c.Value with { Usage = (ushort)u },
        });

    /// <summary>Tasten-Kennung → laufende Nummer, in der Reihenfolge der Windows-Beschreibung (so zählt DirectInput).</summary>
    internal static Dictionary<ushort, int> ButtonOrder(IEnumerable<Caps> buttons)
    {
        var order = new Dictionary<ushort, int>();
        foreach (var c in buttons)
            for (int usage = c.UsageMin; usage <= c.UsageMax && order.Count < 128; usage++)
                order.TryAdd((ushort)usage, order.Count);
        return order;
    }

    /// <summary>
    /// Bericht (Byte 0 = Report-ID) in <see cref="Buttons"/>, <see cref="Axes"/> und <see cref="Hats"/> übernehmen. false,
    /// wenn er nichts davon enthält (z. B. Akku-Bericht). Berichte anderer Art lassen die übrigen Werte stehen.
    /// </summary>
    public bool Update(byte[] report, int length)
    {
        lock (_gate)
        {
            if (_preparsed == IntPtr.Zero)
                return false;
            bool any = false;
            if (_buttonOf.Count > 0 && _buttonReports.Contains(report[0]))
            {
                uint count = (uint)_usages.Length;
                if (HidP_GetUsages(HidpInput, ButtonPage, 0, _usages, ref count, _preparsed, report, (uint)length) == StatusSuccess)
                {
                    any = true;
                    Array.Clear(Buttons);
                    for (int i = 0; i < count; i++)
                        if (_buttonOf.TryGetValue(_usages[i], out int button))
                            Buttons[button] = true;
                }
            }
            for (int i = 0; i < _values.Count; i++)
            {
                var v = _values[i];
                if (v.ReportId == report[0] && HidP_GetUsageValue(HidpInput, v.Page, v.Collection, v.UsageMin, out uint raw, _preparsed, report, (uint)length) == StatusSuccess)
                {
                    any = true;
                    Layout.Set(i, raw, Axes, Hats);
                }
            }
            return any;
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_preparsed != IntPtr.Zero)
                HidD_FreePreparsedData(_preparsed);
            _preparsed = IntPtr.Zero;
        }
    }
}
