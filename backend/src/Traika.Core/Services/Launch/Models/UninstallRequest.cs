using Traika.Domain.Agents;

namespace Traika.Core.Services.Launch.Models;

/// <summary>Remove the install at <paramref name="Install" />; the terminal starts in <paramref name="Folder" />.</summary>
public sealed record UninstallRequest(AgentKind Agent, string Install, string Folder);