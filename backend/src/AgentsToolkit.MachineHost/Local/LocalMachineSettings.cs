using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Core.Services.Settings;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>This computer's own settings over the settings service: saved, then published, on the caller's thread.</summary>
public sealed class LocalMachineSettings(ISettingsService settings) : IMachineSettings
{
    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return BackendErrors.Now(() => settings.SetSubscriptionConfig(agent, accountId, choice));
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return BackendErrors.Now(() => settings.SetVersionPref(agent, pref));
    }

    public Task SetAgentSessionsAsync(AgentSessions allowed)
    {
        return BackendErrors.Now(() => settings.SetAgentSessions(allowed));
    }
}
