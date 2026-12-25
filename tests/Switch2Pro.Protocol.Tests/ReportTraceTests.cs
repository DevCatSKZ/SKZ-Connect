using Switch2Pro.Protocol;

namespace Switch2Pro.Protocol.Tests;

public sealed class ReportTraceTests
{
    private static string Folder()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "Switch2Pro.sln")))
                return Path.Combine(dir.FullName, "tests", "Switch2Pro.Protocol.Tests", "Fixtures", "Mitschnitte");
        throw new DirectoryNotFoundException("Switch2Pro.sln nicht gefunden");
    }

    /// <summary>Echte Mitschnitte (siehe README.md im Ordner); ohne Dateien gibt es nichts zu vergleichen.</summary>
    [Fact]
    public void RealRecordingsGiveTheSameButtons()
    {
        foreach (string file in Directory.GetFiles(Folder(), "*.txt"))
        {
            var (compared, differences) = ReportTrace.Replay(File.ReadAllText(file));
            Assert.True(compared > 0, $"{Path.GetFileName(file)}: leer");
            Assert.True(differences.Count == 0, $"{Path.GetFileName(file)}: {string.Join("; ", differences)}");
        }
    }

    private static byte[] Switch1Report(byte right)
    {
        var r = new byte[49];
        r[0] = Switch1.InputFull;
        r[3] = right;
        return r;
    }

    [Fact]
    public void KeepsOnlyButtonChangesAndReplaysThem()
    {
        var trace = new ReportTrace();
        foreach (byte right in (byte[])[0, 0, 0x08, 0x08, 0x08, 0x0C, 0])
        {
            var r = Switch1Report(right);
            Assert.True(Switch1.TryParseFull(r, ControllerKind.Pro1, new ImuCalibration(), out var state));
            trace.Add(ControllerKind.Pro1, ReportTrace.Switch1Full, r, state.Buttons);
        }
        string text = trace.Export();
        Assert.Contains("Pro1 Switch1 B+A ", text);
        var (compared, differences) = ReportTrace.Replay(text);
        Assert.Equal(4, compared); // nichts, A, A+B, nichts
        Assert.Empty(differences);
        // Eine falsch erkannte Taste fällt auf
        Assert.Single(ReportTrace.Replay(text.Replace("Switch1 B+A ", "Switch1 X ")).Differences);
    }

    /// <summary>MotionPlus mit Nunchuk: Tasten der Erweiterung stehen nur in jedem zweiten Bericht.</summary>
    [Fact]
    public void WiiKeepsAlternatingReports()
    {
        var trace = new ReportTrace();
        var parser = new WiiParser();
        const WiiExtension ext = WiiExtension.MotionPlusNunchuk;
        byte[] gyro = [0x35, 0, 0, 0x80, 0x80, 0x9A, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
        foreach (byte buttons in (byte[])[0x0C, 0x00, 0x00, 0x0C])
        {
            byte[] nunchuk = [0x35, 0, 0, 0x80, 0x80, 0x9A, 0x80, 0x80, 0x80, 0x80, 1, buttons, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0];
            foreach (var r in (byte[][])[gyro, nunchuk])
            {
                Assert.True(parser.TryParse(r, ext, 50, out var state));
                trace.Add(ControllerKind.WiiRemote, ReportTrace.Wii, r, state.Buttons, ext);
            }
        }
        var (compared, differences) = ReportTrace.Replay(trace.Export());
        Assert.True(compared >= 3);
        Assert.Empty(differences);
    }

    [Fact]
    public void KeepsTheLatestChanges()
    {
        var trace = new ReportTrace();
        for (int i = 0; i < ReportTrace.MaxChanges * 2; i++)
            trace.Add(ControllerKind.Pro1, ReportTrace.Switch1Full, Switch1Report((byte)(i % 2 * 8)), i % 2 == 0 ? ProButtons.None : ProButtons.A);
        Assert.Equal(ReportTrace.MaxChanges, ReportTrace.Replay(trace.Export()).Compared);
    }
}
