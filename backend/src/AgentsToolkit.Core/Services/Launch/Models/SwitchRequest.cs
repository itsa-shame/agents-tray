using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>
///     Move the install at <paramref name="Install" /> to <paramref name="Version" />; the terminal starts in
///     <paramref name="Folder" />.
/// </summary>
public sealed record SwitchRequest(AgentKind Agent, string Install, string Version, string Folder);