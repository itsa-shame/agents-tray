using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Launch;

/// <summary>An agent run without a terminal (<c>launch.runHeadless</c>): the prompt is sent at once, the answer comes back.</summary>
/// <param name="Id">32 hex digits.</param>
/// <param name="SessionId">The agent's session, which can be resumed in a terminal; null until the agent has told it.</param>
/// <param name="Answer">The agent's final answer; null unless <see cref="HeadlessState.Done" />.</param>
/// <param name="Error">Why there is no answer.</param>
public sealed record HeadlessRun(
    string Id,
    AgentKind Agent,
    string AccountId,
    string Folder,
    DateTimeOffset StartedAt,
    HeadlessState State,
    DateTimeOffset? EndedAt = null,
    string? SessionId = null,
    string? Answer = null,
    string? Error = null);
