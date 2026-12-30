using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Installations;

namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>
///     Install <paramref name="Agent" /> with <paramref name="Method" />; the terminal starts in
///     <paramref name="Folder" />.
/// </summary>
public sealed record InstallRequest(AgentKind Agent, InstallMethod Method, string Folder);