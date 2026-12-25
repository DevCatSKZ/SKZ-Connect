// Teile nach SDL (zlib-Lizenz), angepasst – siehe THIRD-PARTY-NOTICES.md, Abschnitt B.1.

namespace Switch2Pro.Protocol;

/// <summary>Achse eines Linux-Eingabegeräts (struct input_absinfo).</summary>
public readonly record struct EvdevAxis(int Min, int Max, int Value = 0, int Resolution = 0);

/// <summary>Ein Eingabegerät des Linux-Kernels (<c>/dev/input/eventN</c>) mit allem, was es laut Kernel kann.</summary>
public sealed record EvdevInfo
{
    public required string Path { get; init; }
    public ushort Bus { get; init; }
    public ushort Vendor { get; init; }
    public ushort Product { get; init; }
    public ushort Version { get; init; }
    public string Name { get; init; } = "";
    public string Phys { get; init; } = "";
    /// <summary>Kennung des Geräts, bei Bluetooth die Adresse (kann leer sein).</summary>
    public string Uniq { get; init; } = "";
    /// <summary>Gerät in /sys, zu dem dieser Eingang gehört; leer, wenn nicht feststellbar (Android).</summary>
    public string Parent { get; init; } = "";
    public IReadOnlySet<int> Keys { get; init; } = new HashSet<int>();
    public IReadOnlyDictionary<int, EvdevAxis> Axes { get; init; } = new Dictionary<int, EvdevAxis>();
    /// <summary>Kann vibrieren (FF_RUMBLE).</summary>
    public bool Rumble { get; init; }

    /// <summary>N aus „eventN“ (Reihenfolge des Anmeldens).</summary>
    public int Number => int.TryParse(Path.AsSpan(Path.LastIndexOf("event", StringComparison.Ordinal) is >= 0 and int i ? i + 5 : 0), out int n) ? n : 0;
}

/// <summary>Aufgabe eines Eingabegeräts innerhalb eines Controllers – der Kernel legt oft mehrere je Controller an.</summary>
public enum EvdevRole
{
    None,
    Gamepad,
    Motion,
    Touchpad,
    WiiRemote,
    WiiAccelerometer,
    WiiMotionPlus,
    WiiNunchuk,
    WiiClassic,
    WiiUPro,
}

/// <summary>Zusammengehörige Eingabegeräte eines Controllers.</summary>
public sealed record EvdevController(ControllerKind Kind, string Name, string Address, IReadOnlyList<(EvdevInfo Info, EvdevRole Role)> Nodes)
{
    /// <summary>Gerät mit den Tasten – daran hängt auch die Vibration.</summary>
    public EvdevInfo Main => Nodes[0].Info;
}

/// <summary>Tasten- und Achsennummern aus linux/input-event-codes.h.</summary>
internal static class EvdevCode
{
    public const int Key = 1, Abs = 3, Syn = 0, SynReport = 0, SynDropped = 3;
    public const int KeyUp = 103, KeyLeft = 105, KeyRight = 106, KeyDown = 108, KeyBack = 158, KeyRecord = 167, KeyHomepage = 172,
        KeyNext = 0x197, KeyPrevious = 0x19C, KeyMax = 0x2FF;
    public const int Button1 = 0x101, Button2 = 0x102, MouseLeft = 0x110, Joystick = 0x120,
        South = 0x130, East = 0x131, C = 0x132, North = 0x133, West = 0x134, Z = 0x135, TL = 0x136, TR = 0x137, TL2 = 0x138, TR2 = 0x139,
        Select = 0x13A, Start = 0x13B, Mode = 0x13C, ThumbL = 0x13D, ThumbR = 0x13E,
        DpadUp = 0x220, DpadDown = 0x221, DpadLeft = 0x222, DpadRight = 0x223,
        GripL = 0x224, GripR = 0x225, GripL2 = 0x226, GripR2 = 0x227,
        TriggerHappyLeft = 0x2C0, TriggerHappyRight = 0x2C1, TriggerHappyUp = 0x2C2, TriggerHappyDown = 0x2C3;
    public const int X = 0, Y = 1, AbsZ = 2, RX = 3, RY = 4, RZ = 5, Gas = 9, Brake = 10, Hat0X = 0x10, Hat0Y = 0x11, Hat1X = 0x12, Hat1Y = 0x13,
        Hat2X = 0x14, Hat2Y = 0x15, Hat3Y = 0x17, MtSlot = 0x2F, MtX = 0x35, MtY = 0x36, MtTracking = 0x39, AbsMax = 0x3F;
}

