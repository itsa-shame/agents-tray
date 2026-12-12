using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

using AgentsTray.Protocol.Rpc;
namespace AgentsTray.Client.Api;

internal sealed class RemoteLaunchApi(RemoteBackend backend) : ILaunchApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<ScriptFailure>? ScriptFailed;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<HelperSilence>? HelperSilent;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<LaunchSettled>? LaunchSettled;

    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchLaunch, RpcArgs.Of("request", request));
    }

    public Task<LaunchOutcome> SetupTokenAsync(string? machineId)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchSetupToken, RpcArgs.Of("machineId", machineId));
    }

    public Task<LaunchOutcome> InstallAsync(string? machineId, AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchInstall,
            RpcArgs.Of("machineId", machineId, "agent", agent, "method", method));
    }

    public Task<LaunchOutcome> SwitchAsync(AgentInstall install, string version)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchSwitch, RpcArgs.Of("install", install, "version", version));
    }

    public Task<LaunchOutcome> UninstallAsync(AgentInstall install)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchUninstall, RpcArgs.Of("install", install));
    }

    public Task<LaunchOutcome> OpenFolderAsync(string folder)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchOpenFolder, RpcArgs.Of("folder", folder));
    }

    public Task<LaunchOutcome> OpenDataFolderAsync()
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchOpenDataFolder, null);
    }

    public Task<string> AutomaticTerminalAsync()
    {
        return backend.CallAsync<string>(BackendProtocol.LaunchAutomaticTerminal, null);
    }

    public Task<bool> CancelAsync(string id)
    {
        return backend.CallAsync<bool>(BackendProtocol.LaunchCancel, RpcArgs.Of("id", id));
    }

    public Task<LaunchAppsSnapshot> AppsAsync(bool fresh)
    {
        return backend.CallAsync<LaunchAppsSnapshot>(BackendProtocol.LaunchApps, RpcArgs.Of("fresh", fresh));
    }

    public Task<HelperInstallOutcome> InstallHelperAsync(string appId)
    {
        return backend.CallAsync<HelperInstallOutcome>(BackendProtocol.LaunchInstallHelper, RpcArgs.Of("appId", appId));
    }

    public Task<LaunchCommand> SetupTokenCommandAsync()
    {
        return backend.CallAsync<LaunchCommand>(BackendProtocol.LaunchSetupTokenCommand, null);
    }

    public Task<LaunchCommand> SignInCommandAsync(AgentKind agent, string accountId)
    {
        return backend.CallAsync<LaunchCommand>(BackendProtocol.LaunchSignInCommand,
            RpcArgs.Of("agent", agent, "accountId", accountId));
    }

    public Task<LaunchCommand> InstallCommandAsync(AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<LaunchCommand>(BackendProtocol.LaunchInstallCommand,
            RpcArgs.Of("agent", agent, "method", method));
    }

    public Task<LaunchCommand> SwitchCommandAsync(AgentInstall install, string version)
    {
        return backend.CallAsync<LaunchCommand>(BackendProtocol.LaunchSwitchCommand,
            RpcArgs.Of("install", install, "version", version));
    }

    public Task<LaunchCommand> UninstallCommandAsync(AgentInstall install)
    {
        return backend.CallAsync<LaunchCommand>(BackendProtocol.LaunchUninstallCommand, RpcArgs.Of("install", install));
    }

    public Task<string> PrepareFolderAsync(string name)
    {
        return backend.CallAsync<string>(BackendProtocol.LaunchPrepareFolder, RpcArgs.Of("name", name));
    }

    internal void OnScriptFailed(ScriptFailure failure)
    {
        ScriptFailed?.Invoke(this, failure);
    }

    internal void OnHelperSilent(HelperSilence silence)
    {
        HelperSilent?.Invoke(this, silence);
    }

    internal void OnLaunchSettled(LaunchSettled settled)
    {
        LaunchSettled?.Invoke(this, settled);
    }
}
