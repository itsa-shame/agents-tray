using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Sandbox.Storage.Servers;

/// <summary>
///     The fake servers of this computer's sandbox: <c>&lt;sandbox&gt;/s/&lt;n&gt;/</c> beside the sandbox file, each with
///     its <c>server.json</c>. The stand-ins of this computer's side (ssh, ssh-keygen, Mutagen) find a server by the
///     address and port ssh was given; those of a server's side by <see cref="FakeServer.Variable" />.
/// </summary>
public static class FakeServers
{
    public const string Folder = "s";

    /// <summary>The servers' folder of this process's sandbox; null (the reason on stderr) outside a sandbox.</summary>
    public static string? FolderOf(ILogger logger)
    {
        return SandboxHome.MachineFile(Folder, logger);
    }

    /// <summary>The server that answers at the address and port; null when none does (an unknown host).</summary>
    public static FakeServer? Find(string folder, string address, int port)
    {
        if (!Directory.Exists(folder)) return null;

        foreach (var root in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
        {
            var server = new FakeServer(root);
            if (!File.Exists(server.ScenarioFile)) continue;

            var scenario = server.Scenario();
            if (string.Equals(scenario.Address, address, StringComparison.OrdinalIgnoreCase) && scenario.Port == port)
                return server;
        }

        return null;
    }

    /// <summary>The fake server a process of the server's side runs on; null on this computer's side.</summary>
    public static FakeServer? Current()
    {
        return Environment.GetEnvironmentVariable(FakeServer.Variable) is { Length: > 0 } root && Directory.Exists(root)
            ? new FakeServer(root)
            : null;
    }

    /// <summary>
    ///     This tray install's id, as a record of its own names it (<c>&lt;data&gt;/install-id</c>), found from the sandbox's
    ///     environment (the stand-in runs as the backend's child); a made-up id when the backend has written none yet.
    /// </summary>
    public static string LocalInstallId()
    {
        var os = Host.Current;
        var home = Environment.GetEnvironmentVariable(os == HostOs.Windows ? "USERPROFILE" : "HOME") ?? "";
        var paths = AppPaths.For(os, home, Environment.GetEnvironmentVariable("LOCALAPPDATA"),
            Environment.GetEnvironmentVariable("XDG_DATA_HOME"));
        try
        {
            return File.Exists(paths.InstallIdFile) ? File.ReadAllText(paths.InstallIdFile).Trim() : InstallRecordText.ForeignOwner;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return InstallRecordText.ForeignOwner;
        }
    }
}
