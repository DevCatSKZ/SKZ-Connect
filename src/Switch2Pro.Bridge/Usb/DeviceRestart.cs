using System.Runtime.InteropServices;

namespace Switch2Pro.Bridge.Usb;

/// <summary>
/// Meldet ein Gerät bei Windows ab und gleich wieder an (wie „Deaktivieren“ und „Aktivieren“ im Geräte-Manager). Programme,
/// die es schon geöffnet hatten (Steam), verlieren es dabei und öffnen es neu – erst dann greift HidHide, denn es prüft nur
/// beim Öffnen. Braucht Adminrechte.
/// </summary>
internal static class DeviceRestart
{
    private const int CR_SUCCESS = 0;
    /// <summary>Keine Rückfrage von Windows; ohne CM_DISABLE_PERSIST gilt das Abmelden höchstens bis zum Neustart.</summary>
    private const uint CM_DISABLE_UI_NOT_OK = 0x4;

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint devInst, string deviceId, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Disable_DevNode(uint devInst, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Enable_DevNode(uint devInst, uint flags);

    /// <summary>
    /// true, wenn das Gerät neu angemeldet wurde. Weigert sich ein Programm, es loszulassen, bleibt alles, wie es war (false).
    /// </summary>
    public static bool Restart(string instanceId)
    {
        if (CM_Locate_DevNodeW(out uint node, instanceId, 0) != CR_SUCCESS)
            return false;
        bool disabled = false;
        for (int attempt = 0; attempt < 3 && !disabled; attempt++)
        {
            if (attempt > 0)
                Thread.Sleep(200);
            disabled = CM_Disable_DevNode(node, CM_DISABLE_UI_NOT_OK) == CR_SUCCESS;
        }
        if (!disabled)
            return false;
        // Abgemeldet darf es auf keinen Fall bleiben – der Controller wäre sonst bis zum Abziehen tot.
        for (int attempt = 0; attempt < 10; attempt++)
        {
            Thread.Sleep(100);
            if (CM_Enable_DevNode(node, 0) == CR_SUCCESS)
                return true;
        }
        return false;
    }
}
