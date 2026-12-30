using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.MachineHost;

/// <summary>
///     The settings a machine keeps itself, because its own runner and terminals read them: which launch configuration a
///     subscription uses, which version of an agent runs. The other choices about a machine are the local user's.
/// </summary>
public interface IMachineSettings
{
    Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice);

    Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref);

    /// <summary>What agents on the machine may do with other agents there (a server follows the computer that links it).</summary>
    Task SetAgentSessionsAsync(AgentSessions allowed);
}
