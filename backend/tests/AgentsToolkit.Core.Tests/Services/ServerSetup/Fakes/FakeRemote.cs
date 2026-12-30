using AgentsToolkit.Core.Services.Remote;
using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;

/// <summary>
///     The SSH layer as a setup uses it, without ssh: each command line names who it logs in as (so a test can tell),
///     the askpass vault is real, and the host keys are what the test says the server presents.
/// </summary>
internal sealed class FakeRemote : IRemoteService
{
    public string ConfigFile => "/home/user/.local/share/AgentsToolkit/ssh/config";

    public AskpassVault Askpass { get; } = new();

    /// <summary>What the server presents as its host keys.</summary>
    public HostKeyScan Scan { get; set; } = new([], "no key");

    public List<HostKey> Trusted { get; } = [];

    public List<(string Address, int Port)> Forgotten { get; } = [];

    /// <summary>The tickets password logins were given, to see their passwords forgotten.</summary>
    public List<AskpassTicket> Tickets { get; } = [];

    public bool WriteConfig(StoredMachines machines)
    {
        return false;
    }

    public SshTarget TargetOf(Machine server)
    {
        return new SshTarget(ConfigFile, "agents-toolkit-" + server.Id);
    }

    public SshProcess StartRelay(Machine server, RelayForward? forward = null)
    {
        throw new NotSupportedException();
    }

    public HostKeyScan ScanHostKeys(string address, int port)
    {
        return Scan;
    }

    public void TrustHostKey(string address, int port, HostKey key)
    {
        Trusted.Add(key);
    }

    public ProcessStartSpec PasswordCommand(SshLogin login, RemoteCommand command, AskpassTicket ticket)
    {
        lock (Tickets) Tickets.Add(ticket);
        return ProcessStartSpec.Of("ssh", "password", $"{login.User}@{login.Address}", "--", command.Text);
    }

    public ProcessStartSpec KeyCommand(SshLogin login, string? identityFile, RemoteCommand command)
    {
        return ProcessStartSpec.Of("ssh", "key", $"{login.User}@{login.Address}", "--", command.Text);
    }

    public ProcessStartSpec ServerCommand(Machine server, RemoteCommand command)
    {
        return ProcessStartSpec.Of("ssh", "server", server.Id, "--", command.Text);
    }

    public ProcessStartSpec TerminalCommand(Machine server, RemoteCommand command)
    {
        return ProcessStartSpec.Of("ssh", "-t", server.Id, "--", command.Text);
    }

    public bool IsTrusted(string address, int port, HostKey key)
    {
        return Trusted.Contains(key);
    }

    public bool ForgetHostKey(string address, int port)
    {
        Forgotten.Add((address, port));
        return true;
    }
}
