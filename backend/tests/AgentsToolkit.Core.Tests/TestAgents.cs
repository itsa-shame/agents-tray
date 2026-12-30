using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests;

/// <summary>The agents as the app makes them, for tests of the parts that keep nothing of this machine (installation).</summary>
internal static class TestAgents
{
    public static IAgentsService Service { get; } = AgentsService.Default();

    public static IAgent Find(AgentKind kind)
    {
        return Service.Find(kind);
    }
}