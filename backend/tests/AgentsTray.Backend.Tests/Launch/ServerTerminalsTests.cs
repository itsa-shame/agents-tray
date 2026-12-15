using AgentsTray.Backend.Launch;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Backend.Tests.Launch;

public sealed class ServerTerminalsTests
{
    private static readonly ProcessStartSpec Ssh = new(@"C:\Windows\System32\OpenSSH\ssh.exe",
        ["-F", @"C:\Users\user\AppData\Local\AgentsTray\ssh\config", "-t", "agents-tray-build-box", "--", "codex login"],
        ProcessStartSpec.NoEnvironment, null);

    [Fact]
    public void On_windows_the_cli_runs_ssh_so_the_tab_ends_with_the_server_s_code()
    {
        var cli = new TrayCli(HostOs.Windows, @"C:\Users\user\AppData\Local\Programs\AgentsTray\agents-tray-cli.exe");

        var opened = ServerTerminals.Through(cli, Ssh, false);
        var kept = ServerTerminals.Through(cli, Ssh, true);

        Assert.Equal(cli.Path, opened.FileName);
        Assert.Equal(["ssh", "--", .. Ssh.Arguments], opened.Arguments);
        Assert.Equal(["ssh", "--keep", "--", .. Ssh.Arguments], kept.Arguments);
    }

    [Fact]
    public void On_linux_the_cli_keeps_the_window_when_asked_else_ssh_runs_itself()
    {
        var cli = new TrayCli(HostOs.Linux, "/opt/agents-tray/agents-tray-cli");

        var kept = ServerTerminals.Through(cli, Ssh, true);

        Assert.Equal(cli.Path, kept.FileName);
        Assert.Equal(["ssh", "--keep", "--", .. Ssh.Arguments], kept.Arguments);
        Assert.Same(Ssh, ServerTerminals.Through(cli, Ssh, false));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void On_macos_ssh_runs_itself_as_terminal_keeps_the_window(bool keepWindow)
    {
        Assert.Same(Ssh,
            ServerTerminals.Through(new TrayCli(HostOs.MacOS, "/opt/agents-tray/agents-tray-cli"), Ssh, keepWindow));
    }
}
