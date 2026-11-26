using System.Collections.Immutable;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Sessions.Processes;

namespace AgentsTray.Core.Sessions.Codex;

public sealed record CodexScan(IReadOnlyList<ActiveSession> Sessions, CodexRateLimits? RateLimits);

/// <summary>
/// Codex sessions without touching Codex's configuration: every interactive <c>codex</c> process is
/// a session, matched to the rollout it writes by folder and time (or by the id on a
/// <c>codex resume &lt;id&gt;</c> command line). Title, context, model and the rate limits come from
/// the rollouts; Codex writes no record of a pending approval, so a session is working or idle.
/// </summary>
public sealed class CodexSessionScanner
{
    private const int LiveDays = 7;
    private const int RecentDays = 30;
    private const int LimitFiles = 12;
    private const int PromptTitleLength = 80;
    private static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RecentWrite = TimeSpan.FromSeconds(30);

    private readonly CodexPaths _paths;
    private readonly IProcessLister _processes;
    private readonly HostOs _os;
    private readonly CodexSessionIndex _index;
    private ImmutableDictionary<string, Head> _heads = ImmutableDictionary<string, Head>.Empty;
    private ImmutableDictionary<string, Tail> _tails = ImmutableDictionary<string, Tail>.Empty;

    public CodexSessionScanner(CodexPaths paths, IProcessLister processes, HostOs os)
    {
        _paths = paths;
        _processes = processes;
        _os = os;
        _index = new CodexSessionIndex(paths.SessionIndexFile);
    }

    public CodexScan Scan(DateTimeOffset now)
    {
        var files = CodexRolloutFiles.Recent(_paths.SessionsDir, LiveDays);
        var processes = _processes.List(AgentProcessFilter.ProcessNames(AgentKind.Codex))
            .Where(process => AgentProcessFilter.IsInteractive(AgentKind.Codex, process.Arguments))
            .ToList();
        var names = processes.Count > 0 ? _index.Names() : ImmutableDictionary<string, string>.Empty;
        var threads = processes.Count == 0 ? [] : Candidates(files, processes);
        var sessions = Match(processes, threads)
            .Select(pair => Describe(pair.Process, pair.Thread, names, now))
            .OrderByDescending(session => session.StartedAt)
            .ToList();
        return new CodexScan(sessions, LatestLimits(files));
    }

    /// <summary>Finished sessions, newest first, that can be resumed with <c>codex resume &lt;id&gt;</c>.</summary>
    public IReadOnlyList<RecentSession> Recent(IReadOnlySet<string> excludeIds, int max) => Finished(excludeIds, max, RecentDays);

