using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using Microsoft.Extensions.Logging.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class RemoteServiceTests : IDisposable
{
    private static readonly ServerMachine Build = ServerMachine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 2222, "agents-toolkit", null));

    private readonly TempDir _dir = new();
    private readonly AppPaths _paths;
    private readonly RemoteService _remote;

    public RemoteServiceTests()
    {
        _paths = new AppPaths(_dir.Combine("data"));
        var user = new SshUserFiles(_dir.Combine("home", ".ssh", "config"), _dir.Combine("home", ".ssh", "known_hosts"));
        _remote = new RemoteService(_paths, Host.Current, user, () => new StoredMachines([Build]),
            new FakeRunner((_, _) => FakeRunner.Ok()), _dir.Combine("bin", "agents-toolkit-cli"),
            _dir.Combine("data", "backend"), NullLoggerFactory.Instance);
    }

    public void Dispose()
    {
        _dir.Dispose();
    }

    [Fact]
    public void A_server_is_reached_by_its_host_name_in_the_tray_s_configuration()
    {
        Assert.Equal(new SshTarget(_paths.SshConfigFile, "agents-tray-build"), _remote.TargetOf(Build));
    }

    [Fact]
    public void This_computer_and_a_machine_without_an_endpoint_are_not_reached_over_ssh()
    {
        Assert.Throws<ArgumentException>(() => _remote.TargetOf(ServerMachine.Local("workstation")));
        Assert.Throws<ArgumentException>(() => _remote.TargetOf(new ServerMachine("bare", "Bare")));
    }

    [Fact]
    public void The_configuration_follows_the_stored_servers()
    {
        Assert.True(_remote.WriteConfig(new StoredMachines([Build])));
        Assert.False(_remote.WriteConfig(new StoredMachines([Build])));
        Assert.Contains("Host agents-tray-build", File.ReadAllText(_remote.ConfigFile));
        Assert.True(_remote.WriteConfig(StoredMachines.None));
        Assert.DoesNotContain("Host agents-tray-build", File.ReadAllText(_remote.ConfigFile));
    }

    [Fact]
    public void A_confirmed_key_lands_in_the_tray_s_known_hosts()
    {
        var key = new HostKey("ssh-ed25519", HostKeyLinesTests.Ed25519, HostKeyLinesTests.Ed25519Fingerprint);

        _remote.TrustHostKey("203.0.113.10", 2222, key);

        Assert.True(KnownHostsFile.Holds(_paths.KnownHostsFile, "203.0.113.10", 2222, key));
    }

    [Fact]
    public void A_password_command_carries_the_ticket_s_reference_and_reads_both_known_hosts()
    {
        if (SshExecutable.Find(SshExecutable.Ssh) is null) return; // a machine without OpenSSH's client

        using var ticket = _remote.Askpass.Issue("secret-password");

        var spec = _remote.PasswordCommand(new SshLogin("203.0.113.10", 22, "root"), RemoteCommand.Exec("true"), ticket);

        Assert.Equal(ticket.Reference, spec.Environment["AGENTS_TOOLKIT_ASKPASS"]);
        Assert.Equal(_dir.Combine("data", "backend"), spec.Environment["AGENTS_TOOLKIT_INSTANCE"]);
        Assert.Equal(_dir.Combine("bin", "agents-toolkit-cli"), spec.Environment["SSH_ASKPASS"]);
        Assert.Contains(spec.Arguments, argument => argument.StartsWith("UserKnownHostsFile=", StringComparison.Ordinal) &&
                                                     argument.Contains("known_hosts", StringComparison.Ordinal));
        Assert.DoesNotContain(spec.Arguments, argument => argument.Contains("secret-password", StringComparison.Ordinal));
        Assert.True(File.Exists(_remote.ConfigFile));
    }
}
