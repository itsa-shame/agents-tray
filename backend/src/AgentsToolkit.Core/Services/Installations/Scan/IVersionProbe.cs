using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Installations.Scan;

/// <summary>Asks an executable for its version (<c>--version</c>) when its files do not tell it.</summary>
public interface IVersionProbe
{
    string? Version(AgentKind agent, string executable);
}