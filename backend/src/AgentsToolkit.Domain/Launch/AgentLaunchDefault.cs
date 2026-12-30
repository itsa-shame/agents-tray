using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     An agent listed in <see cref="LaunchConfigs" />, with the configuration "New agent" uses (null = a plain
///     launch). An agent listed without configurations keeps its empty list: its presets do not come back.
/// </summary>
public sealed record AgentLaunchDefault(AgentKind Agent, string? DefaultId);
