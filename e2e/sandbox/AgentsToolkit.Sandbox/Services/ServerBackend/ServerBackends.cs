using AgentsToolkit.Sandbox.Storage.Servers;
using AgentsToolkit.Sandbox.Storage.Servers.Models;

namespace AgentsToolkit.Sandbox.Services.ServerBackend;

/// <summary>
///     Which backend a fake server's relay reaches. The real server-mode backend of this build runs on macOS and Linux
///     against the fake home (its Unix socket, its POSIX paths); on Windows it cannot serve a server: the paths it would
///     report (a copy's folder, an agent's executable) are Windows paths, which the tray refuses where a server's path is
///     due (FolderMapping.IsServerFolder, RemoteCommand.Of), and its PATH rule splits on ':'. There the answers are played
///     from the scenario and the server's files. A scenario may ask for either (<c>backend</c>); the real one also needs
///     the build to run (<c>serverPart</c>).
/// </summary>
public static class ServerBackends
{
    public static IServerBackend For(ServerScenario scenario)
    {
        return RealFits(scenario) ? new RealServerBackend() : new PlayedServerBackend();
    }

    /// <summary>Whether the real backend serves this server.</summary>
    public static bool RealFits(ServerScenario scenario)
    {
        return scenario.Backend switch
        {
            BackendChoice.Played => false,
            _ => !OperatingSystem.IsWindows() && scenario.ServerPart is { Length: > 0 }
        };
    }
}
