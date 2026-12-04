using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Launch;

/// <summary>
///     What one launch (<c>agents-tray-cli run</c>) takes from the settings: the agent, the subscription and the
///     configuration asked for (null: none). Answered by <see cref="LaunchSettings" />.
/// </summary>
public sealed record LaunchQuery(AgentKind Agent, string AccountId, string? ConfigId);
