namespace SkzConnect.Linux.Tests;

/// <summary>Diagnose: Welcher ausgeschaltete Adapter ist ein Fehler?</summary>
public class SelfTestTests
{
    [Theory]
    [InlineData("hci0", true, null, false)] // ein anderer ist an – genügt
    [InlineData("hci0", false, null, true)] // keiner ist an
    [InlineData("hci1", true, "HCI1", true)] // der gewählte muss an sein
    [InlineData("hci0", false, "hci1", false)] // nicht gewählt – egal
    public void AdapterRequired(string id, bool anyPowered, string? chosen, bool required) =>
        Assert.Equal(required, SelfTest.AdapterRequired(id, anyPowered, chosen));
}
