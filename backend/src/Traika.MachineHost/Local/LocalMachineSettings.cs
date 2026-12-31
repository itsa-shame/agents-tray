using Traika.MachineHost.Errors;
using Traika.Core.Services.Settings;
using Traika.Domain.Agents;
using Traika.Domain.Config;

namespace Traika.MachineHost.Local;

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
