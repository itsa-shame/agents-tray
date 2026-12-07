using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Api;

using AgentsTray.Protocol.Rpc;
namespace AgentsTray.Client.Api;

internal sealed class RemoteLaunchApi(RemoteBackend backend) : ILaunchApi
{
    /// <summary>Raised on the connection's reading thread.</summary>
    public event EventHandler<ScriptFailure>? ScriptFailed;

    public Task<LaunchOutcome> LaunchAsync(LaunchRequest request)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchLaunch, RpcArgs.Of("request", request));
    }

    public Task<LaunchOutcome> SetupTokenAsync()
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchSetupToken, null);
    }

    public Task<LaunchOutcome> InstallAsync(AgentKind agent, InstallMethod method)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.LaunchInstall, RpcArgs.Of("agent", agent, "method", method));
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

    internal void OnScriptFailed(ScriptFailure failure)
    {
        ScriptFailed?.Invoke(this, failure);
    }
}
