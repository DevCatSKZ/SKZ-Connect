using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Text;
using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Evdev;

/// <summary>Zugriff auf ein Eingabegerät des Kernels (<c>/dev/input/eventN</c>, linux/input.h). Braucht root oder die Gruppe „input“.</summary>
internal sealed unsafe class EvdevFile : IDisposable
{
    private const int O_RDONLY = 0, O_RDWR = 2, O_NONBLOCK = 0x800, O_CLOEXEC = 0x80000;
    private const int EvKey = 1, EvAbs = 3, EvFf = 0x15, FfRumble = 0x50, KeyMax = 0x2FF, AbsMax = 0x3F, FfMax = 0x7F;
    private const int EAGAIN = 11, EINTR = 4;
    private static readonly bool Is64 = IntPtr.Size == 8;
    private static readonly int EventSize = Is64 ? 24 : 16;
    /// <summary>struct ff_effect enthält einen Zeiger (periodische Effekte) – daher 48 bzw. 44 Byte.</summary>
    private static readonly int EffectSize = Is64 ? 48 : 44;

    [DllImport("libc", SetLastError = true)] private static extern int open(string path, int flags);
    [DllImport("libc", SetLastError = true)] private static extern int close(int fd);
    [DllImport("libc", SetLastError = true)] private static extern int ioctl(int fd, nuint request, nint arg);
    [DllImport("libc", SetLastError = true)] private static extern nint read(int fd, byte* buf, nint count);
    [DllImport("libc", SetLastError = true)] private static extern nint write(int fd, byte* buf, nint count);
    [DllImport("libc", SetLastError = true)] private static extern int poll(PollFd* fds, nuint count, int timeout);

    [StructLayout(LayoutKind.Sequential)]
    private struct PollFd
    {
        public int Fd;
        public short Events, Revents;
    }

    // _IOR/_IOW('E', …) – auf x86 und ARM gleich aufgebaut.
    private static nuint Read(int nr, int size) => (nuint)(0x80004500u | (uint)size << 16 | (uint)nr);
    private static nuint Write(int nr, int size) => (nuint)(0x40004500u | (uint)size << 16 | (uint)nr);

    private readonly int _fd;
    private readonly object _gate = new();
    private bool _closed;
    private short _effect = -1;

    public string Path { get; }

    private EvdevFile(string path, int fd) => (Path, _fd) = (path, fd);

    /// <param name="write">Auch schreiben (Vibration); fehlt das Recht, wird nur zum Lesen geöffnet.</param>
    public static EvdevFile Open(string path, bool write = false)
    {
        int fd = write ? open(path, O_RDWR | O_NONBLOCK | O_CLOEXEC) : -1;
        if (fd < 0)
            fd = open(path, O_RDONLY | O_NONBLOCK | O_CLOEXEC);
        return fd >= 0 ? new EvdevFile(path, fd) : throw new IOException($"{path} nicht lesbar (errno {Marshal.GetLastPInvokeError()})");
    }

    private bool Get(int nr, Span<byte> buffer)
    {
        fixed (byte* p = buffer)
            return ioctl(_fd, Read(nr, buffer.Length), (nint)p) >= 0;
    }

