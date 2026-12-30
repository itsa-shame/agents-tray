using System.Globalization;
using AgentsToolkit.Core.Services.Remote.Config;
using AgentsToolkit.Core.Services.Remote.Helpers;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Domain.Processes;

namespace AgentsToolkit.Core.Services.Remote.Ssh;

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
    /// <param name="forward">
    ///     A port of the server forwarded to this computer while the ssh lives; a forward the server refuses (its port
    ///     is taken) is only warned about, and the command runs all the same.
    /// </param>
    public static ProcessStartSpec Batch(string ssh, SshTarget target, RemoteCommand command, RelayForward? forward = null)
    {
        string[] forwarding = forward is null ? [] : ["-o", "ExitOnForwardFailure=no", "-R", forward.Spec];
        return new ProcessStartSpec(ssh,
            ["-F", target.ConfigFile, "-T", "-o", "BatchMode=yes", .. forwarding, target.Host, "--", command.Text],
            ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>
    ///     To a stored server in a terminal the user sees (<c>-t</c>: a terminal on the server too): a sign-in or a CLI's
    ///     install, which asks its questions there. Nothing is switched off for the login: a key's passphrase can be typed.
    /// </summary>
    public static ProcessStartSpec Terminal(string ssh, SshTarget target, RemoteCommand command)
    {
        return new ProcessStartSpec(ssh, ["-F", target.ConfigFile, "-t", target.Host, "--", command.Text],
            ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>
    ///     The local runner's ssh into a server's session (<c>attach</c>, docs/remote-agents/PLAN.md, Launching): as
    ///     <see cref="Terminal" />, with a keep-alive of 5 s × 3, so a lost connection ends the run within about 15 s
    ///     (the session goes on in tmux and can be attached again) rather than the configuration's 45 s.
    /// </summary>
    public static ProcessStartSpec Attach(string ssh, SshTarget target, RemoteCommand command)
    {
        return new ProcessStartSpec(ssh,
        [
            "-F", target.ConfigFile, "-t", "-o", "ServerAliveInterval=5", "-o", "ServerAliveCountMax=3", target.Host, "--",
            command.Text
        ], ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>
    ///     A login with a password through the askpass helper (the setup login): the options that matter are given on
    ///     the command line, where they win over any configuration (strict host keys from the tray's and the user's known
    ///     hosts, the password method first, then keyboard-interactive, once, no keys tried). The password method comes
    ///     first so the prompt is the client's own, the same on every server (S1b).
    /// </summary>
    /// <param name="knownHosts">The known-hosts files as configuration values (<see cref="SshConfigValue" />).</param>
    /// <param name="askpass">The askpass variables (<c>AskpassEnvironment.For</c>).</param>
    public static ProcessStartSpec WithPassword(string ssh, string configFile, SshLogin login,
        IReadOnlyList<string> knownHosts, RemoteCommand command, IReadOnlyDictionary<string, string?> askpass)
    {
        return new ProcessStartSpec(ssh,
        [
            .. Common(configFile, login, knownHosts),
            "-o", "BatchMode=no",
            "-o", "PubkeyAuthentication=no",
            "-o", "PreferredAuthentications=password,keyboard-interactive",
            "-o", "NumberOfPasswordPrompts=1",
            SshAddresses.Bare(login.Address), "--", command.Text
        ], askpass, null);
    }

    /// <summary>
    ///     A login with a key and never a question (<c>BatchMode</c>): the setup login of a key file or of the user's own
    ///     SSH configuration, and the service user before its machine is stored. With <paramref name="identityFile" /> only
    ///     that key is offered (<c>IdentitiesOnly</c>); without, whatever the user's configuration and agent offer.
    /// </summary>
    public static ProcessStartSpec WithKey(string ssh, string configFile, SshLogin login, string? identityFile,
        IReadOnlyList<string> knownHosts, RemoteCommand command)
    {
        string[] identity = identityFile is null ? [] : ["-i", identityFile, "-o", "IdentitiesOnly=yes"];
        return new ProcessStartSpec(ssh,
        [
            .. Common(configFile, login, knownHosts),
            "-o", "BatchMode=yes",
            .. identity,
            "-o", "PasswordAuthentication=no",
            "-o", "KbdInteractiveAuthentication=no",
            SshAddresses.Bare(login.Address), "--", command.Text
        ], ProcessStartSpec.NoEnvironment, null);
    }

    /// <summary>What every login of the tray's own gives on the command line: where, as whom, which host keys, how long.</summary>
    private static IEnumerable<string> Common(string configFile, SshLogin login, IReadOnlyList<string> knownHosts)
    {
        return
        [
            "-F", configFile, "-T",
            "-p", login.Port.ToString(CultureInfo.InvariantCulture),
            "-l", login.User,
            "-o", "StrictHostKeyChecking=yes",
            "-o", "UserKnownHostsFile=" + string.Join(' ', knownHosts),
            "-o", "ConnectTimeout=" + SshConfigText.ConnectTimeoutSeconds.ToString(CultureInfo.InvariantCulture),
            "-o", "ServerAliveInterval=" + SshConfigText.KeepAliveSeconds.ToString(CultureInfo.InvariantCulture),
            "-o", "ServerAliveCountMax=" + SshConfigText.KeepAliveCount.ToString(CultureInfo.InvariantCulture)
        ];
    }
}
