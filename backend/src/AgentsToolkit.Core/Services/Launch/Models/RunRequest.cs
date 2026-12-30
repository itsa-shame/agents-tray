using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>What <c>agents-toolkit-cli run</c> was asked to start, in which folder.</summary>
/// <param name="ResumeId">The session to resume; null for a new one.</param>
/// <param name="SignIn">Codex: <c>codex login</c> instead of a session.</param>
/// <param name="ConfigId">The launch configuration to add; null for none.</param>
public sealed record RunRequest(
    AgentKind Agent,
    string AccountId,
    string? ResumeId,
    string Folder,
    bool SignIn,
    string? ConfigId)
{
    /// <summary>Codex's sign-in through its remote flow (<c>codex login --device-auth</c>): a server's, over ssh.</summary>
    public bool DeviceAuth { get; init; }

    /// <summary>What the run asks the tray app (or its database) for.</summary>
    public LaunchQuery Query => new(Agent, AccountId, ConfigId);
}