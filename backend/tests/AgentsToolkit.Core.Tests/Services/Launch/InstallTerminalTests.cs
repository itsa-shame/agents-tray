using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Terminals;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Core.Tests.Services.Launch;

public class InstallTerminalTests
{
    [Fact]
    public void Windows_opens_a_new_window_running_the_cli_install()
    {
        var request = new InstallRequest(AgentKind.Codex, InstallMethod.WinGet, @"C:\Users\user");

        var spec = new WindowsTerminalCommands().ForInstall(request, @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe");

        Assert.Equal("wt.exe", spec.FileName);
        Assert.Equal(
            [
                "-w", "new", "new-tab", "-d", @"C:\Users\user", @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe",
                "install", "--agent", "codex", "--method", "winget"
            ],
            spec.Arguments);
    }

    [Fact]
    public void Macos_and_linux_pass_the_same_arguments_their_own_way()
    {
        var mac = new MacTerminalCommands().ForInstall(
            new InstallRequest(AgentKind.Claude, InstallMethod.Native, "/Users/user"),
            "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli");
        var linux = new LinuxTerminalCommands("foot").ForInstall(
            new InstallRequest(AgentKind.Antigravity, InstallMethod.Script, "/home/user"),
            "/home/user/.local/lib/agents-toolkit/agents-toolkit-cli");

        Assert.Equal(
            MacTerminalCommands.ClearScreen + " && cd '/Users/user' && exec '/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli' 'install' '--agent' 'claude' '--method' 'native'",
            mac.Arguments[^1]);
        Assert.Equal(
        [
            "/home/user/.local/lib/agents-toolkit/agents-toolkit-cli", "install", "--agent", "antigravity", "--method",
            "script"
        ], linux.Arguments);
        Assert.Equal("/home/user", linux.WorkingDirectory);
    }

    [Fact]
    public void A_server_s_command_opens_in_each_os_s_terminal_with_ssh_and_its_words_as_they_are()
    {
        string[] ssh = ["-F", "/x/config", "-t", "agents-tray-build", "--", "exec '/home/agents-toolkit/.local/bin/codex' 'login'"];

        var windows = new WindowsTerminalCommands().ForCommand(@"C:\Windows\System32\OpenSSH\ssh.exe",
            ["-F", @"C:\Users\user\AppData\Local\AgentsToolkit\ssh\config", .. ssh[2..]], @"C:\Users\user");
        var linux = new LinuxTerminalCommands("foot").ForCommand("/usr/bin/ssh", ssh, "/home/user");
        var mac = new MacTerminalCommands().ForCommand("/usr/bin/ssh", ssh, "/Users/user").Arguments;

        Assert.Equal(["-w", "new", "new-tab", "-d", @"C:\Users\user", @"C:\Windows\System32\OpenSSH\ssh.exe", "-F",
            @"C:\Users\user\AppData\Local\AgentsToolkit\ssh\config", .. ssh[2..]], windows.Arguments);
        Assert.Equal(["/usr/bin/ssh", .. ssh], linux.Arguments);
        Assert.Equal("/home/user", linux.WorkingDirectory);
        Assert.EndsWith("exec '/usr/bin/ssh' '-F' '/x/config' '-t' 'agents-tray-build' '--' " +
                        @"'exec '\''/home/agents-toolkit/.local/bin/codex'\'' '\''login'\'''", mac[^1]);
        Assert.Contains("tell application \"Terminal\" to close window id w", mac);
        Assert.Throws<ArgumentException>(() =>
            new WindowsTerminalCommands().ForCommand(@"C:\ssh.exe", ["a;b"], @"C:\Users\user"));
    }

    [Fact]
    public void On_macos_an_install_or_switch_window_closes_when_its_command_ends_but_an_agent_s_stays()
    {
        const string cli = "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli";
        var mac = new MacTerminalCommands();
        var install = mac.ForInstall(new InstallRequest(AgentKind.Claude, InstallMethod.Native, "/Users/user"), cli)
            .Arguments;
        var switching = mac
            .ForSwitch(new SwitchRequest(AgentKind.Claude, "/Users/user/.local/bin/claude", "2.1.330", "/Users/user"),
                cli).Arguments;
        var agent = mac.ForAgent(new LaunchRequest("/Users/user", "main", null), cli, TerminalTarget.NewWindow)
            .Arguments;

        Assert.Contains("tell application \"Terminal\" to close window id w", install);
        Assert.Contains("tell application \"Terminal\" to set n to count of (processes of t)", switching);
        Assert.DoesNotContain("tell application \"Terminal\" to close window id w", agent);
        Assert.Contains("do script (item 1 of argv)", agent);
    }

    [Fact]
    public void Uninstall_runs_the_cli_with_the_install_s_path_and_closes_on_macos()
    {
        var windows = new WindowsTerminalCommands().ForUninstall(
            new UninstallRequest(AgentKind.Claude, @"C:\Users\user\.local\bin\claude.exe", @"C:\Users\user"),
            @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe");
        var mac = new MacTerminalCommands().ForUninstall(
            new UninstallRequest(AgentKind.Codex, "/Users/user/.local/bin/codex", "/Users/user"),
            "/Users/user/Library/Application Support/AgentsToolkit/bin/agents-toolkit-cli");

        Assert.Equal(
            [
                "-w", "new", "new-tab", "-d", @"C:\Users\user", @"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe",
                "uninstall", "--agent", "claude", "--install", @"C:\Users\user\.local\bin\claude.exe"
            ],
            windows.Arguments);
        Assert.EndsWith("'uninstall' '--agent' 'codex' '--install' '/Users/user/.local/bin/codex'", mac.Arguments[^1],
            StringComparison.Ordinal);
        Assert.Contains("tell application \"Terminal\" to close window id w", mac.Arguments);
    }

    [Fact]
    public void A_folder_that_is_not_a_full_path_is_refused()
    {
        var request = new InstallRequest(AgentKind.Claude, InstallMethod.Native, "home");

        Assert.Throws<ArgumentException>(() =>
            new LinuxTerminalCommands("foot").ForInstall(request, "/home/user/agents-toolkit-cli"));
    }
}