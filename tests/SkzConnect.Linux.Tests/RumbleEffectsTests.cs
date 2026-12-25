using SkzConnect.Linux.Output;

namespace SkzConnect.Linux.Tests;

/// <summary>Vibrationseffekte (FF_RUMBLE): Ein Effekt endet nach seiner Dauer, auch wenn das Programm kein Stopp schickt.</summary>
public class RumbleEffectsTests
{
    private static RumbleEffects WithEffect(ushort lengthMs)
    {
        var effects = new RumbleEffects();
        Assert.Null(effects.Upload(0, 0xC000, 0x4000, lengthMs, now: 1000)); // hochladen spielt noch nichts ab
        return effects;
    }

    [Theory]
    [InlineData(1, 1500)]
    [InlineData(3, 2500)] // drei Wiederholungen
    public void EffektEndetNachSeinerDauer(int count, long end)
    {
        var effects = WithEffect(500);

        Assert.Equal(((byte)0xC0, (byte)0x40), effects.Play(0, count, now: 1000));
        Assert.Equal(20, effects.WaitMs(end - 20, 250));
        Assert.Null(effects.Expire(end - 1));
        Assert.Equal(((byte)0, (byte)0), effects.Expire(end));
        Assert.Null(effects.Expire(end + 1)); // nur einmal melden
        Assert.Equal(250, effects.WaitMs(end + 1, 250));
    }

    [Fact]
    public void DauerNull_LaeuftBisZumAnhalten()
    {
        var effects = WithEffect(0);
        effects.Play(0, 1, now: 1000);

        Assert.Null(effects.Expire(long.MaxValue));
        Assert.Equal(((byte)0, (byte)0), effects.Play(0, 0, now: 2000));
    }

    [Fact]
    public void AenderungWaehrendDesAbspielens_GiltAbJetzt()
    {
        var effects = WithEffect(500);
        effects.Play(0, 1, now: 1000);

        Assert.Equal(((byte)0xFF, (byte)0), effects.Upload(0, 0xFFFF, 0, 500, now: 1400));

        Assert.Null(effects.Expire(1500));
        Assert.Equal(((byte)0, (byte)0), effects.Expire(1900));
    }

    [Fact]
    public void Loeschen_HaeltAn_UnbekannterEffektAendertNichts()
    {
        var effects = WithEffect(500);
        effects.Play(0, 1, now: 1000);

        Assert.Equal(((byte)0, (byte)0), effects.Erase(0));
        Assert.Null(effects.Expire(5000));
        Assert.Null(effects.Play(0, 1, now: 5000));
    }
}
