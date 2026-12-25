using Android.Content;
using Android.Hardware.Input;
using Android.OS;
using Android.Views;
using SkzConnect.Android.Output;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Evdev;

/// <summary>Was Android selbst über angeschlossene Controller weiß, und die Geräteliste mit den Rechten der Shell.</summary>
internal static class EvdevSystem
{
    private const int BusUsb = 0x03, BusBluetooth = 0x05, Nintendo = 0x057E;
    private const int ListTimeoutMs = 6000;

    private static InputManager Input =>
        (InputManager)global::Android.App.Application.Context.GetSystemService(Context.InputService)!;

    /// <summary>
    /// Ist etwas angeschlossen, das ein Controller sein könnte? Fragt nur Android und kostet nichts – erst dann lohnt die
    /// Geräteliste über Shizuku oder Root. (Eine Wii-Fernbedienung gilt Android nicht als Gamepad.)
    /// </summary>
    public static bool AnyController() => Devices().Any(d =>
        d.VendorId == Nintendo || d.Sources.HasFlag(InputSourceType.Gamepad) || d.Sources.HasFlag(InputSourceType.Joystick));

    private static IEnumerable<InputDevice> Devices()
    {
        foreach (int id in Input.GetInputDeviceIds() ?? [])
        {
            if (Input.GetInputDevice(id) is { IsVirtual: false } d
                && d.Name?.StartsWith(EvdevControllers.OwnName, StringComparison.Ordinal) != true)
                yield return d;
        }
    }

    /// <summary>
    /// Alle Controller an USB und Bluetooth (fest eingebaute Tasten von Spiele-Handhelds bleiben unberührt), dazu je
    /// Eingabegerät die gerade gedrückten Tasten.
    /// </summary>
    public static (List<EvdevController> Controllers, Dictionary<string, IReadOnlySet<int>> Pressed) Scan(IPrivilegedShell shell)
    {
        var process = shell.Start("getevent", "-i");
        try
        {
            var read = Task.Run(() => RootShell.ReadAll(process.InputStream!));
            if (!read.Wait(ListTimeoutMs))
                throw new TimeoutException($"getevent: keine Antwort ({shell.Name})");
            var devices = GeteventParser.Parse(read.Result);
            var controllers = EvdevControllers.Find(devices.Select(d => d.Info).Where(d => d.Bus is BusUsb or BusBluetooth));
            return (controllers, devices.DistinctBy(d => d.Info.Path).ToDictionary(d => d.Info.Path, d => d.Pressed));
        }
        finally
        {
            process.Destroy();
        }
    }

    /// <summary>
    /// Androids Sicht auf einen Controller (für Vibration, Akku und Spieler-LED); null, wenn er dort nicht auftaucht.
    /// <paramref name="twin"/>: der wievielte baugleiche – beide Listen folgen der Reihenfolge des Anmeldens.
    /// </summary>
    public static InputDevice? DeviceOf(EvdevInfo info, int twin)
    {
        var same = Devices().Where(d => d.VendorId == info.Vendor && d.ProductId == info.Product).OrderBy(d => d.Id).ToList();
        // Zu manchen Controllern legt der Kernel mehrere Geräte an; vibrieren kann nur das mit den Tasten.
        if (same.Where(HasVibrator).ToList() is { Count: > 0 } vibrating)
            same = vibrating;
        return twin < same.Count ? same[twin] : same.FirstOrDefault();
    }

    public static bool HasVibrator(InputDevice device) => OperatingSystem.IsAndroidVersionAtLeast(31)
        ? device.VibratorManager.GetVibratorIds() is { Length: > 0 }
        : device.Vibrator is { HasVibrator: true };

    /// <summary>Meldet neue, geänderte und entfernte Eingabegeräte, bis das Ergebnis entsorgt wird.</summary>
    public static IDisposable Watch(Action changed) => new Listener(changed);

    private sealed class Listener : Java.Lang.Object, InputManager.IInputDeviceListener
    {
        private readonly Action _changed;

        public Listener(Action changed)
        {
            _changed = changed;
            Input.RegisterInputDeviceListener(this, new Handler(Looper.MainLooper!));
        }

        public void OnInputDeviceAdded(int deviceId) => _changed();
        public void OnInputDeviceChanged(int deviceId) => _changed();
        public void OnInputDeviceRemoved(int deviceId) => _changed();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Input.UnregisterInputDeviceListener(this);
            base.Dispose(disposing);
        }
    }
}
