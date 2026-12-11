using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The launch API of a server-mode backend (docs/protocol/relay.md): a server has no desktop, so every terminal,
///     launch app and folder to open is refused as <see cref="BackendErrorCode.Unsupported" /> before anything runs. On
///     a server the agents start through ssh and tmux (the local backend's job), not through this API.
/// </summary>
public sealed class ServerLaunchApi : ILaunchApi
{
    private const string NoDesktop = "A server has no desktop: ";

    public event EventHandler<ScriptFailure>? ScriptFailed
    {
        add { }
        remove { }
    }

    public event EventHandler<HelperSilence>? HelperSilent
    {
        add { }
        remove { }
    }

    public event EventHandler<LaunchSettled>? LaunchSettled
    {
        add { }
        remove { }
    }

    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return Refused<LaunchOutcome>("agents are not started in a terminal here.");
    }

    public Task<LaunchOutcome> SetupTokenAsync(string? machineId)
    {
        return Refused<LaunchOutcome>("no terminal opens here for a sign-in.");
    }

    public Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return Refused<LaunchOutcome>("no terminal opens here for an install.");
    }

    public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version)
    {
        return Refused<LaunchOutcome>("no terminal opens here for a switch.");
    }

    public Task<LaunchOutcome> UninstallAsync(AgentInstall install)
    {
        return Refused<LaunchOutcome>("no terminal opens here for an uninstall.");
    }

    public Task<LaunchOutcome> OpenFolderAsync(string folder)
    {
        return Refused<LaunchOutcome>("there is no file manager to open a folder in.");
    }

    public Task<LaunchOutcome> OpenDataFolderAsync()
    {
        return Refused<LaunchOutcome>("there is no file manager to open the data folder in.");
    }

    public Task<string> AutomaticTerminalAsync()
    {
        return Refused<string>("there is no terminal to pick.");
    }

    public Task<LaunchAppsSnapshot> AppsAsync(bool fresh)
    {
        return Refused<LaunchAppsSnapshot>("there are no terminals or IDEs to launch agents in.");
    }

    public Task<HelperInstallOutcome> InstallHelperAsync(string appId)
    {
        return Refused<HelperInstallOutcome>("there are no IDEs to install a helper into.");
    }

    private static Task<T> Refused<T>(string why)
    {
        return Task.FromException<T>(new BackendException(BackendErrorCode.Unsupported, NoDesktop + why));
    }
}
