using Traika.Core.Services.Browsers;
using Traika.Domain.Agents;
using Traika.Domain.Config.Browsers;
using Traika.Domain.Launch;
using Traika.Protocol.Api;

namespace Traika.Backend.Browsers;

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
