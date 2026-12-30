using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Client.Api;

internal sealed class RemoteBrowsersApi(RemoteBackend backend) : IBrowsersApi
{
    public Task<BrowserInventory> ListAsync()
    {
        return backend.CallAsync<BrowserInventory>(BackendProtocol.BrowsersList, null);
    }

    public Task<LaunchOutcome> OpenAsync(BrowserProfile profile)
    {
        return backend.CallAsync<LaunchOutcome>(BackendProtocol.BrowsersOpen, RpcArgs.Of("profile", profile));
    }

    public Task<NewBrowserProfile> CreateAsync(BrowserKind browser, AgentKind agent, string accountId)
    {
        return backend.CallAsync<NewBrowserProfile>(BackendProtocol.BrowsersCreate,
            RpcArgs.Of("browser", browser, "agent", agent, "accountId", accountId));
    }
}
