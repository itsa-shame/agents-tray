using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Remote;

/// <summary>
///     The SSH layer of remote agents (docs/remote-agents/PLAN.md, decisions 6, 8–10): the tray's SSH configuration,
///     the target and command line of a server, the relay's <c>ssh</c>, host keys before the first login, and the
///     passwords of setup runs for ssh's askpass helper. Every <c>ssh</c> it builds reads the tray's configuration
///     (<c>-F</c>); the user's own SSH files are never written.
/// </summary>
public interface IRemoteService
{
    /// <summary>The tray's SSH configuration file.</summary>
    string ConfigFile { get; }

    /// <summary>The passwords setup runs hold for ssh's askpass helper (the CLI asks the backend for them).</summary>
    AskpassVault Askpass { get; }

    /// <summary>The configuration written for these servers when its text would change; true when it was written.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    bool WriteConfig(StoredMachines machines);

    /// <summary>How an ssh reaches the server: the tray's configuration and the server's Host name in it.</summary>
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    SshTarget TargetOf(Machine server);

    /// <summary>
    ///     <c>ssh … agents-toolkit-cli relay</c> to the server (the configuration written first, with this server in it),
    ///     never asking anything: its stdin and stdout carry the server backend's protocol.
    /// </summary>
    /// <param name="forward">
    ///     A loopback port of the server that leads to one of this computer while the relay lives: the shared memory's
    ///     store for the server's agents (docs/shared-memory/PLAN.md, decision 7). The terminals' ssh never carries it.
    /// </param>
    /// <exception cref="SshException">No ssh, or it could not be started.</exception>
    SshProcess StartRelay(Machine server, RelayForward? forward = null);

    /// <summary>The server's host keys as it presents them now, for confirmation; nothing is trusted yet.</summary>
    HostKeyScan ScanHostKeys(string address, int port);

    /// <summary>A confirmed host key added to the tray's known hosts (replacing what it held for that host).</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    void TrustHostKey(string address, int port, HostKey key);

    /// <summary>
    ///     A command run as a login with a password (the setup login), which ssh asks of the tray's CLI as its askpass
    ///     helper, by the ticket's reference; strict host keys from the tray's and the user's known hosts.
    /// </summary>
    /// <exception cref="SshException">No ssh on this computer.</exception>
    ProcessStartSpec PasswordCommand(SshLogin login, RemoteCommand command, AskpassTicket ticket);

    /// <summary>
    ///     A command run as a login with a key and never a question: a setup login of a key file or of the user's own SSH
    ///     configuration (<paramref name="identityFile" /> null), and the service user before its machine is stored;
    ///     strict host keys from the tray's and the user's known hosts.
    /// </summary>
    /// <exception cref="SshException">No ssh on this computer.</exception>
    ProcessStartSpec KeyCommand(SshLogin login, string? identityFile, RemoteCommand command);

    /// <summary>A command run on a stored server as its service user, through the tray's configuration, never asking.</summary>
    /// <exception cref="SshException">No ssh on this computer.</exception>
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    ProcessStartSpec ServerCommand(Machine server, RemoteCommand command);

    /// <summary>
    ///     <c>ssh -t</c> to a stored server running a command in a terminal the user sees (the configuration written
    ///     first): a sign-in, a CLI's install, switch or uninstall there.
    /// </summary>
    /// <exception cref="SshException">No ssh on this computer.</exception>
    /// <exception cref="ArgumentException">The machine is this computer, or has no endpoint.</exception>
    ProcessStartSpec TerminalCommand(Machine server, RemoteCommand command);

    /// <summary>Whether the tray's or the user's known hosts trust this key for this address and port.</summary>
    bool IsTrusted(string address, int port, HostKey key);

    /// <summary>The tray's known-hosts lines of this address and port removed (the user's file is never written).</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    bool ForgetHostKey(string address, int port);
}
