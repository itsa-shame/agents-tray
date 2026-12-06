using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Launch;

/// <summary>A subscription's launch choice key: one choice per agent and subscription.</summary>
public sealed record LaunchConfigChoiceKey(AgentKind Agent, string AccountId);
