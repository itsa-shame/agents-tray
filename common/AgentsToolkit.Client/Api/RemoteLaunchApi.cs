using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

using AgentsToolkit.Protocol.Rpc;
namespace AgentsToolkit.Client.Api;

internal sealed class RemoteLaunchApi(RemoteBackend backend) : ILaunchApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<ScriptFailure>? ScriptFailed;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<HelperSilence>? HelperSilent;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<LaunchSettled>? LaunchSettled;

    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<UntypedPrompt>? PromptNotTyped;

    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchLaunch, RpcArgs.Of("request", request));
    }

    public Task<OpenedSession> OpenSessionAsync(LaunchRequest request, string prompt, string token, bool send)
    {
        return backend.CallAsync<OpenedSession>(BackendProtocol.LaunchOpenSession,
            RpcArgs.Of("request", request, "prompt", prompt, "token", token, "send", send));
    }

    public Task<HeadlessRun> RunHeadlessAsync(LaunchRequest request, string prompt, string token, int caller)
    {
        return backend.CallAsync<HeadlessRun>(BackendProtocol.LaunchRunHeadless,
            RpcArgs.Of("request", request, "prompt", prompt, "token", token, "caller", caller));
    }

    public Task<HeadlessRun> HeadlessRunAsync(string id, int waitSeconds)
    {
        return backend.CallAsync<HeadlessRun>(BackendProtocol.LaunchHeadlessRun,
            RpcArgs.Of("id", id, "waitSeconds", waitSeconds));
    }

    public Task<HeadlessRun> StopHeadlessAsync(string id)
    {
        return backend.CallAsync<HeadlessRun>(BackendProtocol.LaunchStopHeadless, RpcArgs.Of("id", id));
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

    internal void OnScriptFailed(ScriptFailure failure)
    {
        ScriptFailed?.Invoke(this, failure);
    }

    internal void OnHelperSilent(HelperSilence silence)
    {
        HelperSilent?.Invoke(this, silence);
    }

    internal void OnPromptNotTyped(UntypedPrompt untyped)
    {
        PromptNotTyped?.Invoke(this, untyped);
    }

    internal void OnLaunchSettled(LaunchSettled settled)
    {
        LaunchSettled?.Invoke(this, settled);
    }
}
