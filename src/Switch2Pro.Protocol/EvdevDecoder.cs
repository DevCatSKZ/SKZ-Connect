namespace Switch2Pro.Protocol;

/// <summary>
/// Setzt die Ereignisse der Eingabegeräte eines Controllers (<see cref="EvdevController"/>) zum einheitlichen Zustand
/// zusammen. Nach jedem abgeschlossenen Bericht (SYN_REPORT) steht er in <see cref="State"/>.
/// Nicht threadsicher: alle Geräte eines Controllers auf einem Thread bzw. unter einer Sperre lesen.
/// </summary>
public sealed class EvdevDecoder
{
    private sealed class Node(EvdevInfo info, EvdevRole role)
    {
        public EvdevInfo Info { get; } = info;
        public EvdevRole Role { get; } = role;
        public Dictionary<int, int> Values { get; } = info.Axes.ToDictionary(a => a.Key, a => a.Value.Value);
        public HashSet<int> Pressed { get; } = [];
        public bool Dropped;

        public int Abs(int code) => Values.GetValueOrDefault(code);
        public bool Key(int code) => Pressed.Contains(code);
    }

    private readonly List<Node> _nodes = [];
    private readonly EvdevLayout? _layout;
    private readonly bool[] _buttons;
    private readonly float[] _axes;
    private readonly byte[] _hats = new byte[4];
    private readonly WiiParser.GyroZero _gyroZero = new();
    /// <summary>hid-wiimote meldet so viele Schritte je °/s: RX = Gieren, RY = Rollen, RZ = Nicken.</summary>
    private const float WiiGyroSteps = 8192f * 9f / 440f;
    private (float Yaw, float Roll, float Pitch) _wiiGyro;
    private readonly TouchPoint[] _touch = new TouchPoint[2];
    private int _slot;

    public ControllerKind Kind { get; }
    public ControllerState State { get; private set; }
    /// <summary>Erweiterung einer Wii-Fernbedienung (sonst None).</summary>
    public WiiExtension Extension { get; private set; }

    public EvdevDecoder(EvdevController controller)
    {
        Kind = controller.Kind;
        _layout = controller.Nodes[0].Role == EvdevRole.Gamepad ? EvdevLayout.For(controller.Main) : null;
        _buttons = new bool[_layout?.ButtonCount ?? 0];
        _axes = new float[_layout?.AxisCount ?? 0];
        foreach (var (info, role) in controller.Nodes)
            _nodes.Add(new Node(info, role));
        UpdateExtension();
        if (_layout is not null)
            foreach (var (code, value) in _nodes[0].Values)
                SetAxis(_nodes[0], code, value);
        State = Build();
    }

    public DeviceCalibration Calibration => Kind is ControllerKind.WiiRemote or ControllerKind.WiiUPro
        ? Wii.DefaultCalibration(Kind == ControllerKind.WiiUPro ? WiiExtension.WiiUPro : Extension)
        : GamepadMapping.Calibration;

    /// <summary>Weiteres Gerät desselben Controllers, z. B. ein eben angesteckter Nunchuk.</summary>
    public void Add(EvdevInfo info, EvdevRole role)
    {
        _nodes.Add(new Node(info, role));
        UpdateExtension();
    }

    /// <summary>Gerät ist weg (Erweiterung abgezogen): Seine Tasten und Sticks gelten als losgelassen.</summary>
    public void Remove(string path)
    {
        _nodes.RemoveAll(n => n.Info.Path == path);
        UpdateExtension();
        State = Build();
    }

    private void UpdateExtension()
    {
        if (Kind != ControllerKind.WiiRemote)
            return;
        bool motionPlus = Part(EvdevRole.WiiMotionPlus) is not null;
        Extension = Part(EvdevRole.WiiNunchuk) is not null ? motionPlus ? WiiExtension.MotionPlusNunchuk : WiiExtension.Nunchuk
            : Part(EvdevRole.WiiClassic) is not null ? motionPlus ? WiiExtension.MotionPlusClassic : WiiExtension.Classic
            : motionPlus ? WiiExtension.MotionPlus : WiiExtension.None;
    }

