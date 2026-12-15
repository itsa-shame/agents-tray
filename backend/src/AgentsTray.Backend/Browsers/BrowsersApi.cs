using AgentsTray.Core.Services.Browsers;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config.Browsers;
using AgentsTray.Domain.Launch;
using AgentsTray.Protocol.Api;

namespace AgentsTray.Backend.Browsers;

/// <summary>The browsers API over the browsers service: reading Local State and starting a browser run off the caller's thread.</summary>
internal sealed class BrowsersApi(IBrowsersService browsers) : IBrowsersApi
{
    public Task<BrowserInventory> ListAsync()
    {
        return Task.Run(browsers.Installed);
    }

    public Task<LaunchOutcome> OpenAsync(BrowserProfile profile)
    {
        return Task.Run(() => browsers.Open(profile));
    }

    public Task<NewBrowserProfile> CreateAsync(BrowserKind browser, AgentKind agent, string accountId)
    {
        return Task.Run(() => browsers.Create(browser, agent, accountId));
    }
}
