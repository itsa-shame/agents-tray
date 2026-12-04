using AgentsTray.Core.Services.Installations.Models;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Core.Services.Launch.Models;

/// <summary>
///     Install <paramref name="Agent" /> with <paramref name="Method" />; the terminal starts in
///     <paramref name="Folder" />.
/// </summary>
public sealed record InstallRequest(AgentKind Agent, InstallMethod Method, string Folder);