    private string Text(int nr)
    {
        Span<byte> buffer = stackalloc byte[256];
        buffer.Clear();
        if (!Get(nr, buffer))
            return "";
        int end = buffer.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? buffer : buffer[..end]);
    }

    private HashSet<int> Bits(int nr, int max)
    {
        Span<byte> buffer = stackalloc byte[max / 8 + 1];
        buffer.Clear();
        var set = new HashSet<int>();
        if (Get(nr, buffer))
            for (int i = 0; i <= max; i++)
                if ((buffer[i >> 3] & 1 << (i & 7)) != 0)
                    set.Add(i);
        return set;
    }

    /// <summary>Alles, was der Kernel über das Gerät weiß.</summary>
    public EvdevInfo Describe(string parent, string? uniq)
    {
        Span<byte> id = stackalloc byte[8];
        id.Clear();
        Get(0x02, id); // EVIOCGID
        var axes = new Dictionary<int, EvdevAxis>();
        Span<byte> abs = stackalloc byte[24];
        foreach (int code in Bits(0x20 + EvAbs, AbsMax))
            if (Get(0x40 + code, abs)) // EVIOCGABS: value, min, max, fuzz, flat, resolution
                axes[code] = new EvdevAxis(BinaryPrimitives.ReadInt32LittleEndian(abs[4..]), BinaryPrimitives.ReadInt32LittleEndian(abs[8..]),
                    BinaryPrimitives.ReadInt32LittleEndian(abs), BinaryPrimitives.ReadInt32LittleEndian(abs[20..]));
        string own = Text(0x08);
        return new EvdevInfo
        {
            Path = Path,
            Bus = BinaryPrimitives.ReadUInt16LittleEndian(id),
            Vendor = BinaryPrimitives.ReadUInt16LittleEndian(id[2..]),
            Product = BinaryPrimitives.ReadUInt16LittleEndian(id[4..]),
            Version = BinaryPrimitives.ReadUInt16LittleEndian(id[6..]),
            Name = Text(0x06),
            Phys = Text(0x07),
            Uniq = own.Length > 0 ? own : uniq ?? "",
            Parent = parent,
            Keys = Bits(0x20 + EvKey, KeyMax),
            Axes = axes,
            Rumble = Bits(0x20 + EvFf, FfMax).Contains(FfRumble),
        };
    }

    /// <summary>Ist gerade eine Taste gedrückt (EVIOCGKEY)?</summary>
    public bool AnyKeyDown() => Bits(0x18, KeyMax).Count > 0;

    /// <summary>
    /// Eingaben nur noch an uns (EVIOCGRAB): Andere Programme sehen das Gerät weiter, aber es bewegt sich nichts – sonst käme
    /// jede Eingabe doppelt an. Endet von selbst, wenn die Datei geschlossen wird (auch bei einem Absturz).
    /// </summary>
    public void Grab()
    {
        if (ioctl(_fd, Write(0x90, 4), 1) < 0)
            throw new IOException($"{Path} ist von einem anderen Programm belegt (errno {Marshal.GetLastPInvokeError()})");
    }

    /// <summary>Auf Eingaben mehrerer Geräte warten.</summary>
    public static void Wait(IReadOnlyList<EvdevFile> files, int timeoutMs)
    {
        PollFd* fds = stackalloc PollFd[files.Count];
        for (int i = 0; i < files.Count; i++)
            fds[i] = new PollFd { Fd = files[i]._fd, Events = 1 };
        poll(fds, (nuint)files.Count, timeoutMs);
    }

    /// <summary>Alle wartenden Ereignisse lesen. false = Gerät ist weg.</summary>
    public bool ReadEvents(Action<int, int, int> handle)
    {
        const int max = 32;
        byte* buffer = stackalloc byte[24 * max];
        while (true)
        {
            nint n = read(_fd, buffer, EventSize * max);
            if (n <= 0)
                return n < 0 && Marshal.GetLastPInvokeError() is EAGAIN or EINTR;
            int o = Is64 ? 16 : 8;
            for (int at = 0; at + EventSize <= n; at += EventSize)
                handle(*(ushort*)(buffer + at + o), *(ushort*)(buffer + at + o + 2), *(int*)(buffer + at + o + 4));
            if (n < EventSize * max)
                return true;
        }
    }

    /// <summary>Vibration (FF_RUMBLE) mit 16-Bit-Stärken; 0/0 = aus. Läuft, bis eine andere Stärke kommt.</summary>
    public void Rumble(ushort strong, ushort weak)
    {
        lock (_gate)
        {
            if (_closed)
                return;
            if ((strong | weak) != 0)
            {
                byte* effect = stackalloc byte[48];
                new Span<byte>(effect, 48).Clear();
                *(ushort*)effect = FfRumble;
                *(short*)(effect + 2) = _effect; // −1 = neuer Effekt, sonst den vorhandenen ändern
                *(ushort*)(effect + 16) = strong;
                *(ushort*)(effect + 18) = weak;
                if (ioctl(_fd, Write(0x80, EffectSize), (nint)effect) < 0)
                    throw new IOException($"Vibration abgelehnt (errno {Marshal.GetLastPInvokeError()})");
                _effect = *(short*)(effect + 2);
            }
            if (_effect < 0)
                return;
            byte* ev = stackalloc byte[24];
            new Span<byte>(ev, 24).Clear();
            int o = Is64 ? 16 : 8;
            *(ushort*)(ev + o) = EvFf;
            *(ushort*)(ev + o + 2) = (ushort)_effect;
            *(int*)(ev + o + 4) = (strong | weak) != 0 ? 1 : 0;
            write(_fd, ev, EventSize);
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_closed)
                return;
            _closed = true;
            close(_fd);
        }
    }
}
