using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Switch2Pro.Bridge;

/// <summary>
/// Optionale Anbindung an HidHide (Nefarius, frei): versteckt die HID-Schnittstelle eines per USB angeschlossenen
/// Controllers vor anderen Programmen, damit Spiele ihn nicht doppelt sehen (Original + virtueller Xbox-Controller).
/// Diese App wird dabei freigegeben und liest den Controller weiter. Das Einrichten braucht einmal Adminrechte
/// (Windows fragt nach) – nur auf Klick des Benutzers.
/// </summary>
internal static partial class HidHide
{
    public const string Download = "https://github.com/nefarius/HidHide/releases/latest";

    /// <summary>Pfad zu HidHideCLI.exe, falls HidHide installiert ist.</summary>
    public static string? CliPath
    {
        get
        {
            var candidates = new List<string>();
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Nefarius Software Solutions e.U.\HidHide");
                if (key?.GetValue("Path") is string dir)
                    candidates.Add(Path.Combine(dir, "x64", "HidHideCLI.exe"));
            }
            catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
            {
            }
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            candidates.Add(Path.Combine(programFiles, "Nefarius Software Solutions", "HidHide", "x64", "HidHideCLI.exe"));
            return candidates.FirstOrDefault(File.Exists);
        }
    }

    public static bool IsInstalled => CliPath is not null;

    /// <summary>Ist HidHide da? Sonst den Download anbieten; false = noch nicht installiert.</summary>
    public static bool OfferDownload(IWin32Window? owner)
    {
        if (IsInstalled)
            return true;
        if (Tr.Show(owner,
                "Dafür wird das kostenlose Programm HidHide gebraucht (von den Machern von ViGEmBus).\n\n" +
                "Jetzt die Download-Seite öffnen? Nach der Installation hier erneut klicken.",
                "Doppelte Controller verhindern", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
            Process.Start(new ProcessStartInfo(Download) { UseShellExecute = true });
        return false;
    }

    /// <summary>Geplante Aufgabe (vom Installer angelegt, läuft als SYSTEM), die ohne UAC-Abfrage versteckt bzw. freigibt.</summary>
    public const string TaskName = "SKZ Connect HidHide";

    /// <summary>Erstes Feld im Argument der Aufgabe, wenn freigegeben statt versteckt werden soll: „unhide|id1|id2“.</summary>
    internal const string UnhideVerb = "unhide";

    /// <summary>Höchstens so viele Geräte je Aufruf (der Helfer nimmt nicht mehr an).</summary>
    internal const int MaxIds = 16;

    private static readonly SemaphoreSlim Gate = new(1, 1);

    /// <summary>
    /// Ergebnis von <see cref="HideAsync"/> und <see cref="UnhideAsync"/>: erledigt (HidHideCLI ohne Fehler), UAC-Abfrage
    /// abgelehnt oder fehlgeschlagen (Grund im Protokoll).
    /// </summary>
    public enum Outcome
    {
        Done, Declined, Failed,
        /// <summary>Erledigt, aber das Gerät ließ sich nicht neu anmelden: Wer es schon offen hatte, sieht es weiter.</summary>
        NotRestarted,
    }

    /// <summary>
    /// Erstes Feld im Argument der Aufgabe, wenn die Geräte danach neu angemeldet werden sollen (siehe
    /// <see cref="Usb.DeviceRestart"/>): „restart|id1“ bzw. „restart|unhide|id1“.
    /// </summary>
    internal const string RestartVerb = "restart";

    /// <summary>Rückgabewert des Helfers für <see cref="Outcome.NotRestarted"/>.</summary>
    private const int NotRestartedCode = 10;

    /// <summary>Geht Verstecken und Neuanmelden ohne Rückfrage von Windows (Aufgabe des Installers eingerichtet)?</summary>
    public static bool IsSilent => IsInstalled && FindTask(log: false) is not null;

    /// <summary>
    /// Versteckt die Geräte (HID-Instanz-IDs) und gibt diese App frei. Ohne Rückfrage über die geplante Aufgabe des
    /// Installers, sonst per UAC-Abfrage. <see cref="Outcome.Done"/>, wenn HidHideCLI ohne Fehler durchlief;
    /// <see cref="Outcome.Declined"/> nur, wenn der Benutzer die UAC-Abfrage abgelehnt hat.
    /// </summary>
    /// <param name="restart">Danach neu anmelden (nur über die Aufgabe möglich).</param>
    public static async Task<Outcome> HideAsync(IEnumerable<string> instanceIds, bool restart = false)
    {
        // Virtuelle Geräte (eigene ViGEm-Pads) nie verstecken – Spiele sähen sonst die Ausgabe von SKZ Connect nicht.
        var ids = instanceIds.Where(id =>
        {
            if (Usb.DeviceTree.IsPhysicalInstance(id))
                return true;
            Log.Warn($"HidHide: {id} ist virtuell oder nicht angeschlossen – wird nicht versteckt");
            return false;
        }).ToList();
        if (ids.Count == 0 || Environment.ProcessPath is not { } self)
            return Outcome.Failed;
        return await RunAsync(string.Join('|', restart ? ids.Prepend(RestartVerb) : ids), HideArguments(self, ids));
    }

    /// <summary>
    /// Gibt eigene virtuelle Pads in HidHide wieder frei. Versionen bis 1.0.21 konnten das eigene
    /// ViGEm-DualShock-4 verstecken; der Eintrag bleibt in HidHide stehen, und ViGEm vergibt
    /// dieselbe Instanz-ID wieder – Steam und Spiele sähen die DS4-Ausgabe nie. Nur nachweislich virtuelle IDs
    /// (<see cref="IsVirtualPad"/>); Weg wie beim Verstecken (Aufgabe, sonst UAC).
    /// </summary>
    public static async Task<Outcome> UnhideAsync(IEnumerable<string> instanceIds)
    {
        var ids = instanceIds.Where(IsVirtualPad).Distinct(StringComparer.OrdinalIgnoreCase).Take(MaxIds).ToList();
        if (ids.Count == 0)
            return Outcome.Failed;
        return await RunAsync(string.Join('|', ids.Prepend(UnhideVerb)), UnhideArguments(ids));
    }

    /// <summary>
    /// Gibt Original-Controller wieder frei, die SKZ Connect selbst versteckt hat (Option ausgeschaltet). Welche das
    /// sind, weiß der Aufrufer (<see cref="Protocol.Settings.HiddenDevices"/>); hier zählt nur, dass jede ID wirklich ein
    /// Controller ist (<see cref="IsReleasable"/>). Über die Aufgabe in Gruppen zu <see cref="MaxIds"/>, sonst mit einer
    /// einzigen UAC-Abfrage.
    /// </summary>
    public static async Task<Outcome> ReleaseAsync(IEnumerable<string> instanceIds, bool restart = false)
    {
        var rest = instanceIds.Where(IsReleasable).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (rest.Count == 0)
            return Outcome.Failed;
        await Gate.WaitAsync();
        try
        {
            while (true)
            {
                var part = rest.Take(MaxIds).ToList();
                var verbs = part.Prepend(UnhideVerb);
                var result = await RunViaTaskAsync(string.Join('|', restart ? verbs.Prepend(RestartVerb) : verbs));
                if (result is null)
                    return await RunElevatedAsync(UnhideArguments(rest));
                rest.RemoveRange(0, part.Count);
                if (result is not (Outcome.Done or Outcome.NotRestarted) || rest.Count == 0)
                    return result.Value;
                await Task.Delay(1100); // „Zuletzt gestartet“ der Aufgabe zählt nur ganze Sekunden
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    // ---------- Stand von HidHide ----------

    /// <summary>Sperrliste von HidHide und ob das Verstecken eingeschaltet ist.</summary>
    internal sealed record State(HashSet<string> Devices, bool Cloaked);

    /// <summary>Stand von HidHide lesen (ohne Adminrechte, ändert nichts); null = nicht lesbar.</summary>
    public static async Task<State?> ReadStateAsync()
    {
        if (CliPath is not { } cli)
            return null;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(cli, "--cloak-state --dev-list")
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true,
            });
            if (process is null)
                return null;
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                string output = await process.StandardOutput.ReadToEndAsync(timeout.Token).ConfigureAwait(false);
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                return process.ExitCode == 0 ? ParseState(output) : null;
            }
            catch (OperationCanceledException)
            {
                process.Kill();
                return null;
            }
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or IOException)
        {
            Log.Warn($"HidHide: Sperrliste nicht lesbar ({Log.Reason(e)})");
            return null;
        }
    }

    /// <summary>Ausgabe von <c>--cloak-state --dev-list</c>; null, wenn der Zustand fehlt (dann ist die Liste nicht verlässlich).</summary>
    internal static State? ParseState(string output)
    {
        bool? cloaked = null;
        var devices = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (line is "--cloak-on" or "--cloak-off")
                cloaked = line == "--cloak-on";
            else if (line.StartsWith("--dev-hide \"", StringComparison.Ordinal) && line.EndsWith('"'))
                devices.Add(line["--dev-hide \"".Length..^1]);
        }
        return cloaked is { } c ? new State(devices, c) : null;
    }

    /// <summary>
    /// Welche Controller noch versteckt werden müssen. Maßgeblich ist HidHides eigene Liste: Nach einer Neuinstallation von
    /// HidHide oder einem dort entfernten Haken steht ein Gerät zwar noch in den Einstellungen, ist aber sichtbar. Ist das
    /// Verstecken in HidHide abgeschaltet, bleibt das für schon versteckte Geräte so. Ohne lesbare Liste gelten die Einstellungen.
    /// </summary>
    internal static List<string> NeedsHiding(IEnumerable<string> ids, IReadOnlyCollection<string> own, State? state) =>
        ids.Where(id => state is null
            ? !own.Contains(id, StringComparer.OrdinalIgnoreCase)
            : !state.Devices.Contains(id) || !state.Cloaked && !own.Contains(id, StringComparer.OrdinalIgnoreCase)).ToList();

    /// <summary>
    /// Selbst versteckte Geräte nach dem Verstecken von <paramref name="hidden"/>. Was vorher schon auf der Liste stand und
    /// nicht von SKZ Connect ist (<paramref name="before"/>), gehört einem anderen Programm und wird nie freigegeben.
    /// </summary>
    internal static List<string> OwnAfterHiding(IReadOnlyCollection<string> own, IEnumerable<string> hidden, State? before) =>
        [.. own, .. hidden.Where(id => !own.Contains(id, StringComparer.OrdinalIgnoreCase) && before?.Devices.Contains(id) != true)];

    /// <summary>Selbst versteckte Geräte, die noch auf HidHides Liste stehen (ohne lesbare Liste unverändert).</summary>
    internal static List<string> StillHidden(IReadOnlyCollection<string> own, State? state) =>
        own.Where(id => state is null || state.Devices.Contains(id)).ToList();

    /// <summary>Über die geplante Aufgabe (Argument für den Helfer), sonst per UAC direkt mit HidHideCLI.</summary>
    private static async Task<Outcome> RunAsync(string taskArgument, string cliArguments)
    {
        await Gate.WaitAsync();
        try
        {
            return await RunViaTaskAsync(taskArgument) ?? await RunElevatedAsync(cliArguments);
        }
        finally
        {
            Gate.Release();
        }
    }

    /// <summary>
    /// Startet die geplante Aufgabe mit dem Argument für den Helfer und wartet auf ihr Ergebnis. null, wenn die Aufgabe
    /// fehlt (portable Variante, Registrierung im Setup gescheitert, Installation außerhalb von „Programme“) oder für eine
    /// andere SKZ-Connect.exe eingerichtet ist (z. B. Entwicklerversion) – dann der UAC-Weg.
    /// </summary>
    private static async Task<Outcome?> RunViaTaskAsync(string argument)
    {
        dynamic task;
        DateTime before;
        try
        {
            if (FindTask(log: true) is not { } found)
                return null;
            task = found;
            before = task.LastRunTime;
            task.Run(argument);
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Fehlende Aufgabe meldet die Aufgabenplanung als FileNotFoundException (0x80070002), dazu
            // COMException, UnauthorizedAccessException, RuntimeBinderException … – in jedem Fall der UAC-Weg.
            Log.Info($"HidHide: Aufgabe nicht verfügbar ({Log.Reason(e)}) – frage per UAC");
            return null;
        }
        // Zustand: 2 = in Warteschlange, 4 = läuft; danach steht das Ergebnis (Rückgabewert des Helfers) bereit.
        try
        {
            bool started = false;
            for (var until = DateTime.UtcNow.AddSeconds(30); DateTime.UtcNow < until; )
            {
                await Task.Delay(250);
                int state = task.State;
                if (state is 2 or 4)
                    started = true;
                else if (started || (DateTime)task.LastRunTime > before)
                {
                    int result = task.LastTaskResult;
                    Log.Info($"HidHide (Aufgabe): {argument} → Ergebnis {result}");
                    return result switch { 0 => Outcome.Done, NotRestartedCode => Outcome.NotRestarted, _ => Outcome.Failed };
                }
            }
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Die Aufgabe ist schon gestartet – nicht zusätzlich per UAC fragen.
            Log.Warn($"HidHide (Aufgabe): Ergebnis nicht lesbar ({Log.Reason(e)})");
            return Outcome.Failed;
        }
        Log.Warn("HidHide (Aufgabe): keine Rückmeldung binnen 30 s");
        return Outcome.Failed;
    }

    /// <summary>Die geplante Aufgabe, wenn sie eingerichtet ist und zu dieser EXE gehört, sonst null.</summary>
    private static object? FindTask(bool log)
    {
        try
        {
            if (Type.GetTypeFromProgID("Schedule.Service") is not { } type || Environment.ProcessPath is not { } self)
                return null;
            dynamic service = Activator.CreateInstance(type)!;
            service.Connect();
            dynamic task = service.GetFolder(@"\").GetTask(TaskName);
            string target = task.Definition.Actions.Item(1).Path;
            if (string.Equals(Path.GetFullPath(target.Trim('"')), Path.GetFullPath(self), StringComparison.OrdinalIgnoreCase))
                return task;
            if (log)
                Log.Info($"HidHide: Aufgabe gehört zu {target} – frage per UAC");
            return null;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Fehlende Aufgabe: FileNotFoundException, dazu COMException, UnauthorizedAccessException, RuntimeBinderException …
            if (log)
                Log.Info($"HidHide: Aufgabe nicht verfügbar ({Log.Reason(e)}) – frage per UAC");
            return null;
        }
    }

    /// <summary>Windows-Fehlercode, wenn der Benutzer die UAC-Abfrage ablehnt (ERROR_CANCELLED).</summary>
    private const int UacDeclined = 1223;

    private static async Task<Outcome> RunElevatedAsync(string args)
    {
        if (CliPath is not { } cli)
            return Outcome.Failed;
        try
        {
            using var process = Process.Start(new ProcessStartInfo(cli, args)
            {
                UseShellExecute = true, Verb = "runas", WindowStyle = ProcessWindowStyle.Hidden,
            });
            if (process is null)
                return Outcome.Failed;
            await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(30));
            Log.Info($"HidHide: {args} → Ergebnis {process.ExitCode}");
            return process.ExitCode == 0 ? Outcome.Done : Outcome.Failed;
        }
        catch (System.ComponentModel.Win32Exception e) when (e.NativeErrorCode == UacDeclined)
        {
            Log.Info("HidHide: UAC-Abfrage abgelehnt – nicht eingerichtet");
            return Outcome.Declined;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or TimeoutException or InvalidOperationException)
        {
            Log.Warn($"HidHide: nicht eingerichtet ({Log.Reason(e)})");
            return Outcome.Failed;
        }
    }

    /// <summary>HidHideCLI-Argumente: diese EXE freigeben, die Geräte verstecken, Verstecken einschalten.</summary>
    internal static string HideArguments(string self, IEnumerable<string> instanceIds) =>
        string.Join(' ', new[] { "--app-reg", Quote(self) }
            .Concat(instanceIds.SelectMany(id => new[] { "--dev-hide", Quote(id) }))
            .Append("--cloak-on"));

    /// <summary>HidHideCLI-Argumente: nur die Geräte aus der Sperrliste nehmen (Freigaben und Verstecken bleiben).</summary>
    internal static string UnhideArguments(IEnumerable<string> instanceIds) =>
        string.Join(' ', instanceIds.SelectMany(id => new[] { "--dev-unhide", Quote(id) }));

    /// <summary>
    /// Nachweislich virtuelles Pad, das nie versteckt sein darf: das ViGEm-DualShock-4 an seiner Instanz-ID – auch wenn es
    /// gerade nicht angelegt ist, denn ViGEm vergibt bei jedem neuen Pad wieder dieselbe ID (<see cref="IsViGEmDs4Id"/>) –,
    /// sonst ein angeschlossenes Gerät am ViGEm-Bus (<see cref="Usb.DeviceTree.IsViGEmInstance"/>).
    /// </summary>
    public static bool IsVirtualPad(string instanceId) =>
        IsViGEmDs4Id(instanceId) || Usb.DeviceTree.IsViGEmInstance(instanceId);

    /// <summary>
    /// Instanz-ID eines ViGEm-DualShock-4 (HID\VID_054C&amp;PID_05C4&amp;REV_0100\2&amp;be03103&amp;0&amp;0000):
    /// „REV_0100“ ohne „MI_“ – echte DS4 sind per USB Verbundgeräte (…&amp;MI_03\…), per Bluetooth HID\{00001124-…} – und
    /// ein Elternpräfix der Ebene 2: Der USB-Knoten des Pads hängt direkt am Root-Knoten des ViGEm-Busses (ROOT\SYSTEM\…),
    /// echte USB-Geräte hängen viel tiefer (PCI → Root-Hub → …). Im Instanzteil nur Hex-Ziffern und „&amp;“: Der Helfer
    /// reicht eine solche ID vom Benutzer an HidHideCLI weiter – Leerzeichen, Anführungszeichen oder ein „\“ am Ende
    /// könnten dort weitere Argumente einschleusen.
    /// </summary>
    internal static bool IsViGEmDs4Id(string instanceId) => ViGEmDs4Id().IsMatch(instanceId);

    [GeneratedRegex(@"\AHID\\VID_054C&PID_05C4&REV_0100\\2&[0-9A-F]{1,8}&[0-9A-F]{1,4}&[0-9A-F]{1,4}\z",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ViGEmDs4Id();

    /// <summary>
    /// Darf SKZ Connect diese ID freigeben? Nur Nintendo-, Sony- und Xbox-Controller sowie bekannte Gamepads (auch gerade nicht
    /// angeschlossene) sowie eigene virtuelle Pads. Die ID muss vollständig dem Aufbau einer HID-Instanz-ID entsprechen –
    /// der Helfer reicht sie vom Benutzer mit Adminrechten an HidHideCLI weiter (siehe <see cref="IsViGEmDs4Id"/>).
    /// </summary>
    internal static bool IsReleasable(string instanceId) =>
        IsViGEmDs4Id(instanceId) || XboxDevice.IsXboxInstance(instanceId) || HidInstanceId().IsMatch(instanceId) && IsKnownController(instanceId);

    [GeneratedRegex(@"\AHID\\(VID_[0-9A-F]{4}&PID_[0-9A-F]{4}(&REV_[0-9A-F]{4})?(&MI_[0-9A-F]{2})?" +
                    @"|\{00001124-0000-1000-8000-00805F9B34FB\}_VID&[0-9A-F]{8}_PID&[0-9A-F]{4}" +
                    @"|\{00001812-0000-1000-8000-00805F9B34FB\}[&_]DEV_VID&[0-9A-F]{6}_PID&[0-9A-F]{4}_REV&[0-9A-F]{4}_[0-9A-F]{12})(&COL[0-9A-F]{2})?" +
                    @"\\[0-9A-F]{1,8}(&[0-9A-F]{1,8}){1,6}\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HidInstanceId();

    /// <summary>
    /// Argument der Aufgabe zerlegen: „id1|id2“ = verstecken, „unhide|id1|id2“ = freigeben; mit
    /// „restart|“ davor danach neu anmelden. Höchstens <see cref="MaxIds"/> Geräte, Groß-/Kleinschreibung egal.
    /// </summary>
    internal static (bool Restart, bool Unhide, HashSet<string> Ids) ParseHelperRequest(string argument)
    {
        var parts = argument.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        bool restart = parts.Length > 0 && string.Equals(parts[0], RestartVerb, StringComparison.OrdinalIgnoreCase);
        if (restart)
            parts = parts[1..];
        bool unhide = parts.Length > 0 && string.Equals(parts[0], UnhideVerb, StringComparison.OrdinalIgnoreCase);
        return (restart, unhide, parts.Skip(unhide ? 1 : 0).Take(MaxIds).ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Helfer der geplanten Aufgabe (läuft als SYSTEM, Aufruf <c>--hidhide-helper "id1|id2"</c> bzw.
    /// <c>--hidhide-helper "unhide|id1|id2"</c>). Die IDs kommen vom angemeldeten Benutzer und werden deshalb streng
    /// geprüft. Versteckt wird nur, was gerade als HID-Gerät angeschlossen, ein echtes Gerät (kein virtuelles Pad wie das
    /// eigene ViGEm-DualShock-4) und ein Nintendo-, Sony- oder Xbox-Controller bzw. bekanntes Gamepad ist; freigegeben wird dabei nur
    /// diese EXE selbst. Aus der Sperrliste genommen werden nur Controller (<see cref="IsReleasable"/>) – auch gerade nicht
    /// angeschlossene, denn Ausschalten der Option gibt alle selbst versteckten frei – und virtuelle Pads. An
    /// HidHideCLI gehen nur IDs aus der Geräteliste von Windows bzw. nach festem Muster. Schreibt keine Dateien.
    /// Mit „restart|“ meldet er die Geräte danach neu an (<see cref="Usb.DeviceRestart"/>).
    /// Rückgabe: 0 = erledigt, 2 = nichts Gültiges angefragt, 3 = HidHide fehlt, 10 = erledigt, aber nicht neu angemeldet,
    /// sonst Code von HidHideCLI.
    /// </summary>
    public static int RunHelper(string[] args)
    {
        int at = Array.IndexOf(args, "--hidhide-helper");
        if (at < 0 || at + 1 >= args.Length || CliPath is not { } cli || Environment.ProcessPath is not { } self)
            return CliPath is null ? 3 : 2;
        var (restart, unhide, requested) = ParseHelperRequest(args[at + 1]);
        var ids = unhide ? requested.Where(IsReleasable).ToList() : [];
        foreach (var path in Usb.UsbNative.GetInterfacePaths(Usb.UsbNative.HidInterface))
        {
            if (!IsKnownController(path) || Usb.UsbNative.GetInstanceId(path) is not { } id || !requested.Contains(id)
                || ids.Contains(id, StringComparer.OrdinalIgnoreCase))
                continue;
            if (unhide ? Usb.DeviceTree.IsViGEmInstance(id) : Usb.DeviceTree.IsPhysicalInstance(id))
                ids.Add(id);
        }
        if (!unhide)
            ids.AddRange(XboxDevice.Find().Where(d => d.Vendor != 0).SelectMany(d => d.HideIds)
                .Where(id => requested.Contains(id) && !ids.Contains(id, StringComparer.OrdinalIgnoreCase)));
        if (ids.Count == 0)
            return 2;
        using var process = Process.Start(new ProcessStartInfo(cli, unhide ? UnhideArguments(ids) : HideArguments(self, ids))
        {
            UseShellExecute = false, CreateNoWindow = true,
        });
        if (process is null || !process.WaitForExit(20_000))
            return 1;
        if (process.ExitCode != 0 || !restart)
            return process.ExitCode;
        // Neu angemeldet werden nur angeschlossene, echte Controller. Xbox-Controller nicht: Sie verlören ihren XInput-Platz.
        bool all = true;
        foreach (var id in ids.Where(id => !XboxDevice.IsXboxInstance(id) && IsReleasable(id) && Usb.DeviceTree.IsPhysicalInstance(id)))
            all &= Usb.DeviceRestart.Restart(id);
        return all ? 0 : NotRestartedCode;
    }

    // ---------- Deinstallieren ----------

    /// <summary>
    /// Aufruf der Deinstallation (<c>--hidhide-release</c>, mit Adminrechten): die von SKZ Connect versteckten Controller
    /// wieder freigeben – sonst blieben sie ohne SKZ Connect für alle Programme unsichtbar. Welche das sind, steht in den
    /// Einstellungen der Benutzer. Diese Dateien kann jeder Benutzer ändern; deshalb gilt nur, was ein Controller ist
    /// (<see cref="IsReleasable"/>) und wirklich auf HidHides Liste steht. Das Verstecken selbst bleibt an.
    /// Rückgabe: 0 = erledigt, 1 = HidHide antwortet nicht, 3 = HidHide fehlt, sonst Code von HidHideCLI.
    /// </summary>
    public static int RunRelease()
    {
        if (CliPath is not { } cli)
            return 3;
        if (ReadStateAsync().GetAwaiter().GetResult() is not { } state)
            return 1;
        var ids = SettingsFiles().SelectMany(OwnDevices).Where(id => IsReleasable(id) && state.Devices.Contains(id))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var part in ids.Chunk(100)) // Länge der Befehlszeile ist begrenzt
        {
            using var process = Process.Start(new ProcessStartInfo(cli, UnhideArguments(part)) { UseShellExecute = false, CreateNoWindow = true });
            if (process is null || !process.WaitForExit(20_000))
                return 1;
            if (process.ExitCode != 0)
                return process.ExitCode;
        }
        return 0;
    }

    /// <summary>settings.json aller Benutzerprofile dieses PCs.</summary>
    private static List<string> SettingsFiles()
    {
        var files = new List<string> { Paths.SettingsFile };
        try
        {
            using var profiles = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList");
            foreach (var sid in profiles?.GetSubKeyNames() ?? [])
            {
                using var profile = profiles!.OpenSubKey(sid);
                if (profile?.GetValue("ProfileImagePath") is string dir)
                    files.Add(Path.Combine(dir, "AppData", "Roaming", "SKZ-Connect", "settings.json"));
            }
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
        }
        return files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static List<string> OwnDevices(string settingsFile)
    {
        try
        {
            var info = new FileInfo(settingsFile);
            // Keine Verknüpfungen: Die Datei gehört dem Benutzer, gelesen wird mit Adminrechten.
            if (!info.Exists || info.Length > 4 * 1024 * 1024 || info.Attributes.HasFlag(FileAttributes.ReparsePoint))
                return [];
            return OwnDevicesIn(File.ReadAllText(settingsFile));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }

    /// <summary>„HiddenDevices“ aus einer settings.json; leer, wenn sie unlesbar ist.</summary>
    internal static List<string> OwnDevicesIn(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            if (doc.RootElement.ValueKind != JsonValueKind.Object
                || !doc.RootElement.TryGetProperty(nameof(Protocol.Settings.HiddenDevices), out var list) || list.ValueKind != JsonValueKind.Array)
                return [];
            return list.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String).Select(e => e.GetString()!).ToList();
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            return [];
        }
    }

    private static bool IsKnownController(string hidPath) =>
        hidPath.Contains("vid&0002057e_pid&", StringComparison.OrdinalIgnoreCase)
        || hidPath.Contains("vid_057e&pid_", StringComparison.OrdinalIgnoreCase)
        || Protocol.PlayStationPad.KindFromHidPath(hidPath) is not null
        || Protocol.WiredSwitchPad.NameFromHidPath(hidPath) is not null
        || Switch1Devices.WirelessPadName(hidPath) is not null
        || IsOtherGamepad(hidPath);

    /// <summary>Gamepad aus der Datenbank (8BitDo, Stadia, Logitech …), siehe <see cref="Links.GamepadHidLink"/>.</summary>
    internal static bool IsOtherGamepad(string hidPath) => Links.GamepadHidLink.IsCandidate(hidPath, out _);

    private static string Quote(string s) => $"\"{s.Replace("\"", "")}\"";
}
