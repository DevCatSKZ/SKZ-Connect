using System.Diagnostics;

namespace Switch2Pro.Bridge;

/// <summary>
/// Programme, die wie SKZ Connect aus einem Controller einen virtuellen machen. Laufen zwei davon, erscheint derselbe
/// Controller doppelt oder jede Eingabe kommt zweimal an.
/// </summary>
internal static class SimilarPrograms
{
    /// <summary>Prozessname (ohne .exe) → Name. Dauerhaft laufende Windows-Dienste stehen bewusst nicht hier.</summary>
    private static readonly Dictionary<string, string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DS4Windows"] = "DS4Windows",
        ["BetterJoy"] = "BetterJoy",
        ["BetterJoyForCemu"] = "BetterJoy",
        ["reWASD"] = "reWASD",
        ["reWASDEngine"] = "reWASD",
        ["InputMapper"] = "InputMapper",
        ["x360ce"] = "x360ce",
        ["WiinUPro"] = "WiinUPro",
        ["WiinUSoft"] = "WiinUSoft",
        ["DSX"] = "DSX",
        ["XOutput"] = "XOutput",
        ["JoyShockMapper"] = "JoyShockMapper",
        ["HandheldCompanion"] = "Handheld Companion",
        ["GlosSITarget"] = "GlosSI",
    };

    /// <summary>Bekannte Programme unter diesen Prozessnamen, jedes einmal und alphabetisch.</summary>
    internal static List<string> Find(IEnumerable<string> processNames) =>
        [.. processNames.Select(Names.GetValueOrDefault).OfType<string>().Distinct().Order(StringComparer.OrdinalIgnoreCase)];

    /// <summary>Gerade laufende Programme (dauert einige Millisekunden – nicht auf dem Oberflächen-Thread).</summary>
    public static List<string> Running()
    {
        var names = new List<string>();
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                try { names.Add(process.ProcessName); }
                catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { /* schon beendet */ }
            }
        }
        return Find(names);
    }
}
