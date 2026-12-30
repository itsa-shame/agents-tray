using AgentsToolkit.Cli.Shim;

namespace AgentsToolkit.Cli.Tests.Shim;

public sealed class ShimArgumentsTests
{
    private static readonly HashSet<string> WithValue = ["-o", "-l", "-i", "-F"];

    [Fact]
    public void Mutagen_s_ssh_line_reads_as_options_host_and_command()
    {
        var parsed = ShimArguments.Parse(["-oConnectTimeout=5", "-oServerAliveInterval=10", "-p", "2222",
            "agents-tray-build", ".mutagen/agents/0.18.1/mutagen-agent synchronizer --log-level=info"], WithValue)!;

        Assert.Equal(["-oConnectTimeout=5", "-oServerAliveInterval=10"], parsed.Options);
        Assert.Equal("2222", parsed.Port);
        Assert.Equal("agents-tray-build", parsed.Host);
        Assert.Equal([".mutagen/agents/0.18.1/mutagen-agent synchronizer --log-level=info"], parsed.Rest);
    }

    [Fact]
    public void Git_s_option_with_its_value_and_a_configuration_of_its_own_left_out()
    {
        var parsed = ShimArguments.Parse(["-o", "SendEnv=GIT_PROTOCOL", "-F", "elsewhere", "host",
            "git-upload-pack 'projects/site'"], WithValue)!;

        Assert.Equal(["-o", "SendEnv=GIT_PROTOCOL"], parsed.Options);
        Assert.Equal("host", parsed.Host);
        Assert.Equal(["git-upload-pack 'projects/site'"], parsed.Rest);
    }

    [Fact]
    public void Scp_s_line_reads_as_source_then_destination_and_no_host_is_none()
    {
        var parsed = ShimArguments.Parse(["-C", "-oConnectTimeout=5", "-P", "22", "mutagen-agent.123",
            "agents-tray-build:.mutagen-agentx"], WithValue)!;

        Assert.Equal("22", parsed.Port);
        Assert.Equal("mutagen-agent.123", parsed.Host);
        Assert.Equal(["agents-tray-build:.mutagen-agentx"], parsed.Rest);
        Assert.Null(ShimArguments.Parse(["-o", "BatchMode=yes"], WithValue));
    }

    /// <summary>
    ///     The CLI's build puts both hosts into mutagen-ssh\ (and so beside every project that references it, as here):
    ///     Mutagen needs scp to install its agent on a server; a build once carried ssh.exe alone.
    /// </summary>
    [Fact]
    public void The_cli_s_build_carries_both_ssh_and_scp_in_its_mutagen_ssh_folder()
    {
        if (!OperatingSystem.IsWindows()) return;

        var folder = Path.Combine(AppContext.BaseDirectory, "mutagen-ssh");
        Assert.True(File.Exists(Path.Combine(folder, "ssh.exe")), "ssh.exe beside the CLI's build");
        Assert.True(File.Exists(Path.Combine(folder, "scp.exe")), "scp.exe beside the CLI's build");
    }

    [Fact]
    public void The_cli_is_the_shim_only_from_its_mutagen_ssh_folder()
    {
        if (!OperatingSystem.IsWindows()) return;

        Assert.Equal(ShimMode.Ssh, WindowsSshShim.ModeOf(@"C:\Programs\AgentsToolkit\mutagen-ssh\ssh.exe"));
        Assert.Equal(ShimMode.Scp, WindowsSshShim.ModeOf(@"C:\Programs\AgentsToolkit\mutagen-ssh\SCP.EXE"));
        Assert.Null(WindowsSshShim.ModeOf(@"C:\Programs\AgentsToolkit\agents-toolkit-cli.exe"));
        Assert.Null(WindowsSshShim.ModeOf(@"C:\Programs\AgentsToolkit\ssh.exe"));
        Assert.Null(WindowsSshShim.ModeOf(null));
    }
}
