using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Agents.Abstractions;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Tests;

/// <summary>The agents as the app makes them, for tests of the parts that keep nothing of this machine (installation).</summary>
internal static class TestAgents
{
    public static IAgentsService Service { get; } = AgentsService.Default();

    public static IAgent Find(AgentKind kind)
    {
        return Service.Find(kind);
    }
}