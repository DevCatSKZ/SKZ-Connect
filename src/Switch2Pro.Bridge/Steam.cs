using Microsoft.Win32;

namespace Switch2Pro.Bridge;

/// <summary>
/// Ist Steam auf diesem PC eingerichtet? Bewusst nicht „läuft es gerade“: Sonst wechselten Controller zwischen Original
/// und virtuell, sobald Steam startet oder endet.
/// </summary>
internal static class Steam
{
    private const int CacheMs = 30_000;
    private static long _checkedAt = -CacheMs;
    private static bool _installed;

    public static bool IsInstalled
    {
        get
        {
            long now = Environment.TickCount64;
            if (now - Volatile.Read(ref _checkedAt) >= CacheMs)
            {
                Volatile.Write(ref _installed, Check());
                Volatile.Write(ref _checkedAt, now);
            }
            return Volatile.Read(ref _installed);
        }
    }

    private static bool Check()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            return key?.GetValue("SteamPath") is string { Length: > 0 } path && File.Exists(Path.Combine(path, "steam.exe"));
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or IOException or ArgumentException)
        {
            return false;
        }
    }
}