/// <summary>
/// Erkennt unter den Eingabegeräten des Kernels Controller, die SKZ Connect übernehmen kann: PlayStation, Xbox, Wii,
/// Switch Pro und die Gamepads der <see cref="GamepadDatabase"/>. Unbekannte Geräte und virtuelle Controller bleiben unberührt.
/// </summary>
public static class EvdevControllers
{
    private const ushort Sony = 0x054C, Microsoft = 0x045E, Nintendo = 0x057E, Valve = 0x28DE;
    private const string WiiName = "Nintendo Wii Remote";
    /// <summary>Kennzeichnung unserer eigenen virtuellen Controller (UI_SET_PHYS bzw. Gerätename).</summary>
    public const string OwnPhys = "skzconnect/", OwnName = "SKZ Connect";

    /// <summary>Vom Kernel oder einem Programm erzeugt (uinput), also kein echtes Gerät – uns selbst nie als Eingabe nehmen.</summary>
    public static bool IsVirtual(EvdevInfo d) =>
        d.Bus == 0x06
        || d.Phys.StartsWith(OwnPhys, StringComparison.Ordinal)
        || d.Name.StartsWith(OwnName, StringComparison.Ordinal)
        || d.Parent.StartsWith("/sys/devices/virtual/input", StringComparison.Ordinal)
        || d is { Vendor: Valve, Product: 0x11FF }; // virtueller Controller von Steam

    /// <summary>Alle Controller aus der Geräteliste, in der Reihenfolge ihres Anmeldens.</summary>
    public static List<EvdevController> Find(IEnumerable<EvdevInfo> devices)
    {
        // Steam Controller und die Tasten des Steam Deck verwaltet Steam selbst.
        var nodes = devices.Where(d => d.Vendor != Valve && !IsVirtual(d)).OrderBy(d => d.Number).ToList();
        var result = new List<EvdevController>();
        FindWii(nodes, result);
        var used = new HashSet<EvdevInfo>(ReferenceEqualityComparer.Instance);
        foreach (var d in nodes)
        {
            if (d.Name.StartsWith(WiiName, StringComparison.Ordinal) || EvdevLayout.For(d) is not { } layout)
                continue;
            var parts = new List<(EvdevInfo, EvdevRole)> { (d, EvdevRole.Gamepad) };
            if (layout.Kind.IsPlayStation())
            {
                AddPart(EvdevRole.Motion, IsMotion);
                AddPart(EvdevRole.Touchpad, IsTouchpad);
            }
            result.Add(new EvdevController(layout.Kind, layout.Name, AddressOf(d), parts));

            void AddPart(EvdevRole role, Func<EvdevInfo, bool> matches)
            {
                if (nodes.FirstOrDefault(n => !used.Contains(n) && matches(n) && SameDevice(d, n)) is { } part)
                {
                    used.Add(part);
                    parts.Add((part, role));
                }
            }
        }
        return [.. result.OrderBy(c => c.Main.Number)];
    }

    private static bool IsMotion(EvdevInfo d) =>
        d.Name.EndsWith("Motion Sensors", StringComparison.Ordinal) && d.Axes.ContainsKey(EvdevCode.RX) && d.Axes.ContainsKey(EvdevCode.X);

    private static bool IsTouchpad(EvdevInfo d) =>
        d.Name.EndsWith("Touchpad", StringComparison.Ordinal) && d.Axes.ContainsKey(EvdevCode.MtX) && d.Axes.ContainsKey(EvdevCode.MtY);

