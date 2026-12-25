// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

namespace Switch2Pro.Protocol;

/// <summary>Ein Wertefeld aus dem HID-Bericht eines Gamepads (Achse, Trigger oder Steuerkreuz).</summary>
public readonly record struct HidPadValue(ushort UsagePage, ushort Usage, int LogicalMin, int LogicalMax, int BitSize);

/// <summary>
/// Bringt die HID-Felder eines Gamepads unter Windows in die Reihenfolge, in der SDL (über DirectInput) sie zählt – nur dann
/// passen die Zuordnungen der <see cref="GamepadDatabase"/>. DirectInput ordnet Achsen nach ihrer Art (X, Y, Z, Rx, Ry, Rz,
/// Schieber); Gaspedal und Bremse zählen dabei als zweite Y- bzw. Rz-Achse.
/// </summary>
public sealed class HidGamepadLayout
{
    private const ushort GenericDesktop = 0x01, Simulation = 0x02;
    private const ushort UsageAccelerator = 0xC4, UsageBrake = 0xC5, UsageHat = 0x39;

    private readonly HidPadValue[] _values;
    private readonly int[] _axisOf, _hatOf;

    public int AxisCount { get; }
    public int HatCount { get; }

    /// <param name="values">Wertefelder in der Reihenfolge, in der Windows sie nennt.</param>
    public HidGamepadLayout(IReadOnlyList<HidPadValue> values)
    {
        _values = [.. values];
        _axisOf = new int[_values.Length];
        _hatOf = new int[_values.Length];
        Array.Fill(_axisOf, -1);
        Array.Fill(_hatOf, -1);
        foreach (int i in Enumerable.Range(0, _values.Length).Where(i => Order(_values[i]) >= 0).OrderBy(i => Order(_values[i])))
            _axisOf[i] = AxisCount++;
        for (int i = 0; i < _values.Length; i++)
            if (_values[i] is { UsagePage: GenericDesktop, Usage: UsageHat })
                _hatOf[i] = HatCount++;
    }

    private static int Order(HidPadValue v) => (v.UsagePage, v.Usage) switch
    {
        (GenericDesktop, >= 0x30 and <= 0x35) => v.Usage - 0x30, // X, Y, Z, Rx, Ry, Rz
        (GenericDesktop, 0x36 or 0x37 or 0x38) => 6,             // Schieber, Drehregler, Rad
        (Simulation, UsageAccelerator) => 1,
        (Simulation, UsageBrake) => 5,
        (Simulation, 0xBB) => 6,                                 // Schubregler
        _ => -1,
    };

    /// <summary>Rohwert des Feldes <paramref name="index"/> in <paramref name="axes"/> (−1…1) bzw. <paramref name="hats"/> eintragen.</summary>
    public void Set(int index, uint raw, Span<float> axes, Span<byte> hats)
    {
        var v = _values[index];
        if (_axisOf[index] is >= 0 and int axis)
            axes[axis] = Normalize(raw, v);
        else if (_hatOf[index] is >= 0 and int hat)
            hats[hat] = Hat(raw, v);
    }

    internal static float Normalize(uint raw, HidPadValue v)
    {
        long min = v.LogicalMin, max = v.LogicalMax;
        if (max <= min)
            max = (1L << v.BitSize) - 1; // „FF FF“ als Höchstwert liest Windows als −1
        long value = min < 0 ? SignExtend(raw, v.BitSize) : raw;
        return max <= min ? 0f : Math.Clamp((value - min) / (float)(max - min) * 2f - 1f, -1f, 1f);
    }

    private static int SignExtend(uint raw, int bits) =>
        bits is <= 0 or >= 32 ? (int)raw : (int)(raw << (32 - bits)) >> (32 - bits);

    /// <summary>Steuerkreuz: acht Richtungen im Uhrzeigersinn ab „hoch“ (oder vier); außerhalb des Bereichs = losgelassen.</summary>
    internal static byte Hat(uint raw, HidPadValue v)
    {
        long position = (long)raw - v.LogicalMin, count = (long)v.LogicalMax - v.LogicalMin + 1;
        if (position < 0 || position >= count || count is not (4 or 8))
            return 0;
        return (count == 4 ? position * 2 : position) switch
        {
            0 => 1, 1 => 3, 2 => 2, 3 => 6, 4 => 4, 5 => 12, 6 => 8, _ => 9,
        };
    }

    /// <summary>
    /// Kennt die Datenbank nur die Trigger-Tasten, das Gerät meldet Bremse und Gaspedal aber auch analog (Google Stadia):
    /// die Analogwerte nehmen – Bremse ist der linke, Gaspedal der rechte Trigger.
    /// </summary>
    public GamepadMapping WithAnalogTriggers(GamepadMapping mapping)
    {
        int brake = Axis(UsageBrake), accelerator = Axis(UsageAccelerator);
        if (mapping.HasAnalogTriggers || brake < 0 || accelerator < 0)
            return mapping;
        return new GamepadMapping(mapping.Name,
        [
            .. mapping.Bindings.Where(b => b.Element is not (PadElement.LeftTrigger or PadElement.RightTrigger)),
            new PadBinding(PadElement.LeftTrigger, new PadSource(PadSourceKind.Axis, brake)),
            new PadBinding(PadElement.RightTrigger, new PadSource(PadSourceKind.Axis, accelerator)),
        ]);

        int Axis(ushort usage)
        {
            int i = Array.FindIndex(_values, v => v.UsagePage == Simulation && v.Usage == usage);
            return i < 0 ? -1 : _axisOf[i];
        }
    }

    /// <summary>Passt die Zuordnung zum Gerät (alle genannten Tasten, Achsen und Steuerkreuze vorhanden)?</summary>
    public bool Fits(GamepadMapping mapping, int buttons) => mapping.Bindings.All(b => b.Source.Kind switch
    {
        PadSourceKind.Button => b.Source.Index < buttons,
        PadSourceKind.Axis => b.Source.Index < AxisCount,
        _ => b.Source.Index < HatCount,
    });
}
