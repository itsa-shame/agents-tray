using System.Globalization;
using AgentsTray.Core.Services.Remote.Config;
using AgentsTray.Core.Services.Remote.Helpers;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Domain.Processes;

namespace AgentsTray.Core.Services.Remote.Ssh;

/// <summary>
///     The <c>ssh</c> command lines the tray runs, each with the tray's configuration (<c>-F</c>), no terminal
///     (<c>-T</c>) and the remote command as one argument after <c>--</c> (ssh reads options after the host as well).
/// </summary>
public static class SshCommandLine
{
    /// <summary>
    ///     To a stored server, never asking anything (<c>BatchMode</c>): no password, no host key question; a key that is
    ///     not trusted, or a login the key does not open, fails at once.
    /// </summary>
    public static ProcessStartSpec Batch(string ssh, SshTarget target, RemoteCommand command)
    {
        return new ProcessStartSpec(ssh,
            ["-F", target.ConfigFile, "-T", "-o", "BatchMode=yes", target.Host, "--", command.Text],
            ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>
    ///     A login with a password through the askpass helper (the setup login): the options that matter are given on
    ///     the command line, where they win over any configuration (strict host keys from the tray's and the user's known
    ///     hosts, a password or keyboard-interactive prompt, once, no keys tried).
    /// </summary>
    /// <param name="knownHosts">The known-hosts files as configuration values (<see cref="SshConfigValue" />).</param>
    /// <param name="askpass">The askpass variables (<c>AskpassEnvironment.For</c>).</param>
    public static ProcessStartSpec WithPassword(string ssh, string configFile, SshLogin login,
        IReadOnlyList<string> knownHosts, RemoteCommand command, IReadOnlyDictionary<string, string?> askpass)
    {
        return new ProcessStartSpec(ssh,
        [
            "-F", configFile, "-T",
            "-p", login.Port.ToString(CultureInfo.InvariantCulture),
            "-l", login.User,
            "-o", "BatchMode=no",
            "-o", "StrictHostKeyChecking=yes",
            "-o", "UserKnownHostsFile=" + string.Join(' ', knownHosts),
            "-o", "PubkeyAuthentication=no",
            "-o", "PreferredAuthentications=keyboard-interactive,password",
            "-o", "NumberOfPasswordPrompts=1",
            "-o", "ConnectTimeout=" + SshConfigText.ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture),
            SshAddresses.Bare(login.Address), "--", command.Text
        ], askpass, null);
    }
}
