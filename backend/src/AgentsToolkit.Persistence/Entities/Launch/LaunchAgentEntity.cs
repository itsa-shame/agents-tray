using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Entities.Launch;

/// <summary>
///     launch_agents: an agent whose launch configurations the user has, with the one "New agent" uses. The row stays
///     when its last configuration goes, so the built-in presets do not come back.
/// </summary>
internal sealed class LaunchAgentEntity
{
    public required string Agent { get; set; }

    /// <summary>
    ///     A configuration of this agent, or null for a plain launch. No foreign key: launch_configs already points
    ///     here, and the reader drops an id it does not find.
    /// </summary>
    public string? DefaultConfigId { get; set; }

    /// <summary>The agent's default; null for an unknown agent (whether the default exists is the reader's check).</summary>
    public AgentLaunchDefault? ToAgentLaunchDefault()
    {
        return AgentKinds.Parse(Agent) is { } agent ? new AgentLaunchDefault(agent, DefaultConfigId) : null;
    }

    public static LaunchAgentEntity From(AgentLaunchDefault launch)
    {
        return new LaunchAgentEntity { Agent = AgentKinds.Code(launch.Agent), DefaultConfigId = launch.DefaultId };
    }
}