    private Node? Part(EvdevRole role) => _nodes.FirstOrDefault(n => n.Role == role);

    /// <summary>Ein Ereignis des Geräts <paramref name="path"/>. true = Bericht vollständig, <see cref="State"/> ist neu.</summary>
    public bool Process(string path, int type, int code, int value)
    {
        if (_nodes.FirstOrDefault(n => n.Info.Path == path) is not { } node)
            return false;
        if (type == EvdevCode.Syn)
        {
            if (code == EvdevCode.SynDropped)
            {
                // Puffer des Kernels übergelaufen: Was bis zum nächsten Bericht kommt, ist unvollständig. Tasten
                // loslassen – sonst bliebe eine hängen, deren Loslassen verloren ging.
                node.Dropped = true;
                node.Pressed.Clear();
                if (node.Role == EvdevRole.Gamepad)
                    Array.Clear(_buttons);
                return false;
            }
            if (code != EvdevCode.SynReport)
                return false;
            node.Dropped = false;
            if (node.Role == EvdevRole.WiiMotionPlus)
                _wiiGyro = _gyroZero.Apply((node.Abs(EvdevCode.RX) / WiiGyroSteps, node.Abs(EvdevCode.RY) / WiiGyroSteps, node.Abs(EvdevCode.RZ) / WiiGyroSteps));
            State = Build();
            return true;
        }
        if (node.Dropped)
            return false;
        if (type == EvdevCode.Key)
        {
            bool down = value != 0; // 2 = Wiederholung einer gehaltenen Taste
            if (down)
                node.Pressed.Add(code);
            else
                node.Pressed.Remove(code);
            if (node.Role == EvdevRole.Gamepad && _layout?.Button(code) is >= 0 and int button)
                _buttons[button] = down;
        }
        else if (type == EvdevCode.Abs)
        {
            node.Values[code] = value;
            if (node.Role == EvdevRole.Gamepad)
                SetAxis(node, code, value);
            else if (node.Role == EvdevRole.Touchpad)
                SetTouch(code, value);
        }
        return false;
    }

    private void SetAxis(Node node, int code, int value)
    {
        if (code is >= EvdevCode.Hat0X and <= EvdevCode.Hat3Y)
        {
            int hat = (code - EvdevCode.Hat0X) / 2;
            bool vertical = ((code - EvdevCode.Hat0X) & 1) != 0;
            var (negative, positive) = vertical ? ((byte)1, (byte)4) : ((byte)8, (byte)2);
            _hats[hat] = (byte)(_hats[hat] & ~(negative | positive) | (value < 0 ? negative : value > 0 ? positive : 0));
        }
        else if (_layout!.Axis(code) is >= 0 and int axis && node.Info.Axes[code] is { } range && range.Max > range.Min)
        {
            _axes[axis] = (value - (float)range.Min) / ((float)range.Max - range.Min) * 2f - 1f;
        }
    }

    private void SetTouch(int code, int value)
    {
        if (code == EvdevCode.MtSlot)
            _slot = value;
        else if (_slot is 0 or 1)
        {
            ref var p = ref _touch[_slot];
            p = code switch
            {
                EvdevCode.MtTracking => p with { Down = value >= 0, Id = value >= 0 ? (byte)(value & 0x7F) : p.Id },
                EvdevCode.MtX => p with { X = value },
                EvdevCode.MtY => p with { Y = value },
                _ => p,
            };
        }
    }

    private ControllerState Build() => Kind switch
    {
        ControllerKind.WiiRemote => BuildWii(),
        ControllerKind.WiiUPro => BuildWiiUPro(),
        _ => BuildGamepad(),
    };

    private ControllerState BuildGamepad()
    {
        if (_layout is null)
            return new ControllerState { Kind = Kind };
        var state = _layout.Mapping.Decode(_buttons, _axes, _hats, Kind);
        if (Part(EvdevRole.Motion) is { } motion)
            state = state with { Motion = SonyMotion(motion) };
        if (Part(EvdevRole.Touchpad) is { } touchpad)
        {
            state = state with
            {
                Touch = new TouchState(_touch[0], _touch[1], touchpad.Info.Axes[EvdevCode.MtY].Max + 1),
                Buttons = state.Buttons | (touchpad.Key(EvdevCode.MouseLeft) ? ProButtons.Capture : ProButtons.None),
            };
        }
        return state;
    }

