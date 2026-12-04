using AgentsTray.Domain;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Sessions;

/// <summary>A finished session that can be resumed.</summary>
public sealed record RecentSession(string SessionId, string Title, string Cwd, DateTimeOffset LastActivity)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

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
            LastActivity);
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
            { Agent = pin.Agent, AccountId = pin.AccountId };
    }
}

public static class RecentSessionFinder
{
    private const int CandidatesPerResult = 4;
    private const int PromptTitleLength = 80;

    public static IReadOnlyList<RecentSession> Find(
        string projectsDir, IReadOnlySet<string> excludeIds, int max, TranscriptCache cache)
    {
        var results = new List<RecentSession>();
        foreach (var file in Candidates(projectsDir).Take(max * CandidatesPerResult))
        {
            if (results.Count >= max) break;

            var sessionId = Path.GetFileNameWithoutExtension(file.Name);
            if (!Ids.IsSessionId(sessionId) || excludeIds.Contains(sessionId)) continue;

            var facts = cache.Get(file.FullName);
            var title = TitleOf(facts);
            // Resume where the session started, not where its shell last wandered to.
            if ((facts.StartCwd ?? facts.Cwd) is { } cwd && title is not null)
            {
                var window = ContextMath.WindowFor(facts.Model, facts.UsedTokens);
                results.Add(new RecentSession(sessionId, title, cwd, facts.LastTimestamp ?? file.LastWriteTimeUtc)
                {
                    PromptText = RecentSession.JoinPrompts(facts.FirstPrompt, facts.LastPrompt),
                    ContextPercent = ContextMath.Percent(facts.UsedTokens, window),
                    UsedTokens = window is null ? null : facts.UsedTokens,
                    WindowTokens = window,
                    Model = facts.Model
                });
            }
        }

        return results;
    }

    private static string? TitleOf(TranscriptFacts facts)
    {
        if (facts.AiTitle.Length > 0) return facts.AiTitle;

        var line = facts.LastPrompt?.Split('\n', 2)[0].Trim();
        return string.IsNullOrEmpty(line) ? null :
            line.Length > PromptTitleLength ? line[..PromptTitleLength] + "…" : line;
    }

    /// <summary>Top-level transcripts of every project, newest first (sub-agent transcripts live deeper).</summary>
    private static IEnumerable<FileInfo> Candidates(string projectsDir)
    {
        try
        {
            if (!Directory.Exists(projectsDir)) return [];

            return new DirectoryInfo(projectsDir)
                .EnumerateDirectories()
                .SelectMany(dir => dir.EnumerateFiles("*.jsonl", SearchOption.TopDirectoryOnly))
                .OrderByDescending(file => file.LastWriteTimeUtc)
                .ToList();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return [];
        }
    }
}