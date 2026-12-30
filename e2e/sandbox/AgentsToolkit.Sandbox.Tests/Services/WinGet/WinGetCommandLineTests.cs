using AgentsToolkit.Sandbox.Services.WinGet;
using AgentsToolkit.Sandbox.Services.WinGet.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.WinGet;

public class WinGetCommandLineTests
{
    [Fact]
    public void A_switch_gives_the_id_the_version_and_force()
    {
        var line = WinGetCommandLine.Parse(["install", "--id", "Anthropic.ClaudeCode", "--exact", "--version", "2.0.8",
            "--force"]);

        Assert.Equal(new WinGetCommandLine(WinGetCommandLine.Install, "Anthropic.ClaudeCode", "2.0.8", true), line);
    }

    [Fact]
    public void The_id_may_stand_alone_and_agreement_flags_are_ignored()
    {
        var line = WinGetCommandLine.Parse(["add", "OpenAI.Codex", "--accept-package-agreements",
            "--accept-source-agreements"]);

        Assert.Equal(new WinGetCommandLine(WinGetCommandLine.Install, "OpenAI.Codex", null, false), line);
    }

    [Theory]
    [InlineData("uninstall")]
    [InlineData("remove")]
    [InlineData("rm")]
    public void Every_name_of_uninstall_is_uninstall(string command)
    {
        Assert.Equal(WinGetCommandLine.Uninstall, WinGetCommandLine.Parse([command, "--id", "Google.AntigravityCLI"])?.Command);
    }

    [Fact]
    public void Version_alone_asks_for_winget_s_own_version_and_other_commands_are_not_played()
    {
        Assert.Equal(WinGetCommandLine.ShowVersion, WinGetCommandLine.Parse(["--version"])?.Command);
        Assert.Null(WinGetCommandLine.Parse(["upgrade", "--all"]));
        Assert.Null(WinGetCommandLine.Parse([]));
    }
}
