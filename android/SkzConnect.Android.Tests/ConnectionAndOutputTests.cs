using System.Xml.Linq;
using SkzConnect.Android.Ble;
using SkzConnect.Android.Core;
using SkzConnect.Android.Kodi;
using SkzConnect.Android.Output;
using Switch2Pro.Protocol;

namespace SkzConnect.Android.Tests;

/// <summary>Verbindungsverlust, Ausgabe je Spieler, Root-Freigabe, Shell-Befehle und Backup-Regeln (ohne Gerät).</summary>
public class ConnectionAndOutputTests
{
    [Fact]
    public void GescheiterterAnlauf_GiltNichtAlsVerlust()
    {
        var loss = new LossLatch();
        loss.BeginAttempt();
        Assert.False(loss.TrySetLost()); // Status 133 beim ersten Anlauf
        loss.BeginAttempt();
        loss.SetConnected();
        Assert.False(loss.IsLost); // sonst würde der eingerichtete Controller verworfen
        Assert.True(loss.TrySetLost());
        Assert.False(loss.TrySetLost()); // nur einmal melden
        Assert.True(loss.IsLost);
    }

    [Fact]
    public void ZuSpaetVerbunden_NaechsterAnlaufBeginntSauber()
    {
        var loss = new LossLatch();
        loss.BeginAttempt();
        loss.SetConnected(); // kam erst nach der Zeitüberschreitung an
        loss.BeginAttempt();
        Assert.False(loss.TrySetLost());
        Assert.False(loss.IsLost);
    }

    private sealed class FakePad : IVirtualPad
    {
        public event Action<byte, byte>? Rumble;
        public bool Broken { get; set; }
        public int Disposed;
        public void Update(GamepadState state) { }
        public void Vibrate(byte large, byte small) => Rumble?.Invoke(large, small);
        public Action<byte, byte>? Handlers => Rumble;
        public void Dispose() => Disposed++;
    }

    [Fact]
    public void PadNachDemTrennen_WirdSofortEntsorgt()
    {
        var slot = new OutputSlot((_, _) => { });
        slot.Close();
        var pad = new FakePad();
        slot.Attach(pad);
        Assert.Equal(1, pad.Disposed);
        Assert.False(slot.Active);
    }

    [Fact]
    public void PadWechsel_BeendetVibration_UndIgnoriertNachzuegler()
    {
        var rumble = new List<(byte, byte)>();
        var slot = new OutputSlot((l, s) => rumble.Add((l, s)));
        var first = new FakePad();
        slot.Attach(first);
        first.Vibrate(200, 100);
        var late = first.Handlers!; // Leser-Thread hat den Handler schon geholt
        slot.Attach(new FakePad());
        late(50, 50);
        Assert.Equal([(200, 100), (0, 0)], rumble);
        Assert.Equal(1, first.Disposed);
    }

    [Fact]
    public void AusgefallenesPad_WirdGemeldet()
    {
        var slot = new OutputSlot((_, _) => { });
        Assert.False(slot.Broken);
        var pad = new FakePad();
        slot.Attach(pad);
        Assert.True(slot.Active);
        pad.Broken = true;
        Assert.True(slot.Broken);
        Assert.False(slot.Active);
    }

    [Fact]
    public void Backoff_ErsterSofort_DannVerdoppelt_UndZurueckgesetzt()
    {
        var b = new Backoff(2_000, 5_000, 10_000);
        Assert.True(b.TryBegin(0));
        Assert.False(b.TryBegin(1_999));
        Assert.True(b.TryBegin(2_000));
        Assert.False(b.TryBegin(5_999));
        Assert.True(b.TryBegin(6_000));
        Assert.False(b.TryBegin(10_999)); // höchstens 5 s
        Assert.True(b.TryBegin(11_000));
        Assert.True(b.TryBegin(21_000)); // lange Ruhe: von vorn
        Assert.True(b.TryBegin(23_000));
    }

    [Fact]
    public void Root_GemerkteFreigabeGiltNachNeustart_AblehnungFragtNichtErneut()
    {
        bool saved = false;
        int calls = 0;
        string output = "uid=0(root)";
        RootGrant New() => new(() => saved, on => saved = on, () => { calls++; return output; });

        Assert.False(New().Restore()); // nie erteilt: kein su-Aufruf
        Assert.Equal(0, calls);
        Assert.True(New().Request());
        var restarted = New();
        Assert.True(restarted.Restore());
        Assert.True(restarted.Granted);
        output = "Permission denied";
        Assert.False(New().Restore());
        calls = 0;
        Assert.False(New().Restore());
        Assert.Equal(0, calls);
    }

    [Fact]
    public void Root_FehlerIstKeineAblehnung()
    {
        bool saved = true;
        var grant = new RootGrant(() => saved, on => saved = on, () => throw new IOException("su"));
        Assert.Throws<IOException>(() => grant.Restore());
        Assert.False(grant.Granted);
        Assert.True(saved);
    }

    [Fact]
    public void ShellBefehl_BehaeltArgumentgrenzen()
    {
        Assert.Equal("hid -", ShellCommand.Join("hid", "-"));
        Assert.Equal("settings get secure bluetooth_address", ShellCommand.Join("settings", "get", "secure", "bluetooth_address"));
        Assert.Equal(@"sh -c 'mkdir -p '\''/a b'\'' && echo OK'", ShellCommand.Join("sh", "-c", "mkdir -p '/a b' && echo OK"));
        Assert.Equal("x ''", ShellCommand.Join("x", ""));
    }

    [Fact]
    public void KodiHinweis_NenntDenTatsaechlichenOrdner()
    {
        string help = File.ReadAllText(Path.Combine(AppDir(), "UI", "HelpPage.cs"));
        Assert.Contains("Im Ordner " + KodiStatusWriter.DocumentsDir.TrimEnd('/'), help);
        Assert.DoesNotContain("Documents/SKZ Connect", File.ReadAllText(Path.Combine(AppDir(), "L.Texts.cs")));
    }

    [Fact]
    public void Sicherung_LaesstGeraetegebundeneDatenAus()
    {
        XNamespace a = "http://schemas.android.com/apk/res/android";
        var app = XDocument.Load(Path.Combine(AppDir(), "AndroidManifest.xml")).Root!.Element("application")!;
        Assert.Equal("@xml/backup_rules", app.Attribute(a + "fullBackupContent")?.Value);
        Assert.Equal("@xml/data_extraction_rules", app.Attribute(a + "dataExtractionRules")?.Value);
        var old = XDocument.Load(Path.Combine(AppDir(), "Resources", "xml", "backup_rules.xml")).Root!;
        var rules = XDocument.Load(Path.Combine(AppDir(), "Resources", "xml", "data_extraction_rules.xml")).Root!;
        foreach (var section in new[] { old, rules.Element("cloud-backup")!, rules.Element("device-transfer")! })
        {
            Assert.Equal(["file:known_controllers.json", "sharedpref:skzconnect_device.xml"],
                section.Elements("exclude").Select(e => $"{e.Attribute("domain")!.Value}:{e.Attribute("path")!.Value}").Order());
        }
    }

    /// <summary>Quellordner der App – vom Ausgabeordner der Tests aus aufwärts gesucht.</summary>
    private static string AppDir()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string app = Path.Combine(dir.FullName, "android", "SkzConnect.Android");
            if (File.Exists(Path.Combine(app, "AndroidManifest.xml")))
                return app;
        }
        throw new DirectoryNotFoundException("android/SkzConnect.Android nicht gefunden");
    }
}