    /// <summary>Gehören zwei Eingänge zum selben Controller? Am sichersten über /sys, sonst über Adresse und Modell.</summary>
    private static bool SameDevice(EvdevInfo a, EvdevInfo b)
    {
        if (a.Vendor != b.Vendor || a.Product != b.Product)
            return false;
        if (a.Parent.Length > 0 && b.Parent.Length > 0)
            return a.Parent == b.Parent;
        return a.Uniq.Length > 0 ? string.Equals(a.Uniq, b.Uniq, StringComparison.OrdinalIgnoreCase) : a.Phys == b.Phys;
    }

    /// <summary>
    /// Kennung, unter der Spielerplatz und Belegung gemerkt werden: die Bluetooth-Adresse, sonst Modell und Anschluss.
    /// </summary>
    private static string AddressOf(EvdevInfo d)
    {
        if (BtAddress.TryNormalize(d.Uniq, out string address) && !BtAddress.IsEmpty(address))
            return address;
        string place = d.Phys.Length > 0 ? d.Phys : d.Parent.Length > 0 ? d.Parent[(d.Parent.LastIndexOf('/') + 1)..] : d.Name;
        return $"{d.Vendor:X4}:{d.Product:X4}@{place}";
    }

    /// <summary>
    /// hid-wiimote legt für Fernbedienung, Sensoren und Erweiterung je ein Gerät an – ohne Adresse. Zusammen gehören
    /// Geräte mit demselben Eintrag in /sys; ist der unbekannt, die nach einer Fernbedienung angemeldeten.
    /// </summary>
    private static void FindWii(List<EvdevInfo> nodes, List<EvdevController> result)
    {
        var groups = new List<List<(EvdevInfo Info, EvdevRole Role)>>();
        var parts = nodes.Select(n => (Info: n, Role: WiiRole(n))).Where(p => p.Role != EvdevRole.None).ToList();
        foreach (var core in parts.Where(p => p.Role == EvdevRole.WiiRemote))
            groups.Add([core]);
        foreach (var part in parts.Where(p => p.Role != EvdevRole.WiiRemote))
        {
            var group = part.Info.Parent.Length > 0
                ? groups.FirstOrDefault(g => g[0].Info.Parent == part.Info.Parent)
                : groups.LastOrDefault(g => g[0].Info.Number < part.Info.Number && g.All(p => p.Role != part.Role))
                    ?? groups.FirstOrDefault(g => g.All(p => p.Role != part.Role));
            if (group is not null)
                group.Add(part);
            else if (part.Role == EvdevRole.WiiUPro)
                groups.Add([part]); // der Wii U Pro Controller meldet keine Fernbedienung
        }
        foreach (var group in groups)
        {
            var main = group.FirstOrDefault(p => p.Role == EvdevRole.WiiUPro);
            bool pro = main.Info is not null;
            if (!pro)
                main = group[0];
            var kind = pro ? ControllerKind.WiiUPro : ControllerKind.WiiRemote;
            result.Add(new EvdevController(kind, kind.DisplayName(), AddressOf(main.Info!), [main, .. group.Where(p => p != main)]));
        }
    }

    private static EvdevRole WiiRole(EvdevInfo d) => !d.Name.StartsWith(WiiName, StringComparison.Ordinal) ? EvdevRole.None : d.Name[WiiName.Length..] switch
    {
        "" => EvdevRole.WiiRemote,
        " Accelerometer" => EvdevRole.WiiAccelerometer,
        " Motion Plus" => EvdevRole.WiiMotionPlus,
        " Nunchuk" => EvdevRole.WiiNunchuk,
        " Classic Controller" => EvdevRole.WiiClassic,
        " Pro Controller" => EvdevRole.WiiUPro,
        _ => EvdevRole.None, // Zeiger, Balance Board, Instrumente
    };

    internal static ControllerKind KindOf(EvdevInfo d)
    {
        if (d is { Vendor: Nintendo, Product: Switch1.ProControllerProductId })
            return ControllerKind.Pro1;
        if (PlayStationDevices.Find(d.Vendor, d.Product) is { } model)
            return model.Kind;
        if (d.Vendor == Microsoft || d.Name.Contains("Xbox", StringComparison.OrdinalIgnoreCase) || d.Name.Contains("X-Box", StringComparison.OrdinalIgnoreCase))
            return ControllerKind.XboxController;
        return ControllerKind.Gamepad;
    }

    internal static bool IsSony(EvdevInfo d) => d.Vendor == Sony;
}

