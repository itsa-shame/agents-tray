using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>The browsers on this computer (docs/chrome-profiles/PLAN.md): listed for the agents page, a profile opened or made.</summary>
public sealed partial class AgentActions
{
    public async Task<BrowserInventory> ListBrowsersAsync()
    {
        try
        {
            return await backend.Browsers.ListAsync();
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "browsers: could not list them");
            return BrowserInventory.None;
        }
    }

    public void OpenBrowser(BrowserProfile profile)
    {
        _ = TellAsync(backend.Browsers.OpenAsync(profile), T.ActionError);
    }

    /// <summary>
    ///     The Add subscription window's last step: the profile of the subscription just added here, found by its name (names
    ///     are unique per agent), saved with the rest of the profiles.
    /// </summary>
    public void SetBrowserProfile(AgentKind agent, string name, BrowserProfile profile)
    {
        if (LocalAccountId(agent, name) is not { } id)
        {
            _logger.LogWarning("browsers: the new {Agent} subscription is not listed yet", AgentKinds.Code(agent));
            return;
        }

        Change(() => backend.Settings.ApplyAsync(new SettingsDraft(Browsers: State.Config.Browsers.With(id, profile))));
    }

    /// <summary>This computer's subscription of the agent by its name (names are unique per agent).</summary>
    public string? LocalAccountId(AgentKind agent, string name)
    {
        return State.Accounts.Accounts.LastOrDefault(account => account.IsLocal && account.Agent == agent &&
            string.Equals(account.Name, name, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    public async Task<BrowserProfile?> CreateBrowserProfileAsync(BrowserKind browser, AgentKind agent, string accountId)
    {
        NewBrowserProfile created;
        try
        {
            created = await backend.Browsers.CreateAsync(browser, agent, accountId);
        }
        catch (BackendException error)
        {
            _logger.LogError(error, "browsers: could not make a profile");
            created = new NewBrowserProfile(null, new LaunchOutcome.Failed(error.Message));
        }

        if (created.Profile is null) await TellAsync(Task.FromResult(created.Outcome), T.ActionError);
        return created.Profile;
    }
}
