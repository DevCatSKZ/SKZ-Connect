using SkzConnect.Linux.Ble;
using SkzConnect.Linux.Core;
using Switch2Pro.Protocol;

namespace SkzConnect.Linux.Tests;

/// <summary>Spielerplätze: alle belegt, und späte Eingabeberichte beim Trennen.</summary>
public class PlayerSlotTests
{
    [Fact]
    public async Task AllePlaetzeBelegt_NeunterControllerWirdGetrennt()
    {
        using var data = new TempData();
        await using var daemon = data.NewDaemon();
        for (int i = 1; i <= 8; i++)
            await daemon.TakeOverAsync(new Switch2Device($"AA:BB:CC:DD:EE:0{i}", ControllerKind.Pro2));
        var ninth = new Switch2Device("AA:BB:CC:DD:EE:09", ControllerKind.Pro2);

        await Assert.ThrowsAsync<InvalidOperationException>(() => daemon.TakeOverAsync(ninth));

        Assert.True(ninth.IsClosed); // sonst bliebe er ohne Spieler verbunden
        Assert.Equal(8, (await data.PlayersAsync(daemon, expected: 8)).Count);
    }

    [Fact]
    public async Task SpaeterBerichtNachDemTrennen_WirdVerworfen()
    {
        var settings = new Settings();
        var device = new Switch2Device("AA:BB:CC:DD:EE:01", ControllerKind.Pro2);
        var player = new Player(0, () => settings);
        int pressed = 0;
        player.KodiButtonPressed += (_, _) => pressed++;
        player.Add(device);
        var capture = new ControllerState { Buttons = ProButtons.Capture };
        player.OnState(device, capture);
        player.OnState(device, new ControllerState());
        Assert.Equal(1, pressed);

        await player.DisposeAsync();
        player.OnState(device, capture); // der Lese-Thread war noch unterwegs

        Assert.Equal(1, pressed);
    }
}
