using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     What one launch (<c>agents-toolkit-cli run</c>) takes from the settings: the agent, the subscription and the
///     configuration asked for (null: none). Answered by <see cref="LaunchSettings" />.
/// </summary>
public sealed record LaunchQuery(AgentKind Agent, string AccountId, string? ConfigId);
