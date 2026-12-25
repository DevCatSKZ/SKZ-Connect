using System.Text.RegularExpressions;

namespace Switch2Pro.Bridge.Tests;

/// <summary>GitHub-Workflows: fremde Actions auf einen Commit festgelegt, Schreibrechte nur im Release-Job.</summary>
public sealed class WorkflowTests
{
    private static IEnumerable<(string Name, string Text)> Workflows() =>
        Directory.GetFiles(Path.Combine(Repo.Root(), ".github", "workflows"), "*.yml").Select(f => (Path.GetFileName(f), File.ReadAllText(f)));

    [Fact]
    public void ActionsSindAufEinenCommitFestgelegt()
    {
        foreach (var (name, text) in Workflows())
            foreach (Match use in Regex.Matches(text, @"uses:\s*(?<action>\S+)(?<rest>[^\r\n]*)"))
                Assert.True(Regex.IsMatch(use.Groups["action"].Value, "@[0-9a-f]{40}$") && Regex.IsMatch(use.Groups["rest"].Value, @"# v\d"),
                    $"{name}: {use.Value.Trim()} – Commit statt Tag angeben, Version als Kommentar dahinter");
    }

    [Fact]
    public void SchreibrechteNurImReleaseJob()
    {
        foreach (var (name, text) in Workflows())
        {
            Assert.True(Regex.IsMatch(text, @"^permissions:\r?\n  contents: read\r?$", RegexOptions.Multiline), name);
            int release = text.IndexOf("\n  release:", StringComparison.Ordinal);
            var writes = Regex.Matches(text, "contents: write");
            Assert.True(writes.Count == 1 && release > 0 && writes[0].Index > release, name);
        }
    }
}
