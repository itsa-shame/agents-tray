using AgentsTray.Backend.Machines;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Launch.Models;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Backend.Tests.Machines;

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

    [Theory]
    [InlineData(HostOs.Linux)]
    [InlineData(HostOs.MacOS)]
    public void Elsewhere_ssh_runs_itself(HostOs os)
    {
        Assert.Same(Ssh, ServerTerminals.Through(new TrayCli(os, "/opt/agents-tray/agents-tray-cli"), Ssh, true));
    }
}