    /// <summary>
    /// hid-playstation/hid-sony: Beschleunigung auf X/Y/Z, Drehung auf RX/RY/RZ, Schritte je g bzw. °/s als Auflösung der
    /// Achse. Achsen wie im Sony-Bericht (siehe <see cref="PlayStationPad"/>): X bleibt, Z wird Y, Y wird −Z.
    /// </summary>
    private static Motion SonyMotion(Node n)
    {
        short Accel(int code, int sign = 1) => Scale(code, sign * 4096f, 8192);
        short Gyro(int code, int sign = 1) => Scale(code, sign * 32767f / 2000f, 1024);
        return new Motion(Accel(EvdevCode.X), Accel(EvdevCode.AbsZ, -1), Accel(EvdevCode.Y),
            Gyro(EvdevCode.RX), Gyro(EvdevCode.RZ, -1), Gyro(EvdevCode.RY));

        short Scale(int code, float unit, int fallback)
        {
            int resolution = n.Info.Axes.GetValueOrDefault(code).Resolution;
            return Clamp(n.Abs(code) * unit / (resolution > 0 ? resolution : fallback));
        }
    }

    private static short Clamp(float v) => (short)Math.Clamp(MathF.Round(v), short.MinValue, short.MaxValue);

    /// <summary>Wie <see cref="WiiParser"/>, nur aus den Tasten- und Achsennummern von hid-wiimote.</summary>
    private ControllerState BuildWii()
    {
        var b = ProButtons.None;
        void Map(Node n, int code, ProButtons button)
        {
            if (n.Key(code))
                b |= button;
        }
        bool nunchuk = Extension.HasNunchuk(), classic = Extension.HasClassic(), sideways = !nunchuk && !classic;
        if (Part(EvdevRole.WiiRemote) is { } core)
        {
            // Quer gehalten (Steuerkreuz links): „hoch“ der Fernbedienung zeigt nach links usw.
            Map(core, EvdevCode.KeyUp, sideways ? ProButtons.Left : ProButtons.Up);
            Map(core, EvdevCode.KeyDown, sideways ? ProButtons.Right : ProButtons.Down);
            Map(core, EvdevCode.KeyLeft, sideways ? ProButtons.Down : ProButtons.Left);
            Map(core, EvdevCode.KeyRight, sideways ? ProButtons.Up : ProButtons.Right);
            Map(core, EvdevCode.KeyNext, ProButtons.Plus);
            Map(core, EvdevCode.KeyPrevious, ProButtons.Minus);
            Map(core, EvdevCode.Button1, ProButtons.Y);
            Map(core, EvdevCode.Button2, ProButtons.B);
            Map(core, EvdevCode.South, ProButtons.A);  // BTN_A
            Map(core, EvdevCode.East, ProButtons.ZR);  // BTN_B: Abzug
            Map(core, EvdevCode.Mode, ProButtons.Home);
        }
        int lx = 2048, ly = 2048, rx = 2048, ry = 2048;
        if (nunchuk && Part(EvdevRole.WiiNunchuk) is { } n1)
        {
            (lx, ly) = (Raw(n1.Abs(EvdevCode.Hat0X), 16), Raw(n1.Abs(EvdevCode.Hat0Y), 16));
            Map(n1, EvdevCode.C, ProButtons.L);
            Map(n1, EvdevCode.Z, ProButtons.ZL);
        }
        else if (classic && Part(EvdevRole.WiiClassic) is { } c)
        {
            (lx, ly) = (Raw(c.Abs(EvdevCode.Hat1X), 64), Raw(c.Abs(EvdevCode.Hat1Y), 64));
            (rx, ry) = (Raw(c.Abs(EvdevCode.Hat2X), 64), Raw(c.Abs(EvdevCode.Hat2Y), 64));
            Map(c, EvdevCode.South, ProButtons.A); // hier nach Beschriftung: BTN_A, BTN_B, BTN_X, BTN_Y
            Map(c, EvdevCode.East, ProButtons.B);
            Map(c, EvdevCode.North, ProButtons.X);
            Map(c, EvdevCode.West, ProButtons.Y);
            Map(c, EvdevCode.TL, ProButtons.L);
            Map(c, EvdevCode.TR, ProButtons.R);
            Map(c, EvdevCode.TL2, ProButtons.ZL);
            Map(c, EvdevCode.TR2, ProButtons.ZR);
            Map(c, EvdevCode.KeyNext, ProButtons.Plus);
            Map(c, EvdevCode.KeyPrevious, ProButtons.Minus);
            Map(c, EvdevCode.Mode, ProButtons.Home);
            Map(c, EvdevCode.KeyUp, ProButtons.Up);
            Map(c, EvdevCode.KeyDown, ProButtons.Down);
            Map(c, EvdevCode.KeyLeft, ProButtons.Left);
            Map(c, EvdevCode.KeyRight, ProButtons.Right);
        }
        return new ControllerState
        {
            Kind = Kind, Buttons = b, LeftX = lx, LeftY = ly, RightX = rx, RightY = ry, Motion = WiiMotion(sideways),
        };

        static int Raw(int value, int steps) => Math.Clamp(2048 + value * steps, 0, 4095);
    }

