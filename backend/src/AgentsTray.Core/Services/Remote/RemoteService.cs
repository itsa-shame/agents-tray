using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Remote.Askpass;
using AgentsTray.Core.Services.Remote.Config;
using AgentsTray.Core.Services.Remote.HostKeys;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging;
using ServerMachine = AgentsTray.Domain.Config.Machines.Machine;

namespace AgentsTray.Core.Services.Remote;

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

    public SshProcess StartRelay(ServerMachine server)
    {
        var target = TargetOf(server);
        WriteConfig(servers().With(server));
        var spec = SshCommandLine.Batch(Ssh(), target, RemoteCommand.Exec(ServerLayout.Cli, ServerLayout.RelayCommand));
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
        string[] knownHosts =
        [
            SshConfigValue.Path(paths.KnownHostsFile, os, true) ??
            throw new ArgumentException($"This path cannot be given to ssh: {paths.KnownHostsFile}"),
            SshConfigValue.Path(userFiles.KnownHosts, os, true) ??
            throw new ArgumentException($"This path cannot be given to ssh: {userFiles.KnownHosts}")
        ];
        WriteConfig(servers());
        return SshCommandLine.WithPassword(Ssh(), ConfigFile, login, knownHosts, command,
            AskpassEnvironment.For(cli, ticket.Reference, instanceDir));
    }

    private static string Ssh()
    {
        return SshExecutable.Find(SshExecutable.Ssh) ??
               throw new SshException(new SshFailure(SshFailureKind.SshMissing,
                   "No ssh was found on this computer (OpenSSH's client)."));
    }
}
