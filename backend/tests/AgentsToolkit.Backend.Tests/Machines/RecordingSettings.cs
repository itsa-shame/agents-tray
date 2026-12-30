using System.Collections.Concurrent;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.MachineHost;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>A server's settings that keep what agents were allowed to do there.</summary>
internal sealed class RecordingSettings : IMachineSettings
{
    public ConcurrentQueue<AgentSessions> Allowed { get; } = new();

    public Task SetSubscriptionConfigAsync(AgentKind agent, string accountId, string? choice)
    {
        return Task.CompletedTask;
    }

    public Task SetVersionPrefAsync(AgentKind agent, AgentVersionPref pref)
    {
        return Task.CompletedTask;
    }

    public Task SetAgentSessionsAsync(AgentSessions allowed)
    {
        Allowed.Enqueue(allowed);
        return Task.CompletedTask;
    }
}