    private Motion? WiiMotion(bool sideways)
    {
        if (Part(EvdevRole.WiiAccelerometer) is not { } accel)
            return null;
        // 10 Bit um null, 1 g ≈ 104 Schritte. X und Y zeigen entgegengesetzt zu den Switch-2-Achsen.
        static short A(int v) => Clamp(v * 4096f / 104f);
        short ax = A(-accel.Abs(EvdevCode.RX)), ay = A(-accel.Abs(EvdevCode.RY)), az = A(accel.Abs(EvdevCode.RZ));
        short gx = 0, gy = 0, gz = 0;
        if (Part(EvdevRole.WiiMotionPlus) is not null)
        {
            var (yaw, roll, pitch) = _wiiGyro;
            static short R(float dps) => Clamp(dps * 32767f / 2000f);
            (gx, gy, gz) = (R(-pitch), R(-roll), R(yaw));
        }
        return sideways
            ? new Motion(Neg(ay), ax, az, Neg(gy), gx, gz)
            : new Motion(ax, ay, az, gx, gy, gz);

        static short Neg(short v) => v == short.MinValue ? short.MaxValue : (short)-v;
    }

    private ControllerState BuildWiiUPro()
    {
        var b = ProButtons.None;
        var n = _nodes[0];
        foreach (var (code, button) in WiiUProButtons)
            if (n.Key(code))
                b |= button;
        return new ControllerState
        {
            Kind = Kind,
            Buttons = b,
            // Der Treiber dreht Y bereits um (unten positiv).
            LeftX = 2048 + n.Abs(EvdevCode.X), LeftY = 2048 - n.Abs(EvdevCode.Y),
            RightX = 2048 + n.Abs(EvdevCode.RX), RightY = 2048 - n.Abs(EvdevCode.RY),
        };
    }

    private static readonly (int Code, ProButtons Button)[] WiiUProButtons =
    [
        (EvdevCode.East, ProButtons.A), (EvdevCode.South, ProButtons.B), (EvdevCode.North, ProButtons.X), (EvdevCode.West, ProButtons.Y),
        (EvdevCode.Start, ProButtons.Plus), (EvdevCode.Select, ProButtons.Minus), (EvdevCode.Mode, ProButtons.Home),
        (EvdevCode.DpadLeft, ProButtons.Left), (EvdevCode.DpadRight, ProButtons.Right), (EvdevCode.DpadUp, ProButtons.Up), (EvdevCode.DpadDown, ProButtons.Down),
        (EvdevCode.TL, ProButtons.L), (EvdevCode.TR, ProButtons.R), (EvdevCode.TL2, ProButtons.ZL), (EvdevCode.TR2, ProButtons.ZR),
        (EvdevCode.ThumbL, ProButtons.LeftStick), (EvdevCode.ThumbR, ProButtons.RightStick),
    ];
}
