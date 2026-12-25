using Android.Content;
using Android.OS;
using Switch2Pro.Protocol;

namespace SkzConnect.Android;

/// <summary>Wie die Controller-Eingaben bei den Spielen ankommen.</summary>
public enum OutputPath
{
    /// <summary>Den besten verfügbaren Weg wählen: Root, dann Shizuku, dann Touch.</summary>
    Auto,
    /// <summary>Virtueller Xbox-Controller über Root (su).</summary>
    Root,
    /// <summary>Virtueller Xbox-Controller über Shizuku (Shell-Rechte ohne Root).</summary>
    Shizuku,
    /// <summary>Nur Bildschirmberührungen über die Bedienungshilfe.</summary>
    Touch,
}

/// <summary>
/// Einstellungen der Android-App (SharedPreferences). Belegung, Sticks, Gyro usw. stehen wie unter Windows in
/// <see cref="Settings"/> (JSON-Datei, gleiche Klasse wie in SKZ Connect für Windows).
/// </summary>
public static class AppPrefs
{
    private static ISharedPreferences? _prefs;
    private static ISharedPreferences P => _prefs ??= OpenPrefs();

    private static ISharedPreferences OpenPrefs() =>
        global::Android.App.Application.Context.GetSharedPreferences("skzconnect", FileCreationMode.Private)!;

    private static ISharedPreferences? _device;

    /// <summary>
    /// Werte, die nur für dieses Gerät gelten – eigene Datei, weil Android nur ganze Dateien von Sicherung und
    /// Gerätewechsel ausnehmen kann (Resources/xml/backup_rules.xml und data_extraction_rules.xml).
    /// </summary>
    private static ISharedPreferences Device => _device ??= OpenDevicePrefs();

    private static ISharedPreferences OpenDevicePrefs()
    {
        var context = global::Android.App.Application.Context;
        var device = context.GetSharedPreferences("skzconnect_device", FileCreationMode.Private)!;
        // Installationen bis 0.9.6 haben die Adresse in der gesicherten Datei. Bei einem Update übernehmen; auf einer frischen
        // Installation stammt sie aus der Sicherung eines anderen Geräts oder Stands – dann neu auslesen lassen.
        if (P.GetString("host_address", null) is { } old)
        {
            if (!device.Contains("host_address") && WasUpdated(context))
                device.Edit()!.PutString("host_address", old)!.Commit();
            P.Edit()!.Remove("host_address")!.Apply();
        }
        return device;
    }

    private static bool WasUpdated(Context context)
    {
        try
        {
            var info = context.PackageManager!.GetPackageInfo(context.PackageName!, (global::Android.Content.PM.PackageInfoFlags)0)!;
            return info.LastUpdateTime > info.FirstInstallTime;
        }
        catch (global::Android.Content.PM.PackageManager.NameNotFoundException)
        {
            return true; // im Zweifel nichts verlieren
        }
    }

    /// <summary>
    /// Root wurde zuletzt gewährt. Vorgabe für Installationen bis 0.9.6, die das noch nicht gespeichert haben: Wer den
    /// Root-Weg eingerichtet hat, hatte die Freigabe.
    /// </summary>
    public static bool RootGranted
    {
        get => Device.GetBoolean("root_granted", Mode == OutputPath.Root && SetupDone);
        set => Device.Edit()!.PutBoolean("root_granted", value)!.Apply();
    }

    /// <summary>Einrichtungs-Assistent abgeschlossen.</summary>
    public static bool SetupDone
    {
        get => P.GetBoolean("setup_done", false);
        set => P.Edit()!.PutBoolean("setup_done", value)!.Apply();
    }

    /// <summary>Zuletzt geöffneter Schritt des Assistenten (nach Neustart dort weitermachen statt von vorn).</summary>
    public static int WizardStep
    {
        get => P.GetInt("wizard_step", 0);
        set => P.Edit()!.PutInt("wizard_step", value)!.Apply();
    }

    public static OutputPath Mode
    {
        get => (OutputPath)P.GetInt("output_mode", (int)OutputPath.Auto);
        set => P.Edit()!.PutInt("output_mode", (int)value)!.Apply();
    }

    /// <summary>Touch-Steuerung zusätzlich zum virtuellen Controller (für Spiele ohne Controller-Unterstützung).</summary>
    public static bool TouchEnabled
    {
        get => P.GetBoolean("touch_enabled", false);
        set => P.Edit()!.PutBoolean("touch_enabled", value)!.Apply();
    }

    /// <summary>
    /// Bluetooth-Adresse dieses Geräts (z. B. „12:34:56:78:9A:BC“). Normale Apps dürfen sie nicht lesen; mit Root/Shizuku
    /// liest SKZ Connect sie einmal aus, oder der Nutzer trägt sie ein. Nötig, damit Controller sich ohne SYNC wiederverbinden.
    /// </summary>
    public static string? HostAddress
    {
        get => Device.GetString("host_address", null);
        set => Device.Edit()!.PutString("host_address", value)!.Apply();
    }