/// <summary>Zuordnung der Tasten- und Achsennummern eines Eingabegeräts zu Bedienelementen.</summary>
internal sealed class EvdevLayout
{
    private readonly Dictionary<int, int> _buttons = [], _axes = [];

    public ControllerKind Kind { get; private init; }
    public string Name { get; private init; } = "";
    public GamepadMapping Mapping { get; private set; } = new("", []);
    public int ButtonCount => _buttons.Count;
    public int AxisCount => _axes.Count;

    /// <summary>Taste bzw. Achse in der Zählweise von SDL (SDL_sysjoystick.c); −1 = gibt es nicht.</summary>
    public int Button(int code) => _buttons.GetValueOrDefault(code, -1);
    public int Axis(int code) => _axes.GetValueOrDefault(code, -1);

    private EvdevLayout(EvdevInfo d)
    {
        // SDL zählt erst die Tasten ab BTN_JOYSTICK, dann die darunter; Steuerkreuz-Achsen zählen nicht als Achsen.
        foreach (int code in d.Keys.Where(k => k >= EvdevCode.Joystick).Order().Concat(d.Keys.Where(k => k < EvdevCode.Joystick).Order()))
            _buttons[code] = _buttons.Count;
        foreach (int code in d.Axes.Keys.Where(a => a is < EvdevCode.Hat0X or > EvdevCode.Hat3Y and < EvdevCode.AbsMax + 1).Order())
            _axes[code] = _axes.Count;
    }

    /// <summary>null = kein Gamepad oder keines, dessen Tasten wir kennen.</summary>
    public static EvdevLayout? For(EvdevInfo d)
    {
        bool gamepad = d.Keys.Any(k => k is >= EvdevCode.Joystick and < 0x140) && (d.Axes.ContainsKey(EvdevCode.X) || d.Axes.ContainsKey(EvdevCode.Hat0X));
        if (!gamepad || d.Axes.ContainsKey(EvdevCode.MtX))
            return null;
        var kind = EvdevControllers.KindOf(d);
        var layout = new EvdevLayout(d) { Kind = kind, Name = kind == ControllerKind.Gamepad && d.Name.Length > 0 ? d.Name : kind.DisplayName() };
        var id = new GamepadId(d.Bus, d.Vendor, d.Product, d.Version);
        var mapping = layout.FromDriver(d) ?? GamepadDatabase.Find(GamepadPlatform.Linux, id, layout.Fits);
        if (mapping is null)
            return null;
        layout.Mapping = mapping;
        return layout;
    }

    private bool Fits(GamepadMapping mapping) => mapping.Bindings.All(b => b.Source.Kind switch
    {
        PadSourceKind.Button => b.Source.Index < ButtonCount,
        PadSourceKind.Axis => b.Source.Index < AxisCount,
        _ => b.Source.Index < 4,
    });

    /// <summary>
    /// Feste Belegung der Kernel-Treiber hid-playstation/hid-sony, hid-nintendo und xpad sowie der Xbox-Controller über
    /// Bluetooth. Die Treiber melden kein BTN_C; ist es da, liefert der allgemeine HID-Treiber fortlaufend gezählte Tasten.
    /// </summary>
    private GamepadMapping? FromDriver(EvdevInfo d)
    {
        bool plain = d.Keys.Contains(EvdevCode.C);
        bool Has(params int[] axes) => axes.All(d.Axes.ContainsKey);
        if (!d.Keys.Contains(EvdevCode.South) || !Has(EvdevCode.X, EvdevCode.Y))
            return null;
        switch (Kind)
        {
            case ControllerKind.DualShock4 or ControllerKind.DualSense when EvdevControllers.IsSony(d) && !plain && Has(EvdevCode.RX, EvdevCode.RY, EvdevCode.AbsZ, EvdevCode.RZ):
                return Build(top: EvdevCode.North, left: EvdevCode.West, EvdevCode.RX, EvdevCode.RY, EvdevCode.AbsZ, EvdevCode.RZ);
            case ControllerKind.Pro1 when !plain && Has(EvdevCode.RX, EvdevCode.RY):
                return Build(EvdevCode.North, EvdevCode.West, EvdevCode.RX, EvdevCode.RY, -1, -1);
            // Xbox über Bluetooth (ab Firmware 2017): rechter Stick auf Z/RZ, Trigger als Bremse und Gaspedal.
            case ControllerKind.XboxController when Has(EvdevCode.AbsZ, EvdevCode.RZ, EvdevCode.Gas, EvdevCode.Brake):
                return Build(EvdevCode.West, EvdevCode.North, EvdevCode.AbsZ, EvdevCode.RZ, EvdevCode.Brake, EvdevCode.Gas);
            // xpad: BTN_X und BTN_Y nach Beschriftung – X links, Y oben.
            case ControllerKind.XboxController when !plain && Has(EvdevCode.RX, EvdevCode.RY, EvdevCode.AbsZ, EvdevCode.RZ):
                return Build(EvdevCode.West, EvdevCode.North, EvdevCode.RX, EvdevCode.RY, EvdevCode.AbsZ, EvdevCode.RZ);
            default:
                return null;
        }
    }

