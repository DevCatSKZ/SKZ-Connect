using System.Text.RegularExpressions;
using Switch2Pro.Bridge.Usb;

namespace Switch2Pro.Bridge;

/// <summary>
/// Ein echter Xbox-Controller in der Geräteliste von Windows. <paramref name="HideIds"/>: alle Geräteinstanzen, über die
/// Programme ihn erreichen (XInput-Schnittstelle und HID-Geräte „IG_…“) – versteckt werden müssen alle.
/// </summary>
internal sealed partial record XboxDevice(string InstanceId, ushort Vendor, ushort Product, IReadOnlyList<string> HideIds)
{
    /// <summary>Hersteller, deren Controller Windows über XInput anbindet (Microsoft und Lizenznehmer).</summary>
    private static readonly HashSet<ushort> Vendors =
    [
        0x045E, 0x044F, 0x046D, 0x0738, 0x0E6F, 0x0F0D, 0x1038, 0x10F5, 0x1532, 0x1BAD, 0x1BB9, 0x20D6, 0x24C6, 0x2DC8, 0x2E24, 0x3285, 0x3537,
    ];

    /// <summary>Funkempfänger der Xbox 360: ein Gerät für bis zu vier Controller – nicht einzeln zu verstecken.</summary>
    private static bool IsReceiver(ushort vendor, ushort product) => vendor == 0x045E && product is 0x0291 or 0x02A9 or 0x0719;

    /// <summary>
    /// Aufbau der Instanz-IDs von Xbox-Controllern. Streng, weil der Helfer mit Adminrechten sie vom Benutzer annimmt: keine
    /// Leer- und Anführungszeichen. „IG_“ kennzeichnet HID-Geräte, die zu einem XInput-Controller gehören.
    /// </summary>
    [GeneratedRegex(@"\A(USB\\VID_(?<vid>[0-9A-F]{4})&PID_(?<pid>[0-9A-F]{4})(&MI_[0-9A-F]{2})?(&IG_[0-9A-F]{2})?" +
                    @"|HID\\VID_(?<vid>[0-9A-F]{4})&PID_(?<pid>[0-9A-F]{4})(&MI_[0-9A-F]{2})?&IG_[0-9A-F]{2}" +
                    @"|HID\\\{00001124-0000-1000-8000-00805F9B34FB\}_VID&[0-9A-F]{4}(?<vid>[0-9A-F]{4})_PID&(?<pid>[0-9A-F]{4})&IG_[0-9A-F]{2}" +
                    @"|(HID|BTHLEDEVICE)\\\{00001812-0000-1000-8000-00805F9B34FB\}[&_]DEV_VID&[0-9A-F]{2}(?<vid>[0-9A-F]{4})_PID&(?<pid>[0-9A-F]{4})_REV&[0-9A-F]{4}_[0-9A-F]{12}(&IG_[0-9A-F]{2})?)" +
                    @"\\[0-9A-Z&._-]{1,128}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex InstancePattern();

    /// <summary>Hersteller und Modell, wenn die Instanz-ID wie die eines Xbox-Controllers aufgebaut ist, sonst null.</summary>
    internal static (ushort Vendor, ushort Product)? ParseInstance(string instanceId)
    {
        var m = InstancePattern().Match(instanceId);
        if (!m.Success)
            return null;
        ushort vendor = Convert.ToUInt16(m.Groups["vid"].Value, 16), product = Convert.ToUInt16(m.Groups["pid"].Value, 16);
        return Vendors.Contains(vendor) && !IsReceiver(vendor, product) ? (vendor, product) : null;
    }

    public static bool IsXboxInstance(string instanceId) => ParseInstance(instanceId) is not null;

    /// <summary>Alle echten, angeschlossenen Xbox-Controller (virtuelle nie).</summary>
    public static List<XboxDevice> Find()
    {
        var hid = UsbNative.GetInterfacePaths(UsbNative.HidInterface).Where(p => p.Contains("&ig_", StringComparison.OrdinalIgnoreCase))
            .Select(UsbNative.GetInstanceId).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(id => (Id: id, Chain: Chain(id))).ToList();
        var result = new List<XboxDevice>();
        foreach (string id in UsbNative.GetInterfacePaths(UsbNative.XusbInterface).Select(UsbNative.GetInstanceId).OfType<string>()
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!DeviceTree.IsPhysicalInstance(id))
                continue;
            var chain = Chain(id);
            // HID-Geräte darunter oder darüber gehören zum selben Controller.
            var ids = hid.Where(h => h.Chain.Contains(id, StringComparer.OrdinalIgnoreCase) || chain.Contains(h.Id, StringComparer.OrdinalIgnoreCase))
                .Select(h => h.Id).Prepend(id).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            // Unbekannter Aufbau: Vendor 0 – zählt als Gerät mit, wird aber nie übernommen.
            var model = ids.All(IsXboxInstance) ? ParseInstance(id)!.Value : ((ushort)0, (ushort)0);
            result.Add(new XboxDevice(id, model.Item1, model.Item2, ids));
        }
        return result;

        static List<string> Chain(string id) => [.. UsbNative.GetDeviceChain(id, 32).Select(n => n.InstanceId)];
    }

    /// <summary>
    /// Welches Gerät steckt hinter dem neuen XInput-Platz? XInput nennt nur Hersteller und Modell. Eindeutig muss es sein:
    /// Würde das falsche versteckt, käme im Spiel nichts mehr an, und ein eigenes virtuelles Pad als Eingabe ergäbe eine
    /// Endlosschleife. Deshalb null (Controller bleibt, wie er ist), wenn nicht jedem freien Platz genau ein Gerät gegenübersteht
    /// oder für die virtuellen Controller nicht genug XInput-Plätze übrig sind (es gibt nur vier).
    /// </summary>
    /// <param name="devices">Echte Geräte, die noch nicht übernommen sind.</param>
    /// <param name="slots">Plätze echter, noch nicht übernommener Controller.</param>
    /// <param name="freeSlots">Unbelegte XInput-Plätze.</param>
    internal static XboxDevice? Pick(IReadOnlyList<XboxDevice> devices, int slots, int freeSlots, (ushort Vendor, ushort Product)? model)
    {
        if (devices.Count == 0 || devices.Count != slots || freeSlots < slots)
            return null;
        var known = devices.Where(d => d.Vendor != 0).ToList();
        if (known.Count != devices.Count)
            return null;
        if (devices.Count == 1)
            return model is null || model.Value.Vendor == devices[0].Vendor ? devices[0] : null;
        // Mehrere: nur mit genauem Modell. Zwei gleiche sind austauschbar, denn übernommen werden dann beide.
        return model is { } m ? devices.FirstOrDefault(d => d.Vendor == m.Vendor && d.Product == m.Product) : null;
    }
}
