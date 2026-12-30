using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.Askpass;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.HostKeys;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Core.Services.Remote;

/// <summary>
///     The SSH layer over the tray's data folder (<c>&lt;data&gt;/ssh/</c>) and the system's OpenSSH.
/// </summary>
/// <param name="servers">The stored servers now (config's machines).</param>
/// <param name="commands">Runs a host-key read's ssh.</param>
/// <param name="cli">The tray's CLI, ssh's askpass helper (the executable itself).</param>
/// <param name="instanceDir">The backend's channel folder, where the askpass helper asks for a password.</param>
public sealed class RemoteService(
    AppPaths paths,
    HostOs os,
    SshUserFiles userFiles,
    Func<StoredMachines> servers,
    ICommandRunner commands,
    string cli,
    string instanceDir,
    ILoggerFactory loggers) : IRemoteService
{
    public string ConfigFile => paths.SshConfigFile;

    public AskpassVault Askpass { get; } = new();

    /// <summary>How long ssh has to exit once its input closed, before it is killed.</summary>
    public static readonly TimeSpan KillAfter = TimeSpan.FromSeconds(3);

    private readonly SshConfigWriter _config = new(paths, userFiles, os);
    private readonly HostKeyScanner _keyScanner =
        new(commands, () => SshExecutable.Find(SshExecutable.Ssh), paths.SshDir, os);
    private readonly ILogger _logger = loggers.CreateLogger<RemoteService>();

    public bool WriteConfig(StoredMachines machines)
    {
        var written = _config.Write(machines.Items);
        if (written) _logger.LogInformation("ssh: wrote {File} ({Count} servers)", ConfigFile, machines.Items.Count);
        return written;
    }

    public SshTarget TargetOf(ServerMachine server)
    {
        if (server.IsLocal || server.Endpoint is null)
            throw new ArgumentException($"The machine \"{server.Id}\" is not reached over SSH.", nameof(server));

        return new SshTarget(ConfigFile, SshConfigText.HostOf(server.Id));
    }

    public SshProcess StartRelay(ServerMachine server, RelayForward? forward = null)
    {
        var target = TargetOf(server);
        WriteConfig(servers().With(server));
        var spec = SshCommandLine.Batch(Ssh(), target,
            RemoteCommand.Exec(ServerNames.Of(server.Endpoint!.User).Cli, ServerLayout.RelayCommand), forward);
        return SshProcess.Start(spec, KillAfter, server.Id, _logger);
    }

    public HostKeyScan ScanHostKeys(string address, int port)
    {
        var scan = _keyScanner.Scan(address, port);
        _logger.LogInformation("ssh: {Address} port {Port} presented {Keys}", address, port,
            scan.Keys.Count == 0 ? scan.Problem : string.Join(", ", scan.Keys.Select(key => $"{key.Type} {key.Fingerprint}")));
        return scan;
    }

    public void TrustHostKey(string address, int port, HostKey key)
    {
        KnownHostsFile.Add(paths.KnownHostsFile, address, port, key);
        _logger.LogInformation("ssh: trusted the {Type} key {Fingerprint} of {Address} port {Port}", key.Type,
            key.Fingerprint, address, port);
    }

    public ProcessStartSpec PasswordCommand(SshLogin login, RemoteCommand command, AskpassTicket ticket)
    {
        var knownHosts = KnownHostsValues();
        WriteConfig(servers());
        return SshCommandLine.WithPassword(Ssh(), ConfigFile, login, knownHosts, command,
            AskpassEnvironment.For(cli, ticket.Reference, instanceDir));
    }

    public ProcessStartSpec KeyCommand(SshLogin login, string? identityFile, RemoteCommand command)
    {
        var knownHosts = KnownHostsValues();
        WriteConfig(servers());
        return SshCommandLine.WithKey(Ssh(), ConfigFile, login, identityFile, knownHosts, command);
    }

    public ProcessStartSpec ServerCommand(ServerMachine server, RemoteCommand command)
    {
        var target = TargetOf(server);
        WriteConfig(servers().With(server));
        return SshCommandLine.Batch(Ssh(), target, command);
    }

    public ProcessStartSpec TerminalCommand(ServerMachine server, RemoteCommand command)
    {
        var target = TargetOf(server);
        WriteConfig(servers().With(server));
        return SshCommandLine.Terminal(Ssh(), target, command);
    }

    public bool IsTrusted(string address, int port, HostKey key)
    {
        return KnownHostsFile.Holds(paths.KnownHostsFile, address, port, key) ||
               (UserKnownHostsFile() is { } user && KnownHostsFile.Holds(user, address, port, key));
    }

    public bool ForgetHostKey(string address, int port)
    {
        var forgotten = KnownHostsFile.Forget(paths.KnownHostsFile, address, port);
        if (forgotten)
            _logger.LogInformation("ssh: forgot the host key of {Address} port {Port}", address, port);
        return forgotten;
    }

    /// <summary>The tray's and the user's known hosts, as ssh's option takes them.</summary>
    private string[] KnownHostsValues()
    {
        return
        [
            SshConfigValue.Path(paths.KnownHostsFile, os, true) ??
            throw new ArgumentException($"This path cannot be given to ssh: {paths.KnownHostsFile}"),
            SshConfigValue.Path(userFiles.KnownHosts, os, true) ??
            throw new ArgumentException($"This path cannot be given to ssh: {userFiles.KnownHosts}")
        ];
    }

    /// <summary>The user's known hosts as a file this process can read (<c>~</c> as this account's home); null when unknown.</summary>
    private string? UserKnownHostsFile()
    {
        var file = userFiles.KnownHosts;
        if (file.StartsWith("~/", StringComparison.Ordinal))
            file = Path.Combine(Host.HomeDirectory(), file[2..]);
        return Path.IsPathFullyQualified(file) ? file : null;
    }

    private static string Ssh()
    {
        return SshExecutable.Find(SshExecutable.Ssh) ??
               throw new SshException(new SshFailure(SshFailureKind.SshMissing,
                   "No ssh was found on this computer (OpenSSH's client)."));
    }
}
