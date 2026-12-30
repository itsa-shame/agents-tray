using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshCommandLineTests
{
    private const string Ssh = "/usr/bin/ssh";
    private const string Config = "/home/user/.local/share/AgentsToolkit/ssh/config";

    [Fact]
    public void The_relay_runs_through_the_tray_s_configuration_without_a_terminal_and_never_asks()
    {
        var spec = SshCommandLine.Batch(Ssh, new SshTarget(Config, "agents-tray-build"),
            RemoteCommand.Exec(ServerNames.Current.Cli, ServerLayout.RelayCommand));

        Assert.Equal(Ssh, spec.FileName);
        Assert.Equal(
            ["-F", Config, "-T", "-o", "BatchMode=yes", "agents-tray-build", "--",
                "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'relay'"],
            spec.Arguments);
        Assert.Empty(spec.Environment);
    }

    [Fact]
    public void A_terminal_s_ssh_asks_for_a_terminal_on_the_server_through_the_tray_s_configuration()
    {
        var spec = SshCommandLine.Terminal(Ssh, new SshTarget(Config, "agents-tray-build"),
            new RemoteCommand("exec '/home/agents-toolkit/.local/bin/claude' 'auth' 'login'"));

        Assert.Equal(Ssh, spec.FileName);
        Assert.Equal(
            ["-F", Config, "-t", "agents-tray-build", "--", "exec '/home/agents-toolkit/.local/bin/claude' 'auth' 'login'"],
            spec.Arguments);
        Assert.DoesNotContain("BatchMode=yes", spec.Arguments);
    }

    [Fact]
    public void The_local_runner_s_ssh_has_a_terminal_and_notices_a_lost_connection_within_about_15_seconds()
    {
        var spec = SshCommandLine.Attach(Ssh, new SshTarget(Config, "agents-tray-build"),
            new RemoteCommand("exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' 'x'"));

        Assert.Equal(
            ["-F", Config, "-t", "-o", "ServerAliveInterval=5", "-o", "ServerAliveCountMax=3", "agents-tray-build", "--",
                "exec '.local/lib/agents-toolkit/current/agents-toolkit-cli' 'attach' 'x'"],
            spec.Arguments);
        Assert.DoesNotContain("BatchMode=yes", spec.Arguments);
    }

    [Fact]
    public void A_password_login_asks_the_tray_s_cli_with_strict_host_keys_and_no_key_tried()
    {
        var askpass = AskpassEnvironment.For("/opt/agents-toolkit/agents-toolkit-cli", "ab12", "/home/user/.local/share/AgentsToolkit/backend");

        var spec = SshCommandLine.WithPassword(Ssh, Config, new SshLogin("203.0.113.10", 2222, "root"),
            ["/home/user/.local/share/AgentsToolkit/ssh/known_hosts", "~/.ssh/known_hosts"], RemoteCommand.Exec("id", "-un"),
            askpass);

        Assert.Equal(
        [
            "-F", Config, "-T", "-p", "2222", "-l", "root",
            "-o", "StrictHostKeyChecking=yes",
            "-o", "UserKnownHostsFile=/home/user/.local/share/AgentsToolkit/ssh/known_hosts ~/.ssh/known_hosts",
            "-o", "ConnectTimeout=10",
            "-o", "ServerAliveInterval=15",
            "-o", "ServerAliveCountMax=3",
            "-o", "BatchMode=no",
            "-o", "PubkeyAuthentication=no",
            "-o", "PreferredAuthentications=password,keyboard-interactive",
            "-o", "NumberOfPasswordPrompts=1",
            "203.0.113.10", "--", "exec 'id' '-un'"
        ], spec.Arguments);
        Assert.Equal("/opt/agents-toolkit/agents-toolkit-cli", spec.Environment["SSH_ASKPASS"]);
        Assert.Equal("force", spec.Environment["SSH_ASKPASS_REQUIRE"]);
        Assert.Equal("ab12", spec.Environment["AGENTS_TOOLKIT_ASKPASS"]);
        Assert.Equal("/home/user/.local/share/AgentsToolkit/backend", spec.Environment["AGENTS_TOOLKIT_INSTANCE"]);
    }

    [Fact]
    public void A_key_login_offers_only_its_key_and_never_asks()
    {
        var spec = SshCommandLine.WithKey(Ssh, Config, new SshLogin("203.0.113.10", 22, "agents-toolkit"),
            "/home/user/.ssh/id_ed25519", ["/kh"], RemoteCommand.Exec("true"));

        Assert.Equal(
        [
            "-F", Config, "-T", "-p", "22", "-l", "agents-toolkit",
            "-o", "StrictHostKeyChecking=yes",
            "-o", "UserKnownHostsFile=/kh",
            "-o", "ConnectTimeout=10",
            "-o", "ServerAliveInterval=15",
            "-o", "ServerAliveCountMax=3",
            "-o", "BatchMode=yes",
            "-i", "/home/user/.ssh/id_ed25519", "-o", "IdentitiesOnly=yes",
            "-o", "PasswordAuthentication=no",
            "-o", "KbdInteractiveAuthentication=no",
            "203.0.113.10", "--", "exec 'true'"
        ], spec.Arguments);
        Assert.Empty(spec.Environment);
    }

    [Fact]
    public void A_login_as_in_the_user_s_configuration_names_no_key()
    {
        var spec = SshCommandLine.WithKey(Ssh, Config, new SshLogin("203.0.113.10", 22, "admin"), null, ["/kh"],
            RemoteCommand.Exec("true"));

        Assert.DoesNotContain("-i", spec.Arguments);
        Assert.DoesNotContain("IdentitiesOnly=yes", spec.Arguments);
        Assert.Contains("BatchMode=yes", spec.Arguments);
    }

    [Fact]
    public void An_ipv6_login_loses_the_brackets_ssh_does_not_take()
    {
        var spec = SshCommandLine.WithPassword(Ssh, Config, new SshLogin("[2001:db8::10]", 22, "root"), ["/kh"],
            RemoteCommand.Exec("true"), AskpassEnvironment.For("cli", "ref", "/i"));

        Assert.Equal("2001:db8::10", spec.Arguments[^3]);
    }

    [Theory]
    [InlineData("-oProxyCommand=x", 22, "root")]
    [InlineData("server.example", 0, "root")]
    [InlineData("server.example", 22, "-l")]
    public void A_login_value_ssh_would_read_otherwise_is_refused(string address, int port, string user)
    {
        Assert.Throws<ArgumentException>(() => new SshLogin(address, port, user));
    }
}
