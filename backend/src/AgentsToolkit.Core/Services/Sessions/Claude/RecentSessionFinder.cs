using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Claude;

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

    /// <summary>The ids of the sessions that have a transcript, by the files' names; newest first.</summary>
    public static IEnumerable<string> SessionIds(string projectsDir)
    {
        return Candidates(projectsDir).Select(file => Path.GetFileNameWithoutExtension(file.Name)).Where(Ids.IsSessionId);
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