using Switch2Pro.Bridge.Links;
using Switch2Pro.Bridge.Usb;
using Switch2Pro.Protocol;

namespace Switch2Pro.Bridge;

/// <summary>Woher ein Eintrag der Seite „Was sehen Spiele?“ kommt.</summary>
internal enum SeenAs
{
    /// <summary>Virtueller Controller von SKZ Connect.</summary>
    Virtual,
    /// <summary>Original – so soll es sein.</summary>
    Original,
    /// <summary>Original zusätzlich zum virtuellen Controller desselben Spielers: doppelt.</summary>
    Duplicate,
    /// <summary>Controller, den SKZ Connect nicht verwaltet.</summary>
    Unmanaged,
    /// <summary>Virtueller Controller eines anderen Programms.</summary>
    OtherProgram,
}

/// <summary>Ein Controller, wie ihn ein gewöhnliches Spiel sieht. <paramref name="Player"/> = Spielerplatz (ab 0), falls bekannt.</summary>
internal sealed record SeenController(string Name, SeenAs As, int? Player = null, OutputMode? Pad = null);

/// <summary>
/// Liste der Controller aus Sicht der Spiele. SKZ Connect selbst sieht auch versteckte Geräte, deshalb wird die Sicht aus
/// Geräteliste, Stand von HidHide und eigenen Spielern zusammengesetzt.
/// </summary>
internal static class GameControllers
{
    /// <param name="Pad">Eigener virtueller Controller; null = keiner (Original oder Xbox über XInput).</param>
    /// <param name="Devices">Instanz-IDs der Originale.</param>
    internal sealed record PlayerInfo(int Index, string Name, OutputMode? Pad, IReadOnlyList<string> Devices, bool Native = false);

    /// <param name="Ids">Alle Instanz-IDs, über die Programme das Gerät erreichen – versteckt ist es erst, wenn es alle sind.</param>
    internal sealed record Device(string Name, IReadOnlyList<string> Ids);

    /// <summary>Angeschlossene Gamepads: echte und wie viele virtuelle am ViGEm-Bus hängen (alle Programme).</summary>
    internal sealed record Scan(IReadOnlyList<Device> Physical, int VirtualXbox, int VirtualPlayStation);

    /// <param name="hidden">Von HidHide versteckte Instanz-IDs; leer, wenn HidHide fehlt oder ausgeschaltet ist.</param>
    internal static List<SeenController> Build(IReadOnlyList<PlayerInfo> players, Scan scan, IReadOnlySet<string> hidden)
    {
        var result = new List<SeenController>();
        var visible = scan.Physical.Where(d => !d.Ids.All(hidden.Contains)).ToList();
        foreach (var player in players.OrderBy(p => p.Index))
        {
            if (player.Pad is { } pad)
                result.Add(new(player.Name, SeenAs.Virtual, player.Index, pad));
            var own = visible.Where(d => d.Ids.Any(id => player.Devices.Contains(id, StringComparer.OrdinalIgnoreCase))).ToList();
            if (own.Count > 0)
                result.Add(new(player.Name, player.Pad is null ? SeenAs.Original : SeenAs.Duplicate, player.Index));
            else if (player.Native)
                result.Add(new(player.Name, SeenAs.Original, player.Index));
            visible.RemoveAll(own.Contains);
        }
        // Xbox über XInput: Welches Gerät zu welchem Spieler gehört, nennt Windows nicht. Es genügt, nichts zweimal aufzuführen.
        int native = players.Count(p => p.Native && p.Devices.Count == 0);
        foreach (var device in visible.Where(d => d.Ids.Any(XboxDevice.IsXboxInstance)).Take(native).ToList())
            visible.Remove(device);
        result.AddRange(visible.Select(d => new SeenController(d.Name, SeenAs.Unmanaged)));
        Foreign("Xbox 360 Controller", scan.VirtualXbox, OutputMode.Xbox360);
        Foreign("DualShock 4", scan.VirtualPlayStation, OutputMode.DualShock4);
        return result;

        void Foreign(string name, int count, OutputMode mode)
        {
            for (int i = players.Count(p => p.Pad == mode); i < count; i++)
                result.Add(new(name, SeenAs.OtherProgram, Pad: mode));
        }
    }

    /// <summary>Stand dieses Spielers für <see cref="Build"/>.</summary>
    internal static PlayerInfo Describe(Player player, Settings settings)
    {
        var links = player.Links;
        bool native = links.Count > 0 && links.All(l => l.Native);
        return new PlayerInfo(player.Index, player.DisplayName(settings), native || player.Original ? null : player.Output,
            [.. links.SelectMany(l => l.HideIds)], native);
    }

    /// <summary>Alles einlesen (Geräteliste und HidHide; dauert, nicht auf dem Oberflächen-Thread).</summary>
    public static async Task<List<SeenController>> ReadAsync(IReadOnlyList<PlayerInfo> players)
    {
        var state = await HidHide.ReadStateAsync();
        var hidden = new HashSet<string>(state is { Cloaked: true } ? state.Devices : [], StringComparer.OrdinalIgnoreCase);
        return Build(players, await Task.Run(ScanDevices), hidden);
    }

    private static Scan ScanDevices()
    {
        var physical = new List<Device>();
        int playStation = 0;
        foreach (string path in UsbNative.GetInterfacePaths(UsbNative.HidInterface))
        {
            // „IG_“ gehört zu einem XInput-Controller und zählt dort.
            if (path.Contains("&ig_", StringComparison.OrdinalIgnoreCase) || UsbNative.GetInstanceId(path) is not { } id
                || ReadGamepadName(path) is not { } name)
                continue;
            if (DeviceTree.IsPhysicalInstance(id))
                physical.Add(new Device(name, [id]));
            else if (DeviceTree.IsViGEmInstance(id))
                playStation++;
        }
        foreach (var xbox in XboxDevice.Find())
            physical.Add(new Device(XInput.ProductName(xbox.Vendor, xbox.Product) ?? "Xbox-Controller", xbox.HideIds));
        int xbox360 = UsbNative.GetInterfacePaths(UsbNative.XusbInterface).Select(UsbNative.GetInstanceId).OfType<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase).Count(DeviceTree.IsViGEmInstance);
        return new Scan(physical, xbox360, playStation);
    }

    /// <summary>Name des Gamepads an dieser HID-Schnittstelle; null, wenn es keines ist oder es sich nicht öffnen lässt.</summary>
    private static string? ReadGamepadName(string path)
    {
        try
        {
            using var device = UsbNative.Open(path, 0);
            if (UsbNative.GetHidCaps(device) is not { UsagePage: 0x01, Usage: 0x04 or 0x05 })
                return null;
            return UsbNative.GetHidString(device, serial: false) is { Length: > 0 } name ? name.Trim() : "Gamepad";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return null;
        }
    }
}
