using AgentsTray.MachineHost.Errors;
using AgentsTray.Core.Services.Settings;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.MachineHost.Local;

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
