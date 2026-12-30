using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>A launch configuration with the agent it belongs to.</summary>
public sealed record AgentLaunchConfig(AgentKind Agent, LaunchConfig Config)
{
    public LaunchConfigKey Key => new(Agent, Config.Id);
}
