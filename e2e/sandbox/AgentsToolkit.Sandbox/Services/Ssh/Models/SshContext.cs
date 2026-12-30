using AgentsToolkit.Sandbox.Storage.Servers;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Services.Ssh.Models;

/// <summary>
///     What an ssh run takes from this computer's side: the local home (<c>~</c> in file names, the default identities
///     and known hosts), the sandbox's servers folder, this tray install's id (an install record of its own names it) and
///     how a password is asked (<see cref="SshAskpass" /> in a run; a test gives its own).
/// </summary>
public sealed record SshContext(string Home, string ServersFolder, string SelfOwner, Func<string, string?> Askpass)
{
    /// <summary>This process's: the sandbox's environment; null (the reason on stderr) outside a sandbox.</summary>
    public static SshContext? FromProcess(ILogger logger)
    {
        var home = Environment.GetEnvironmentVariable(OperatingSystem.IsWindows() ? "USERPROFILE" : "HOME") ?? "";
        return FakeServers.FolderOf(logger) is { } folder
            ? new SshContext(home, folder, FakeServers.LocalInstallId(), prompt => SshAskpass.Ask(prompt, logger))
            : null;
    }
}
