using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Launch;

/// <summary>A launch configuration's key: ids are unique per agent.</summary>
public sealed record LaunchConfigKey(AgentKind Agent, string Id);
