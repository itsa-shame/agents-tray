using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>
///     Start an agent in <paramref name="Folder" />, optionally resuming a session. The subscription
///     (<paramref name="AccountId" />) matters for Claude and Codex; Antigravity uses its own login.
/// </summary>
/// <param name="SignIn">
///     Run the agent's sign-in instead (Codex: <c>codex login</c>; Antigravity: <c>agy</c>, which asks
///     itself).
/// </param>
/// <param name="ConfigId">
///     The agent's launch configuration (flags, variables) the CLI looks up in the settings; null =
///     none.
/// </param>
public sealed record LaunchRequest(
    string Folder,
    string AccountId,
    string? ResumeSessionId,
    AgentKind Agent = AgentKind.Claude,
    bool SignIn = false,
    string? ConfigId = null)
{
    /// <summary>The machine the agent runs on (the subscription's); null = this computer.</summary>
    public string? MachineId { get; init; }

    /// <summary>
    ///     The client's id of this call, which <c>launch.cancel</c> names while the call waits (a server's launch, for its
    ///     folder's first copy); null = a call that cannot be cancelled.
    /// </summary>
    public string? CallId { get; init; }

    /// <summary>
    ///     A launch on a server: what the user lets the server have of this computer's; null = not asked yet
    ///     (<see cref="LaunchOutcome.AccessNotGiven" />).
    /// </summary>
    public Machines.ServerAccessAnswer? Access { get; init; }

    /// <summary>
    ///     Names the launch to its own runner (<c>run --ticket</c>), so a prompt waiting for the session reaches this one and
    ///     no other in the same folder. The backend's own: a client leaves it out.
    /// </summary>
    public string? Ticket { get; init; }
}