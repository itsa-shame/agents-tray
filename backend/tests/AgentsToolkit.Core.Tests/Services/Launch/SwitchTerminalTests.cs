using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class SwitchTerminalTests
{
    [Fact]
    public void Windows_opens_a_new_window_running_the_cli_switch()
    {
        var request = new SwitchRequest(AgentKind.Claude, @"C:\Users\user\.local\bin\claude.exe", "2.1.330",
            @"C:\Users\user");

        var spec = new WindowsTerminalCommands().ForSwitch(request, @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe");

        Assert.Equal("wt.exe", spec.FileName);
        Assert.Equal(
            [
                "-w", "new", "new-tab", "-d", @"C:\Users\user", @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe",
                "switch", "--agent", "claude", "--install", @"C:\Users\user\.local\bin\claude.exe", "--to", "2.1.330"
            ],
            spec.Arguments);
    }

    [Fact]
    public void Macos_and_linux_pass_the_same_arguments_their_own_way()
    {
        var request = new SwitchRequest(AgentKind.Antigravity, "/Users/user/.local/bin/agy", "1.5.18", "/Users/user");

        var mac = new MacTerminalCommands().ForSwitch(request,
            "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli");
        var linux = new LinuxTerminalCommands("foot").ForSwitch(
            request with { Install = "/home/user/.local/bin/agy", Folder = "/home/user" },
            "/home/user/.local/lib/agents-toolkit/agents-toolkit-cli");

        Assert.Equal(
            MacTerminalCommands.ClearScreen + " && cd '/Users/user' && exec '/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli' 'switch' '--agent' 'antigravity' "
            + "'--install' '/Users/user/.local/bin/agy' '--to' '1.5.18'",
            mac.Arguments[^1]);
        Assert.Equal(
            [
                "/home/user/.local/lib/agents-toolkit/agents-toolkit-cli", "switch", "--agent", "antigravity", "--install",
                "/home/user/.local/bin/agy", "--to", "1.5.18"
            ],
            linux.Arguments);
    }

    [Theory]
    [InlineData(@"C:\Users\user\claude.exe", "2.1.330; calc")]
    [InlineData(@"relative\claude.exe", "2.1.330")]
    [InlineData(@"C:\odd;dir\claude.exe", "2.1.330")]
    public void Refuses_a_bad_version_or_path(string install, string version)
    {
        var request = new SwitchRequest(AgentKind.Claude, install, version, @"C:\Users\user");

        Assert.Throws<ArgumentException>(() => new WindowsTerminalCommands().ForSwitch(request, @"C:\cli.exe"));
    }
}