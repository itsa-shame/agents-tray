using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Backend.Tests.Launch;

public sealed class ServerTerminalsTests
{
    private static readonly ProcessStartSpec Ssh = new(@"C:\Windows\System32\OpenSSH\ssh.exe",
        ["-F", @"C:\Users\user\AppData\Local\AgentsToolkit\ssh\config", "-t", "agents-tray-build-box", "--", "codex login"],
        ProcessStartSpec.NoEnvironment, null);

    [Fact]
    public void On_windows_the_cli_runs_ssh_so_the_tab_ends_with_the_server_s_code()
    {
        var cli = new TrayCli(HostOs.Windows, @"C:\Users\user\AppData\Local\Programs\AgentsToolkit\agents-toolkit-cli.exe");

        var opened = ServerTerminals.Through(cli, Ssh);

        Assert.Equal(cli.Path, opened.FileName);
        Assert.Equal(["ssh", "--", .. Ssh.Arguments], opened.Arguments);
    }

    [Theory]
    [InlineData(HostOs.MacOS)]
    [InlineData(HostOs.Linux)]
    public void Elsewhere_ssh_runs_itself(HostOs os)
    {
        Assert.Same(Ssh, ServerTerminals.Through(new TrayCli(os, "/opt/agents-toolkit/agents-toolkit-cli"), Ssh));
    }
}