    /// <summary>Beim Öffnen der App automatisch nach Controllern suchen.</summary>
    public static bool AutoStart
    {
        get => P.GetBoolean("auto_start", true);
        set => P.Edit()!.PutBoolean("auto_start", value)!.Apply();
    }

    /// <summary>
    /// Controller übernehmen, die Android selbst anbindet (PlayStation, Xbox, Wii, 8BitDo …), damit Belegung und Profile auch
    /// für sie gelten. Wirkt nur mit Shizuku oder Root.
    /// </summary>
    public static bool TakeOverGamepads
    {
        get => P.GetBoolean("take_over_gamepads", true);
        set => P.Edit()!.PutBoolean("take_over_gamepads", value)!.Apply();
    }

    /// <summary>Controller-Dienst nach dem Einschalten des Geräts wieder starten (BootReceiver).</summary>
    public static bool StartOnBoot
    {
        get => P.GetBoolean("start_on_boot", false);
        set => P.Edit()!.PutBoolean("start_on_boot", value)!.Apply();
    }

    /// <summary>DSU-Server (Cemuhook, 127.0.0.1:26760): Gyro/Tasten an Emulatoren auf diesem Gerät liefern.</summary>
    public static bool DsuEnabled
    {
        get => P.GetBoolean("dsu_enabled", false);
        set => P.Edit()!.PutBoolean("dsu_enabled", value)!.Apply();
    }

    public static string SettingsPath =>
        Path.Combine(global::Android.App.Application.Context.FilesDir!.AbsolutePath, "settings.json");

    private static Settings? _settings;

    /// <summary>Belegung und Feineinstellungen (geteilte Klasse mit der Windows-Version).</summary>
    public static Settings Settings => _settings ??= LoadSettings();

    /// <summary>
    /// Laden. War settings.json unlesbar, merkt sich die App das für einen einmaligen Hinweis beim nächsten Öffnen
    /// (<see cref="TakeSettingsNotice"/>) – geladen wird womöglich schon beim Gerätestart im Dienst, ohne Fenster.
    /// </summary>
    private static Settings LoadSettings()
    {
        var settings = Settings.Load(SettingsPath);
        if (settings.LoadError is { } error)
        {
            Log.Warn($"settings.json nicht lesbar ({error}) – Standardwerte");
            P.Edit()!.PutString("settings_notice", NoticeUnreadable)!.Apply();
        }
        else if (settings.RestoredFromBackup)
        {
            Log.Warn("settings.json nicht lesbar – Sicherung geladen");
            P.Edit()!.PutString("settings_notice", NoticeRestored)!.Apply();
        }
        return settings;
    }

    public const string NoticeUnreadable = "unreadable", NoticeRestored = "restored";

    /// <summary>
    /// Offener Hinweis zu den Einstellungen (<see cref="NoticeUnreadable"/>: Standardwerte, <see cref="NoticeRestored"/>:
    /// aus der Sicherung) oder null – nach dem Abholen gelöscht, damit er nur einmal erscheint.
    /// </summary>
    public static string? TakeSettingsNotice()
    {
        _ = Settings; // spätestens jetzt laden – das merkt sich auch den Hinweis
        string? notice = P.GetString("settings_notice", null);
        if (notice is not null)
            P.Edit()!.Remove("settings_notice")!.Apply();
        return notice;
    }

    private const int SaveDelayMs = 400;
    private static Handler? _saveHandler;
    private static bool _savePending;

    /// <summary>
    /// Für Regler: erst speichern, wenn sich kurz nichts mehr ändert – jeder Schritt schriebe sonst bis auf den Speicher
    /// und die Oberfläche ruckelte. Die Werte gelten sofort. Nur aus dem Haupt-Thread; beim Verlassen der Oberfläche
    /// holt <see cref="FlushSettings"/> das Speichern nach.
    /// </summary>
    public static void SaveSettingsSoon()
    {
        _saveHandler ??= new Handler(Looper.MainLooper!);
        _saveHandler.RemoveCallbacksAndMessages(null);
        _savePending = true;
        _saveHandler.PostDelayed(FlushSettings, SaveDelayMs);
    }

    /// <summary>Aufgeschobenes Speichern jetzt erledigen.</summary>
    public static void FlushSettings()
    {
        if (_savePending)
            SaveSettings();
    }

    public static void SaveSettings()
    {
        _savePending = false; // ein noch geplanter Aufruf findet dann nichts mehr zu tun
        try
        {
            Settings.Save(SettingsPath);
        }
        catch (Exception e)
        {
            Log.Error("Einstellungen speichern", e);
        }
    }

    /// <summary>„12:34:56:78:9A:BC“ → 0x123456789ABC (0 bei ungültiger Eingabe).</summary>
    public static ulong ParseAddress(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;
        string hex = text.Replace(":", "").Replace("-", "").Trim();
        return hex.Length == 12 && ulong.TryParse(hex, System.Globalization.NumberStyles.HexNumber, null, out ulong v) ? v : 0;
    }
}
