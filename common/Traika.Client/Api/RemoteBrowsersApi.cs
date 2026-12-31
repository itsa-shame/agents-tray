using Traika.Domain.Agents;
using Traika.Domain.Config.Browsers;
using Traika.Domain.Launch;
using Traika.Protocol;
using Traika.Protocol.Api;
using Traika.Protocol.Rpc;

namespace Traika.Client.Api;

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
