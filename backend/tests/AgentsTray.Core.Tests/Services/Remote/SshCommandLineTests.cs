using AgentsTray.Core.Services.Remote.Askpass;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;

namespace AgentsTray.Core.Tests.Services.Remote;

public sealed class SshCommandLineTests
{
    private const string Ssh = "/usr/bin/ssh";
    private const string Config = "/home/user/.local/share/AgentsTray/ssh/config";

    [Fact]
    public void The_relay_runs_through_the_tray_s_configuration_without_a_terminal_and_never_asks()
    {
        var spec = SshCommandLine.Batch(Ssh, new SshTarget(Config, "agents-tray-build"),
            RemoteCommand.Exec(ServerLayout.Cli, ServerLayout.RelayCommand));

        Assert.Equal(Ssh, spec.FileName);
        Assert.Equal(
            ["-F", Config, "-T", "-o", "BatchMode=yes", "agents-tray-build", "--",
                "exec '.local/lib/agents-tray/current/agents-tray-cli' 'relay'"],
            spec.Arguments);
        Assert.Empty(spec.Environment);
    }

    [Fact]
    public void A_password_login_asks_the_tray_s_cli_with_strict_host_keys_and_no_key_tried()
    {
        var askpass = AskpassEnvironment.For("/opt/agents-tray/agents-tray-cli", "ab12", "/home/user/.local/share/AgentsTray/backend");

        var spec = SshCommandLine.WithPassword(Ssh, Config, new SshLogin("203.0.113.10", 2222, "root"),
            ["/home/user/.local/share/AgentsTray/ssh/known_hosts", "~/.ssh/known_hosts"], RemoteCommand.Exec("id", "-un"),
            askpass);

        Assert.Equal(
        [
            "-F", Config, "-T", "-p", "2222", "-l", "root",
            "-o", "BatchMode=no",
            "-o", "StrictHostKeyChecking=yes",
            "-o", "UserKnownHostsFile=/home/user/.local/share/AgentsTray/ssh/known_hosts ~/.ssh/known_hosts",
            "-o", "PubkeyAuthentication=no",
            "-o", "PreferredAuthentications=keyboard-interactive,password",
            "-o", "NumberOfPasswordPrompts=1",
            "-o", "ConnectTimeout=10",
            "203.0.113.10", "--", "exec 'id' '-un'"
        ], spec.Arguments);
        Assert.Equal("/opt/agents-tray/agents-tray-cli", spec.Environment["SSH_ASKPASS"]);
        Assert.Equal("force", spec.Environment["SSH_ASKPASS_REQUIRE"]);
        Assert.Equal("ab12", spec.Environment["AGENTS_TRAY_ASKPASS"]);
        Assert.Equal("/home/user/.local/share/AgentsTray/backend", spec.Environment["AGENTS_TRAY_INSTANCE"]);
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