    private GamepadMapping Build(int top, int left, int rightX, int rightY, int leftTrigger, int rightTrigger)
    {
        var b = new List<PadBinding>();
        void Key(PadElement element, params int[] codes)
        {
            foreach (int code in codes)
                if (Button(code) is >= 0 and int i)
                    b.Add(new PadBinding(element, new PadSource(PadSourceKind.Button, i)));
        }
        void Abs(PadElement element, int code)
        {
            if (Axis(code) is >= 0 and int i)
                b.Add(new PadBinding(element, new PadSource(PadSourceKind.Axis, i)));
        }
        Key(PadElement.A, EvdevCode.South);
        Key(PadElement.B, EvdevCode.East);
        Key(PadElement.X, left);
        Key(PadElement.Y, top);
        Key(PadElement.LeftShoulder, EvdevCode.TL);
        Key(PadElement.RightShoulder, EvdevCode.TR);
        Key(PadElement.Back, EvdevCode.Select, EvdevCode.KeyBack);
        Key(PadElement.Start, EvdevCode.Start);
        Key(PadElement.Guide, EvdevCode.Mode, EvdevCode.KeyHomepage);
        Key(PadElement.LeftStick, EvdevCode.ThumbL);
        Key(PadElement.RightStick, EvdevCode.ThumbR);
        Key(PadElement.Misc1, EvdevCode.KeyRecord);
        if (Kind == ControllerKind.Pro1)
            Key(PadElement.Misc1, EvdevCode.Z); // Aufnahme-Taste
        Key(PadElement.Paddle1, EvdevCode.GripR, EvdevCode.GripR2);
        Key(PadElement.Paddle2, EvdevCode.GripL, EvdevCode.GripL2);
        Key(PadElement.DpUp, EvdevCode.DpadUp, EvdevCode.TriggerHappyUp);
        Key(PadElement.DpDown, EvdevCode.DpadDown, EvdevCode.TriggerHappyDown);
        Key(PadElement.DpLeft, EvdevCode.DpadLeft, EvdevCode.TriggerHappyLeft);
        Key(PadElement.DpRight, EvdevCode.DpadRight, EvdevCode.TriggerHappyRight);
        foreach (var (element, mask) in ((PadElement, int)[])[(PadElement.DpUp, 1), (PadElement.DpRight, 2), (PadElement.DpDown, 4), (PadElement.DpLeft, 8)])
            b.Add(new PadBinding(element, new PadSource(PadSourceKind.Hat, 0, HatMask: mask)));
        Abs(PadElement.LeftX, EvdevCode.X);
        Abs(PadElement.LeftY, EvdevCode.Y);
        Abs(PadElement.RightX, rightX);
        Abs(PadElement.RightY, rightY);
        if (leftTrigger >= 0)
        {
            Abs(PadElement.LeftTrigger, leftTrigger);
            Abs(PadElement.RightTrigger, rightTrigger);
        }
        else
        {
            Key(PadElement.LeftTrigger, EvdevCode.TL2);
            Key(PadElement.RightTrigger, EvdevCode.TR2);
        }
        return new GamepadMapping(Name, b);
    }
}
