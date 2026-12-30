using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.Domain.Sessions;

/// <summary>A finished session that can be resumed.</summary>
public sealed record RecentSession(string SessionId, string Title, string Cwd, DateTimeOffset LastActivity)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The machine the session ran on (resuming runs there); null = this computer.</summary>
    public string? MachineId { get; init; }

    /// <summary>
    ///     The subscription whose Codex folder holds the thread (Codex: resuming needs that folder); null for other
    ///     agents.
    /// </summary>
    public string? AccountId { get; init; }

    /// <summary>The prompts known for the session (first and last, one per line), for search.</summary>
    public string PromptText { get; init; } = "";

    /// <summary>How full the context was at the end (its tooltip shows it); null when the agent did not say.</summary>
    public int? ContextPercent { get; init; }

    public long? UsedTokens { get; init; }

    public long? WindowTokens { get; init; }

    /// <summary>The model the session ended on, when known.</summary>
    public string? Model { get; init; }

    public string FolderName => ActiveSession.FolderNameOf(Cwd);

    /// <summary>The session as a pin: what showing and resuming it needs once it is no longer among the newest.</summary>
    public PinnedSession ToPinnedSession()
    {
        return new PinnedSession(SessionId, Agent, AccountId,
            Title.Length > PinnedSession.MaxTitleLength ? Title[..PinnedSession.MaxTitleLength] : Title, Cwd,
            LastActivity) { MachineId = Config.Machines.MachineIds.IsLocal(MachineId) ? null : MachineId };
    }

    /// <summary>The distinct non-empty prompts, one per line.</summary>
    public static string JoinPrompts(params string?[] prompts)
    {
        return string.Join('\n',
            prompts.Select(p => p?.Trim()).Where(p => !string.IsNullOrEmpty(p)).Distinct(StringComparer.Ordinal));
    }

    /// <summary>A pinned session as the recent one it was.</summary>
    public static RecentSession From(PinnedSession pin)
    {
        return new RecentSession(pin.Id, pin.Title, pin.Cwd, pin.LastActivity)
            { Agent = pin.Agent, AccountId = pin.AccountId, MachineId = pin.MachineId };
    }
}