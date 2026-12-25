using Switch2Pro.Protocol;

namespace SkzConnect.Android.Output;

/// <summary>
/// Hält die Ausgabe eines Spielers – ohne Android-Abhängigkeiten (testbar in android/SkzConnect.Android.Tests).
/// Anlegen dauert (Prozessstart) und läuft neben dem Trennen: Kommt ein Pad erst nach <see cref="Close"/> an, wird es
/// sofort wieder entsorgt, sonst bliebe ein virtueller Controller ohne Spieler zurück.
/// </summary>
internal sealed class OutputSlot(Action<byte, byte> rumble)
{
    private readonly object _lock = new();
    private volatile IVirtualPad? _pad;
    private Action<byte, byte>? _handler;
    private bool _closed;

    public bool Active => _pad is { Broken: false };
    public bool Broken => _pad is { Broken: true };

    public void Attach(IVirtualPad? pad)
    {
        lock (_lock)
        {
            if (_closed)
            {
                pad?.Dispose();
                return;
            }
            bool replaced = Detach();
            if (replaced)
                rumble(0, 0); // das alte Pad kann seine Vibration nicht mehr beenden
            if (pad is null)
                return;
            _handler = (large, small) =>
            {
                lock (_lock)
                {
                    if (ReferenceEquals(_pad, pad)) // Nachzügler eines schon ersetzten Pads
                        rumble(large, small);
                }
            };
            _pad = pad;
            pad.Rumble += _handler;
        }
    }

    public void Update(GamepadState state) => _pad?.Update(state);

    /// <summary>Spieler ist weg: Ausgabe entfernen und keine neue mehr annehmen.</summary>
    public void Close()
    {
        lock (_lock)
        {
            _closed = true;
            Detach();
        }
    }

    private bool Detach()
    {
        if (_pad is not { } old)
            return false;
        _pad = null;
        old.Rumble -= _handler;
        _handler = null;
        old.Dispose();
        return true;
    }
}
