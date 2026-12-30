using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Sessions;

/// <summary>
///     A server's part of a scan (<see cref="SessionsSnapshot.Servers" />): what it has installed and signed in, its
///     Claude plan, its error, and when it was read. A part read earlier is marked <see cref="Stale" />: the server did not
///     answer by the time this computer's part was ready (it was slow, or it is unreachable now).
/// </summary>
/// <param name="ReadAt">When the server's backend made this part.</param>
public sealed record ServerScan(string MachineId, DateTimeOffset ReadAt)
{
    /// <summary>The agents the server's scan read (installed there).</summary>
    public IReadOnlyList<AgentKind> Installed { get; init; } = [];

    public IReadOnlyList<AgentKind> SignedIn { get; init; } = [];

    /// <summary>The server's main Claude subscription's plan, from its credentials there.</summary>
    public string? MainPlan { get; init; }

    /// <summary>The server's signed-in Claude subscriptions in folders of their own (<see cref="SessionsSnapshot.Plans" />).</summary>
    public IReadOnlyDictionary<string, string> Plans { get; init; } = new Dictionary<string, string>();

    /// <summary>Why the server's sessions could not be read; null when they were.</summary>
    public string? Error { get; init; }

    public bool Stale { get; init; }
}
