using SkzConnect.Linux.Ble;

namespace SkzConnect.Linux.Tests;

/// <summary>
/// Während eines Verbindungsaufbaus darf niemand die Suche starten – auf Chips mit geteilter WLAN/BT-Antenne stirbt der
/// frische Link sonst sofort (errno 38).
/// </summary>
public class ScanPauseTests
{
    private readonly List<string> _calls = [];
    private bool _paused;

    private Task Stop()
    {
        _calls.Add("stop");
        return Task.CompletedTask;
    }

    private Task<bool> StartAsync(bool connectingMeanwhile = false) => Switch2Scanner.StartUnlessPausedAsync(() => _paused, () =>
    {
        _calls.Add("start");
        _paused |= connectingMeanwhile;
        return Task.CompletedTask;
    }, Stop);

    [Fact]
    public async Task VerbindungsaufbauLaeuft_SucheStartetNicht()
    {
        _paused = true;
        Assert.False(await StartAsync());
        Assert.Empty(_calls);
    }

    [Fact]
    public async Task VerbindungsaufbauBeginntBeimStarten_SucheGleichWiederAus()
    {
        Assert.False(await StartAsync(connectingMeanwhile: true));
        Assert.Equal(new[] { "start", "stop" }, _calls);
    }

    [Fact]
    public async Task KeinVerbindungsaufbau_SucheLaeuft()
    {
        Assert.True(await StartAsync());
        Assert.Equal(new[] { "start" }, _calls);
    }
}
