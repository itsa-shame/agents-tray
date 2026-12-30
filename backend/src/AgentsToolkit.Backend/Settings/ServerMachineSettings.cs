using AgentsToolkit.Backend.Machines;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Backend.Settings;

/// <summary>A server's launch-configuration choices and version choices live in its own database: the call goes to its part.</summary>
internal sealed class ServerMachineSettings(ServerMachineHost server) : IMachineSettings
{
    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return server.AskAsync((machine, _) =>
            machine.Settings.SetSubscriptionConfigAsync(agent, accountId, choice));
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return server.AskAsync((machine, _) => machine.Settings.SetVersionPrefAsync(agent, pref));
    }

    public Task SetAgentSessionsAsync(AgentSessions allowed)
    {
        return server.AskAsync((machine, _) => machine.Settings.SetAgentSessionsAsync(allowed));
    }
}
