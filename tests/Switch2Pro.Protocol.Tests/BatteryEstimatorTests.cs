using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

/// <summary>Akkuschätzung aus der Spannung: Glättung, Laden (Ladespannung herausgerechnet, nur steigend), Entladen.</summary>
public class BatteryEstimatorTests
{
    private const ControllerKind Pro = ControllerKind.Pro2;

    [Fact]
    public void ErsterWert_WieKennlinie()
    {
        var e = new BatteryEstimator();
        Assert.Equal(InputReports.BatteryPercentFromMillivolts(3500, Pro), e.Update(3500, false, Pro, 1000));
    }

    [Fact]
    public void OhneSpannung_BleibtUnbekannt()
    {
        Assert.Equal(-1, new BatteryEstimator().Update(0, false, Pro, 1000));
    }

    [Fact]
    public void Anstecken_ZeigtNichtSofortVoll()
    {
        var e = new BatteryEstimator();
        int before = e.Update(3300, false, Pro, 1000);
        // Am Kabel springt die Spannung um die Ladespannung nach oben.
        int plugged = e.Update(3300 + BatteryEstimator.DefaultChargeOffsetMillivolts(Pro), true, Pro, 1100);
        Assert.Equal(before, plugged);
        Assert.True(plugged < 50);
    }

    [Fact]
    public void Laden_StandSteigtLaufendMit()
    {
        var e = new BatteryEstimator();
        e.Update(3300, false, Pro, 1000);
        int offset = BatteryEstimator.DefaultChargeOffsetMillivolts(Pro);
        long t = 2000;
        int last = e.Update(3300 + offset, true, Pro, t);
        int first = last;
        for (int mv = 3300; mv <= 3700; mv += 10)
        {
            t += 10_000;
            int now = e.Update(mv + offset, true, Pro, t);
            Assert.True(now >= last); // nie sinkend beim Laden
            last = now;
        }
        Assert.True(last > first + 20);
    }

