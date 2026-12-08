using AgentsTray.Backend.Errors;
using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Launch;
using AgentsTray.Core.Services.Launch.Helpers;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Api;

/// <summary>
///     The launch API over the launch service: a terminal opens on the caller's thread, as before; osascript's late
///     failures come with what macOS answers about the permission.
/// </summary>
public sealed class LaunchApi : ILaunchApi
{
    private readonly string _dataDir;
    private readonly ILaunchService _launches;

    public LaunchApi(ILaunchService launches, string dataDir)
    {
        _launches = launches;
        _dataDir = dataDir;
        _launches.ScriptFailed += OnScriptFailed;
        _launches.HelperSilent += silence => HelperSilent?.Invoke(this, silence);
    }

    public event EventHandler<ScriptFailure>? ScriptFailed;

    public event EventHandler<HelperSilence>? HelperSilent;

    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return BackendErrors.Now(() => _launches.Launch(request));
    }

    public Task<LaunchOutcome> SetupTokenAsync()
    {
        return BackendErrors.Now(() => _launches.SetupToken());
    }

    public Task<LaunchOutcome> InstallAsync(AgentKind agent, InstallMethod method)
    {
        return BackendErrors.Now(() => _launches.Install(agent, method));
    }

    public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version)
    {
        return BackendErrors.Now(() => _launches.Switch(install, version));
    }

    public Task<LaunchOutcome> UninstallAsync(AgentInstall install)
    {
        return BackendErrors.Now(() => _launches.Uninstall(install));
    }

    public Task<LaunchOutcome> OpenFolderAsync(string folder)
    {
        return BackendErrors.Now(() => _launches.OpenFolder(folder));
    }

    public Task<LaunchOutcome> OpenDataFolderAsync()
    {
        try
        {
            Directory.CreateDirectory(_dataDir);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return Task.FromResult<LaunchOutcome>(new LaunchOutcome.Failed(error.Message));
        }

        return OpenFolderAsync(_dataDir);
    }

    public Task<string> AutomaticTerminalAsync()
    {
        return BackendErrors.Now(() => _launches.AutomaticTerminal());
    }

    /// <summary>A scan reads folders: on the thread pool.</summary>
    public Task<LaunchAppsSnapshot> AppsAsync(bool fresh)
    {
        return BackendErrors.OffThread(() => _launches.Apps(fresh));
    }

    /// <summary>An extension's install runs the IDE's command line for seconds: on the thread pool.</summary>
    public Task<HelperInstallOutcome> InstallHelperAsync(string appId)
    {
        return BackendErrors.OffThread(() => _launches.InstallHelper(appId));
    }

    private void OnScriptFailed(CommandResult result)
    {
        ScriptFailed?.Invoke(this,
            new ScriptFailure(AutomationConsent.FromLaunchFailure(result), result.Error.Trim()));
    }
}
