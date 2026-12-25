namespace Switch2Pro.Bridge.Tests;

/// <summary>Gedrückte Tasten: ein von Windows nicht angenommenes Loslassen (UAC-Abfrage, Sperrbildschirm) geht nicht verloren.</summary>
public sealed class HeldInputsTests
{
    private static readonly HeldInput Ctrl = new(false, 0x11), S = new(false, 0x53), Left = new(true, 0);

    private readonly List<(HeldInput Input, bool Down)> _sent = [];
    private bool _blocked;
    private readonly HeldInputs _held;

    public HeldInputsTests() => _held = new HeldInputs(events =>
    {
        lock (_sent)
        {
            if (_blocked)
                return 0;
            _sent.AddRange(events);
            return events.Count;
        }
    });

    private List<(HeldInput Input, bool Down)> TakeSent()
    {
        lock (_sent)
        {
            var copy = _sent.ToList();
            _sent.Clear();
            return copy;
        }
    }

    private void Block(bool on)
    {
        lock (_sent)
            _blocked = on;
    }

    [Fact]
    public void NichtAngenommenesLoslassen_WirdWiederholt()
    {
        _held.Set([Ctrl, S], down: true);
        TakeSent();
        Block(true);
        _held.Set([S, Ctrl], down: false);
        Assert.False(_held.Retry());
        Block(false);
        Assert.True(_held.Retry());
        Assert.Equal([(S, false), (Ctrl, false)], TakeSent());
        Assert.True(_held.Retry());
        Assert.Empty(TakeSent()); // nur einmal
    }

    [Fact]
    public void ErneutGedrueckt_WirdNichtNachtraeglichGeloest()
    {
        _held.Set([Left], down: true);
        Block(true);
        _held.Set([Left], down: false);
        Block(false);
        _held.Set([Left], down: true);
        TakeSent();
        Assert.True(_held.Retry());
        Assert.Empty(TakeSent());
    }

    [Fact]
    public void Ende_LoestAllesGehaltene()
    {
        _held.Set([Ctrl], down: true);
        _held.Set([Left], down: true);
        _held.Set([S], down: true);
        _held.Set([S], down: false);
        TakeSent();
        _held.ReleaseAll();
        Assert.Equal([(Left, false), (Ctrl, false)], TakeSent());
        _held.ReleaseAll();
        Assert.Empty(TakeSent());
    }
}
