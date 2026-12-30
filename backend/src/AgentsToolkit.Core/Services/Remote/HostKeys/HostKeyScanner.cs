using System.Globalization;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Helpers;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Remote.HostKeys;

/// <summary>
///     A server's host key, read before the first login so that a later step can show its fingerprint for confirmation
///     (docs/remote-agents/PLAN.md, Setting a machine up, step 2). The system's ssh connects with no configuration
///     (<c>-F none</c>), no authentication method and a known-hosts file of its own that it may add to
///     (<c>accept-new</c>): the key lands there during the key exchange, the login then fails as meant, and the file is
///     read and deleted. So the key is the one ssh negotiates, the one it checks at every later connection; ssh-keyscan
///     is not used (the Windows build's offers a key exchange it does not support). Nothing is trusted here:
///     <see cref="KnownHostsFile" /> adds a key once it is confirmed.
/// </summary>
/// <param name="ssh">The ssh to run; null when there is none.</param>
/// <param name="scratchFolder">Where the throwaway known-hosts file lives (the tray's SSH folder, private).</param>
public sealed class HostKeyScanner(ICommandRunner commands, Func<string?> ssh, string scratchFolder, HostOs os)
{
    /// <exception cref="ArgumentException">An address or port ssh would not read as one.</exception>
    public HostKeyScan Scan(string address, int port)
    {
        if (!SshEndpoint.IsAddress(address)) throw new ArgumentException($"Not a host name or address: {address}", nameof(address));
        if (!SshEndpoint.IsPort(port)) throw new ArgumentException($"Not a port: {port}", nameof(port));
        if (ssh() is not { } program)
            return new HostKeyScan([], "No ssh was found on this computer (OpenSSH's client).")
                { ProblemKind = SshFailureKind.SshMissing };

        PrivateFolder.Ensure(scratchFolder);
        var file = Path.Combine(scratchFolder, $"scan-{Guid.NewGuid():N}.known_hosts");
        try
        {
            var result = commands.Run(Command(program, address, port, file));
            var keys = File.Exists(file) ? HostKeyLines.Parse(SharedFile.ReadAllText(file)) : [];
            return keys.Count > 0
                ? new HostKeyScan(keys, null)
                : new HostKeyScan([], Problem(result, address, port)) { ProblemKind = ProblemKind(result) };
        }
        finally
        {
            SharedFile.TryDelete(file);
        }
    }

    /// <summary>The probe's command line: the service user's name (the login never happens), every method off.</summary>
    internal ProcessStartSpec Command(string program, string address, int port, string knownHostsFile)
    {
        var knownHosts = SshConfigValue.Path(knownHostsFile, os, true) ??
                         throw new ArgumentException($"This path cannot be given to ssh: {knownHostsFile}");
        return ProcessStartSpec.Of(program,
            "-F", "none", "-T",
            "-p", port.ToString(CultureInfo.InvariantCulture),
            "-l", ServerNames.Current.User,
            "-o", "BatchMode=yes",
            "-o", "UserKnownHostsFile=" + knownHosts,
            "-o", "GlobalKnownHostsFile=none",
            "-o", "StrictHostKeyChecking=accept-new",
            "-o", "PubkeyAuthentication=no",
            "-o", "PasswordAuthentication=no",
            "-o", "KbdInteractiveAuthentication=no",
            "-o", "GSSAPIAuthentication=no",
            "-o", "HostbasedAuthentication=no",
            "-o", "ConnectTimeout=" + SshConfigText.ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture),
            "-o", "LogLevel=ERROR",
            SshAddresses.Bare(address), "--", "true");
    }

    /// <summary>Why no key came, as a kind: from ssh's words when it said any.</summary>
    private static SshFailureKind ProblemKind(CommandResult result)
    {
        return result.Error.Trim().Length > 0 ? SshFailures.Classify(result.ExitCode, result.Error).Kind : SshFailureKind.Failed;
    }

    /// <summary>Why no key came: ssh's own last words (it says only errors here), else a sentence of the tray's.</summary>
    private static string Problem(CommandResult result, string address, int port)
    {
        return result.Error.Trim().Length > 0
            ? SshFailures.Classify(result.ExitCode, result.Error).Detail
            : $"The server at {address} port {port.ToString(CultureInfo.InvariantCulture)} presented no host key.";
    }
}
