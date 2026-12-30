using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>A launch configuration's key: ids are unique per agent.</summary>
public sealed record LaunchConfigKey(AgentKind Agent, string Id);
