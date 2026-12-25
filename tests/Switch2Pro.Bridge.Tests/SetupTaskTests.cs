using System.Text.RegularExpressions;

namespace Switch2Pro.Bridge.Tests;

/// <summary>
/// Geplante Aufgabe „SKZ Connect HidHide“ im Setup: läuft als SYSTEM und darf von jedem angemeldeten Benutzer gestartet
/// werden – deshalb nur für eine EXE, die Benutzer ohne Adminrechte nicht austauschen können.
/// </summary>
public sealed class SetupTaskTests
{
    [Fact]
    public void Aufgabenname_WieImSetup()
    {
        string iss = Iss();
        Assert.Contains($"#define HidHideTask \"{HidHide.TaskName}\"", iss);
        Assert.Contains("<Arguments>--hidhide-helper \"$(Arg0)\"</Arguments>", iss);
    }

    /// <summary>
    /// Die SYSTEM-Aufgabe startet {app}\SKZ-Connect.exe, und jeder Benutzer darf sie starten. In einem frei gewählten Ordner
    /// (z. B. C:\SKZ Connect erbt „Ändern“ für alle) könnte jeder die EXE tauschen – deshalb nur unter „Programme“, und eine
    /// Aufgabe einer früheren Installation an anderem Ort wird entfernt.
    /// </summary>
    [Fact]
    public void Setup_LegtDieSystemAufgabeNurUnterProgrammeAn()
    {
        string iss = Iss();
        string check = Function(iss, "function AppDirIsProtected: Boolean;");
        Assert.Contains("ExpandFileName(ExpandConstant('{app}'))", check);
        Assert.Contains("AddBackslash(ExpandConstant('{commonpf64}'))", check);
        Assert.Contains("AddBackslash(ExpandConstant('{commonpf32}'))", check);

        Assert.Single(Regex.Matches(iss, @"\.RegisterTask\("));
        string register = Function(iss, "procedure RegisterHidHideTask;");
        var guarded = Regex.Match(register,
            @"if AppDirIsProtected then\s*\n(\s*//[^\n]*\n)*\s*Folder\.RegisterTask\('\{#HidHideTask\}'[^\n]*\)\s*\n\s*else\s*\n\s*begin(?<else>.*?)\n    end;",
            RegexOptions.Singleline);
        Assert.True(guarded.Success, "RegisterTask muss allein im then-Zweig von AppDirIsProtected stehen");
        Assert.Contains("Folder.DeleteTask('{#HidHideTask}', 0);", guarded.Groups["else"].Value);
    }

    /// <summary>HidHide bleibt nach dem Deinstallieren aktiv – versteckte Controller und abgeschaltete Windows-Meldungen
    /// muss die Deinstallation deshalb selbst zurücknehmen, solange die EXE noch da ist.</summary>
    [Fact]
    public void Deinstallation_GibtControllerUndWindowsMeldungenWiederFrei()
    {
        string iss = Iss();
        string step = Function(iss, "procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);");
        Assert.Contains("usUninstall", step);
        Assert.Contains("ReleaseHiddenControllers;", step);
        Assert.Contains("RestoreToastSenders;", step);
        Assert.Contains("'--hidhide-release'", Function(iss, "procedure ReleaseHiddenControllers;"));
        Assert.Contains("\"--hidhide-release\"", File.ReadAllText(Path.Combine(Repo.Root(), "src", "Switch2Pro.Bridge", "Program.cs")));

        // Dieselben Absender und derselbe Markierwert wie in ToastSenders.cs.
        string toasts = Function(iss, "procedure RestoreToastSenders;");
        string source = File.ReadAllText(Path.Combine(Repo.Root(), "src", "Switch2Pro.Bridge", "ToastSenders.cs"));
        var senders = Regex.Matches(source, "\"(Windows\\.SystemToast\\.[^\"]+)\"");
        Assert.Equal(3, senders.Count);
        Assert.All(senders, s => Assert.Contains($"'{s.Groups[1].Value}'", toasts));
        Assert.Contains("RegValueExists(HKU, Key, 'SkzConnect')", toasts);
        Assert.DoesNotContain("--cloak-off", iss);
    }

    private static string Iss() =>
        File.ReadAllText(Path.Combine(Repo.Root(), "installer", "SKZ-Connect.iss")).Replace("\r\n", "\n");

    private static string Function(string iss, string header)
    {
        var m = Regex.Match(iss, Regex.Escape(header) + @".*?\nend;", RegexOptions.Singleline);
        Assert.True(m.Success, $"{header} fehlt im Setup-Skript");
        return m.Value;
    }
}
