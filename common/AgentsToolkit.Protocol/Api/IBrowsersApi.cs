using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Protocol.Api;

/// <summary>
///     The browsers on this computer (docs/chrome-profiles/PLAN.md): their profiles to choose a subscription's from
///     (the choice itself is a setting: the draft's browser profiles), opening one, and a new one made for a
///     subscription. Always this computer's: a browser runs where the user sits.
/// </summary>
public interface IBrowsersApi
{
    /// <summary>Chrome and Edge when installed, with their profiles (read from the browser's Local State).</summary>
    Task<BrowserInventory> ListAsync();

    /// <summary>The browser started on the profile.</summary>
    Task<LaunchOutcome> OpenAsync(BrowserProfile profile);

    /// <summary>
    ///     A new profile for the subscription, started in the browser (Claude's with the extension's store page); the
    ///     client drafts it as the subscription's.
    /// </summary>
    Task<NewBrowserProfile> CreateAsync(BrowserKind browser, AgentKind agent, string accountId);
}