    [Fact]
    public void Laden_KleinerSpannungsabfallLässtAnzeigeStehen()
    {
        var e = new BatteryEstimator();
        int offset = BatteryEstimator.DefaultChargeOffsetMillivolts(Pro);
        int a = e.Update(3500 + offset, true, Pro, 1000);
        int b = e.Update(3450 + offset, true, Pro, 30_000);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Entladen_Schwankungen_ZeigenKeinenAnstieg()
    {
        var e = new BatteryEstimator();
        int a = e.Update(3500, false, Pro, 1000);
        int b = e.Update(3515, false, Pro, 30_000); // Messrauschen nach oben
        Assert.Equal(a, b);
        int c = e.Update(3300, false, Pro, 120_000);
        Assert.True(c < a);
    }

    [Fact]
    public void Glättung_EinzelnerAusreißerSpringtNicht()
    {
        var e = new BatteryEstimator();
        int a = e.Update(3500, false, Pro, 1000);
        int b = e.Update(3200, false, Pro, 1016); // ein einzelner Bericht 16 ms später
        Assert.True(a - b <= 1);
    }

    [Fact]
    public void Anstecken_MisstSpannungssprung_GemessenAmProController()
    {
        // Der Sprung beim Anstecken beträgt am Pro Controller 2 etwa 20 mV.
        var e = new BatteryEstimator();
        int? measured = null;
        e.ChargeOffsetMeasured += o => measured = o;
        int before = e.Update(3304, false, Pro, 1000);
        e.Update(3324, true, Pro, 2000);
        int after = e.Update(3324, true, Pro, 13_000);
        Assert.Equal(20, measured);
        Assert.Equal(before, after);
    }

    [Fact]
    public void KleinererMesswert_SenktSprungNicht()
    {
        // Beim zweiten Anstecken nur 10 mV Sprung (die Ladespannung schwankt): die Anzeige darf nicht steigen.
        var e = new BatteryEstimator(chargeOffsetMillivolts: 10); // so bereits gespeichert
        int? measured = null;
        e.ChargeOffsetMeasured += o => measured = o;
        int before = e.Update(3304, false, Pro, 1000);
        e.Update(3314, true, Pro, 2000);
        int charging = e.Update(3324, true, Pro, 13_000);
        Assert.True(charging <= InputReports.BatteryPercentFromMillivolts(3305, Pro));
        Assert.True(measured is null or >= 20);
        Assert.True(charging >= before);
    }

    [Fact]
    public void GespeicherterSprung_StimmtAuchNachNeustartMitKabel()
    {
        var e = new BatteryEstimator(chargeOffsetMillivolts: 20);
        Assert.Equal(InputReports.BatteryPercentFromMillivolts(3304, Pro), e.Update(3324, true, Pro, 1000));
    }

    [Fact]
    public void LadenEnde_ÜbernimmtHöherenEchtenStand()
    {
        // Mit Kabel 3324 mV (Anzeige zu niedrig bei zu großem Abzug), danach ohne Laden 3305 mV.
        var e = new BatteryEstimator(chargeOffsetMillivolts: 30);
        int charging = e.Update(3324, true, Pro, 1000);
        e.Update(3305, false, Pro, 31_000);
        int after = e.Update(3305, false, Pro, 42_000); // nach dem Abklingen
        Assert.True(after > charging);
        Assert.Equal(InputReports.BatteryPercentFromMillivolts(3305, Pro), after);
    }

    [Fact]
    public void Prozentgrenze_KeinFlackern()
    {
        // Ladepausen mit 3305 mV und 3304 mV im Wechsel mit Laden bei 3324 mV.
        var e = new BatteryEstimator(chargeOffsetMillivolts: 20);
        long t = 1000;
        int first = e.Update(3305, false, Pro, t);
        foreach (var (mv, charging) in new[] { (3324, true), (3304, false), (3312, true), (3305, false), (3304, false), (3324, true) })
        {
            t += 30_000;
            Assert.Equal(first, e.Update(mv, charging, Pro, t));
        }
    }

    [Fact]
    public void LadenUndAbziehen_ZeigenDenselbenStand()
    {
        // Mit Kabel 3324 mV, Ruhespannung 3304–3307 mV, direkt nach dem Abziehen kurz höher.
        var e = new BatteryEstimator(chargeOffsetMillivolts: 20);
        int charging = e.Update(3324, true, Pro, 1000);
        int spike = e.Update(3316, false, Pro, 31_000);   // direkt nach dem Abziehen
        int settled = e.Update(3307, false, Pro, 61_000); // abgeklungen
        Assert.Equal(25, charging);
        Assert.Equal(25, spike);
        Assert.Equal(25, settled);
    }

    [Fact]
    public void Umrechnung_Rundet()
    {
        Assert.Equal(69, InputReports.BatteryPercentFromMillivolts(3500, Pro)); // 68,8 %
        Assert.Equal(25, InputReports.BatteryPercentFromMillivolts(3307, Pro)); // 25,47 %
    }

    [Theory]
    [InlineData(3704, 0x00)] // voll, ohne Kabel
    [InlineData(3704, 0x20)] // voll, am Kabel
    [InlineData(3724, 0x34)] // lädt noch, Ladespannung liegt 20 mV höher
    public void ProController2_VollGeladen_ZeigtHundertProzent(int millivolts, byte charge)
    {
        var r = new byte[63];
        r[0x1F] = (byte)millivolts;
        r[0x20] = (byte)(millivolts >> 8);
        r[0x21] = charge;
        Assert.True(InputReports.TryParseReport05(r, out var s));
        Assert.Equal(100, s.BatteryPercent);
        Assert.Equal(100, new BatteryEstimator().Update(s.BatteryMillivolts, s.Charging, s.Kind, 1000));
    }

    [Theory]
    [InlineData(ControllerKind.Pro2)]
    [InlineData(ControllerKind.GameCube2)]
    public void Kennlinie_SteigtVonLeerBisVoll(ControllerKind kind)
    {
        Assert.Equal(0, InputReports.BatteryPercentFromMillivolts(2950, kind));
        Assert.Equal(100, InputReports.BatteryPercentFromMillivolts(3700, kind));
        int last = 0;
        for (int mv = 2950; mv <= 3700; mv++)
        {
            int now = InputReports.BatteryPercentFromMillivolts(mv, kind);
            Assert.InRange(now, last, last + 1);
            last = now;
        }
    }

    [Fact]
    public void Abstecken_ZeigtEchtenStand()
    {
        var e = new BatteryEstimator();
        int offset = BatteryEstimator.DefaultChargeOffsetMillivolts(Pro);
        e.Update(3500 + offset, true, Pro, 1000);
        int unplugged = e.Update(3500, false, Pro, 2000);
        Assert.Equal(InputReports.BatteryPercentFromMillivolts(3500, Pro), unplugged);
    }
}