    /// <summary>Finished sessions of every day folder, newest first, for the session search.</summary>
    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max) => Finished(excludeIds, max, int.MaxValue);

    private List<RecentSession> Finished(IReadOnlySet<string> excludeIds, int max, int days)
    {
        var names = _index.Names();
        var results = new List<RecentSession>();
        foreach (var file in CodexRolloutFiles.Recent(_paths.SessionsDir, days))
        {
            if (results.Count >= max)
            {
                break;
            }

            if (excludeIds.Contains(file.ThreadId) || results.Any(r => r.SessionId == file.ThreadId))
            {
                continue;
            }

            var head = HeadOf(file);
            var title = TitleOf(file.ThreadId, head, names);
            if (head.Meta is not { IsUserThread: true } meta || title is null)
            {
                continue;
            }

            var last = TailOf(file).LastTimestamp ?? new DateTimeOffset(file.LastWriteUtc, TimeSpan.Zero);
            results.Add(new RecentSession(file.ThreadId, title, meta.Cwd, last)
            {
                Agent = AgentKind.Codex,
                PromptText = RecentSession.JoinPrompts(head.Prompt),
            });
        }

        return results;
    }

    private List<RolloutThread> Candidates(IReadOnlyList<CodexRolloutFile> files, List<AgentProcess> processes)
    {
        var earliest = processes.Select(p => p.StartTime ?? DateTime.MinValue).Min().ToUniversalTime() - StartTolerance;
        var resumed = processes.Select(p => AgentProcessFilter.ResumedSessionId(AgentKind.Codex, p.Arguments)).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return files
            .Where(file => file.LastWriteUtc >= earliest || resumed.Contains(file.ThreadId))
            .Select(file => new RolloutThread(file, HeadOf(file).Meta))
            .Where(thread => thread.Meta is { IsUserThread: true })
            .ToList();
    }

    /// <summary>
    /// Pairs processes with threads: a resumed id wins; a new thread belongs to the newest process of
    /// its folder that started before it; a process left without one takes the newest thread of its
    /// folder written since it started (a session resumed from the picker).
    /// </summary>
    internal static IReadOnlyList<(AgentProcess Process, RolloutThread? Thread)> Match(IReadOnlyList<AgentProcess> processes, IReadOnlyList<RolloutThread> threads)
    {
        var owned = processes.ToDictionary(p => p.Pid, _ => new List<RolloutThread>());
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var process in processes)
        {
            if (AgentProcessFilter.ResumedSessionId(AgentKind.Codex, process.Arguments) is { } id
                && threads.Where(t => string.Equals(t.File.ThreadId, id, StringComparison.OrdinalIgnoreCase)).MaxBy(t => t.File.LastWriteUtc) is { } thread)
            {
                owned[process.Pid].Add(thread);
                taken.Add(thread.File.Path);
            }
        }

        var resumedPids = owned.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key).ToHashSet();
        foreach (var thread in threads.Where(t => !taken.Contains(t.File.Path)))
        {
            var owner = processes
                .Where(p => !resumedPids.Contains(p.Pid) && SameFolder(p.Cwd, thread.Meta!.Cwd)
                    && p.StartTime is { } start && start.ToUniversalTime() <= thread.Meta.StartedAt.UtcDateTime + StartTolerance)
                .MaxBy(p => p.StartTime);
            if (owner is not null)
            {
                owned[owner.Pid].Add(thread);
                taken.Add(thread.File.Path);
            }
        }

        foreach (var process in processes.Where(p => owned[p.Pid].Count == 0).OrderByDescending(p => p.StartTime))
        {
            var start = (process.StartTime ?? DateTime.MinValue).ToUniversalTime();
            var thread = threads
                .Where(t => !taken.Contains(t.File.Path) && SameFolder(process.Cwd, t.Meta!.Cwd) && t.File.LastWriteUtc >= start - StartTolerance)
                .MaxBy(t => t.File.LastWriteUtc);
            if (thread is not null)
            {
                owned[process.Pid].Add(thread);
                taken.Add(thread.File.Path);
            }
        }

        return processes.Select(p => (p, owned[p.Pid].MaxBy(t => t.File.LastWriteUtc))).ToList();
    }

    private ActiveSession Describe(AgentProcess process, RolloutThread? thread, IReadOnlyDictionary<string, string> names, DateTimeOffset now)
    {
        var start = process.StartTime is { } local ? new DateTimeOffset(local.ToUniversalTime(), TimeSpan.Zero) : now;
        var procStart = _os == HostOs.Windows && process.StartTime is { } time ? time.ToFileTimeUtc() : (long?)null;
        var cwd = thread?.Meta?.Cwd ?? process.Cwd ?? "";
        if (thread is null)
        {
            // A session shows its rollout only after the first prompt.
            return new ActiveSession(process.Pid, "codex-" + process.Pid, ActiveSession.FolderNameOf(cwd), SessionStatus.Idle, cwd,
                AgentKinds.LoginId(AgentKind.Codex), null, null, null, null, start, procStart) { Agent = AgentKind.Codex };
        }

        var tail = TailOf(thread.File);
        var busy = tail.Busy ?? now - new DateTimeOffset(thread.File.LastWriteUtc, TimeSpan.Zero) < RecentWrite;
        var title = TitleOf(thread.File.ThreadId, HeadOf(thread.File), names) ?? ActiveSession.FolderNameOf(cwd);
        return new ActiveSession(
            process.Pid,
            thread.File.ThreadId,
            title,
            busy ? SessionStatus.Busy : SessionStatus.Idle,
            cwd,
            AgentKinds.LoginId(AgentKind.Codex),
            ContextMath.Percent(tail.UsedTokens, tail.WindowTokens),
            tail.WindowTokens is null ? null : tail.UsedTokens,
            tail.WindowTokens,
            tail.Model,
            start,
            procStart) { Agent = AgentKind.Codex };
    }

    /// <summary>The newest limits any recent rollout recorded.</summary>
    private CodexRateLimits? LatestLimits(IReadOnlyList<CodexRolloutFile> files) =>
        files.Take(LimitFiles)
            .Select(file => TailOf(file).RateLimits)
            .OfType<CodexRateLimits>()
            .MaxBy(limits => limits.ObservedAt);

    private static string? TitleOf(string threadId, Head head, IReadOnlyDictionary<string, string> names)
    {
        if (names.TryGetValue(threadId, out var name))
        {
            return name;
        }

        var line = head.Prompt?.Split('\n', 2)[0].Trim();
        return string.IsNullOrEmpty(line) ? null : line.Length > PromptTitleLength ? line[..PromptTitleLength] + "…" : line;
    }

    /// <summary>The head never changes once the first prompt is in; until then it is read again as the file grows.</summary>
    private Head HeadOf(CodexRolloutFile file)
    {
        if (_heads.TryGetValue(file.Path, out var cached) && (cached.Prompt is not null || cached.Length == file.Length))
        {
            return cached;
        }

        var head = new Head(CodexRolloutReader.ReadMeta(file.Path), CodexRolloutReader.ReadFirstPrompt(file.Path), file.Length);
        ImmutableInterlocked.Update(ref _heads, map => map.SetItem(file.Path, head));
        return head;
    }

    private CodexTailFacts TailOf(CodexRolloutFile file)
    {
        if (_tails.TryGetValue(file.Path, out var cached) && cached.Length == file.Length && cached.WriteUtc == file.LastWriteUtc)
        {
            return cached.Facts;
        }

        var facts = CodexRolloutReader.ReadTail(file.Path);
        ImmutableInterlocked.Update(ref _tails, map => map.SetItem(file.Path, new Tail(file.Length, file.LastWriteUtc, facts)));
        return facts;
    }

    internal static bool SameFolder(string? a, string? b)
    {
        if (a is null || b is null)
        {
            return a is null;
        }

        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), comparison);
    }

    internal sealed record RolloutThread(CodexRolloutFile File, CodexSessionMeta? Meta);

    private sealed record Head(CodexSessionMeta? Meta, string? Prompt, long Length);

    private sealed record Tail(long Length, DateTime WriteUtc, CodexTailFacts Facts);
}
