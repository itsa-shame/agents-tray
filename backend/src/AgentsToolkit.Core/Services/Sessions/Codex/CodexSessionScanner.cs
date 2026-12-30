using System.Collections.Immutable;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Codex;

/// <summary>
///     Codex sessions without touching Codex's configuration: every interactive <c>codex</c> process is
///     a session, matched to the rollout it writes by folder and time (or by the id on a
///     <c>codex resume &lt;id&gt;</c> command line), within the Codex folder (CODEX_HOME) of its
///     subscription: the one in its environment. Title, context, model and the rate limits come from
///     the rollouts; Codex writes no record of a pending approval, so a session is working or idle.
/// </summary>
public sealed class CodexSessionScanner
{
    /// <summary>The variable that points Codex at its folder; the launcher sets it for every subscription but the main one.</summary>
    public const string HomeVariable = AgentLaunchNames.CodexHomeVariable;

    /// <summary>The account of a session whose Codex folder belongs to no subscription.</summary>
    public const string UnknownAccount = "";

    private const int LiveDays = 7;
    private const int RecentDays = 30;
    private const int LimitFiles = 12;
    private const int PromptTitleLength = 80;
    private static readonly TimeSpan StartTolerance = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan RecentWrite = TimeSpan.FromSeconds(30);
    private static readonly string[] HomeVariables = [HomeVariable];
    private readonly string _defaultHome;

    private readonly Func<IReadOnlyList<CodexHome>> _homes;
    private readonly HostOs _os;
    private readonly IProcessLister _processes;
    private ImmutableDictionary<string, Head> _heads = ImmutableDictionary<string, Head>.Empty;

    private ImmutableDictionary<string, CodexSessionIndex> _indexes =
        ImmutableDictionary<string, CodexSessionIndex>.Empty;

    private ImmutableDictionary<string, Tail> _tails = ImmutableDictionary<string, Tail>.Empty;

    /// <summary>Codex's own folder only (one subscription).</summary>
    public CodexSessionScanner(CodexPaths paths, IProcessLister processes, HostOs os)
        : this(() => [new CodexHome(AccountsState.CodexMainId, paths)], processes, os, paths.Home)
    {
    }

    /// <param name="homes">The subscriptions' Codex folders, the main one first; asked on every scan, so added ones show up.</param>
    /// <param name="defaultHome">The folder a codex process without CODEX_HOME uses (~/.codex).</param>
    public CodexSessionScanner(Func<IReadOnlyList<CodexHome>> homes, IProcessLister processes, HostOs os,
        string? defaultHome = null)
    {
        _homes = homes;
        _processes = processes;
        _os = os;
        _defaultHome = defaultHome ?? Path.Combine(Host.HomeDirectory(), ".codex");
    }

    public CodexScan Scan(DateTimeOffset now)
    {
        var homes = _homes();
        var files = homes.ToDictionary(home => home.AccountId,
            home => CodexRolloutFiles.Recent(home.Paths.SessionsDir, LiveDays));
        var processes = _processes.List(CodexCommandLine.ProcessNames, HomeVariables)
            .Where(process => CodexCommandLine.IsInteractive(process.Arguments))
            .ToList();
        var sessions = processes
            .GroupBy(process => HomeOf(process, homes, _defaultHome))
            .SelectMany(group =>
                Sessions(group.Key, group.ToList(), group.Key is null ? [] : files[group.Key.AccountId], now))
            .OrderByDescending(session => session.StartedAt)
            .ToList();
        var limits = homes
            .Select(home => (home.AccountId, Limits: LatestLimits(files[home.AccountId])))
            .Where(pair => pair.Limits is not null)
            .ToDictionary(pair => pair.AccountId, pair => pair.Limits!);
        return new CodexScan(sessions, limits);
    }

    /// <summary>
    ///     Finished sessions of every subscription, newest first, that can be resumed with <c>codex resume &lt;id&gt;</c>
    ///     .
    /// </summary>
    public IReadOnlyList<RecentSession> Recent(IReadOnlySet<string> excludeIds, int max)
    {
        return Finished(excludeIds, max, RecentDays);
    }

    /// <summary>Finished sessions of every day folder of every subscription, newest first, for the session search.</summary>
    /// <summary>The subscription of every thread that has a rollout, by the files' names.</summary>
    public IReadOnlyDictionary<string, string> Owners()
    {
        var owners = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var home in _homes())
        foreach (var file in CodexRolloutFiles.Recent(home.Paths.SessionsDir, int.MaxValue))
            owners.TryAdd(file.ThreadId, home.AccountId);

        return owners;
    }

    public IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max)
    {
        return Finished(excludeIds, max, int.MaxValue);
    }

    /// <summary>
    ///     The Codex folder a process runs in: its CODEX_HOME, else the default folder; a process whose
    ///     environment cannot be read is taken to run in the main one. Null for a folder of no subscription.
    /// </summary>
    internal static CodexHome? HomeOf(AgentProcess process, IReadOnlyList<CodexHome> homes, string defaultHome)
    {
        if (process.Variables is not { } variables) return homes.FirstOrDefault();

        var folder = variables.TryGetValue(HomeVariable, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : defaultHome;
        return Path.IsPathFullyQualified(folder)
            ? homes.FirstOrDefault(home => SameFolder(home.Paths.Home, folder))
            : null;
    }

    private IEnumerable<ActiveSession> Sessions(CodexHome? home, IReadOnlyList<AgentProcess> processes,
        IReadOnlyList<CodexRolloutFile> files, DateTimeOffset now)
    {
        var accountId = home?.AccountId ?? UnknownAccount;
        var names = home is not null && files.Count > 0
            ? IndexOf(home).Names()
            : ImmutableDictionary<string, string>.Empty;
        var threads = files.Count == 0 ? [] : Candidates(files, processes);
        return Match(processes, threads).Select(pair => Describe(pair.Process, pair.Thread, accountId, names, now));
    }

    private List<RecentSession> Finished(IReadOnlySet<string> excludeIds, int max, int days)
    {
        var homes = _homes();
        var names = homes.ToDictionary(home => home.AccountId, home => IndexOf(home).Names());
        var files = homes
            .SelectMany(home =>
                CodexRolloutFiles.Recent(home.Paths.SessionsDir, days).Select(file => (home.AccountId, File: file)))
            .OrderByDescending(item => item.File.LastWriteUtc);
        var results = new List<RecentSession>();
        foreach (var (accountId, file) in files)
        {
            if (results.Count >= max) break;

            if (excludeIds.Contains(file.ThreadId) || results.Any(r => r.SessionId == file.ThreadId)) continue;

            var head = HeadOf(file);
            var title = TitleOf(file.ThreadId, head, names[accountId]);
            if (head.Meta is not { IsUserThread: true } meta || title is null) continue;

            var tail = TailOf(file);
            var last = tail.LastTimestamp ?? new DateTimeOffset(file.LastWriteUtc, TimeSpan.Zero);
            results.Add(new RecentSession(file.ThreadId, title, meta.Cwd, last)
            {
                Agent = AgentKind.Codex,
                AccountId = accountId,
                PromptText = RecentSession.JoinPrompts(head.Prompt),
                ContextPercent = ContextMath.Percent(tail.UsedTokens, tail.WindowTokens),
                UsedTokens = tail.WindowTokens is null ? null : tail.UsedTokens,
                WindowTokens = tail.WindowTokens,
                Model = tail.Model
            });
        }

        return results;
    }

    private List<RolloutThread> Candidates(IReadOnlyList<CodexRolloutFile> files, IReadOnlyList<AgentProcess> processes)
    {
        var earliest = processes.Select(p => p.StartTime ?? DateTime.MinValue).Min().ToUniversalTime() - StartTolerance;
        var resumed = processes.Select(p => CodexCommandLine.ResumedSessionId(p.Arguments))
            .OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        return files
            .Where(file => file.LastWriteUtc >= earliest || resumed.Contains(file.ThreadId))
            .Select(file => new RolloutThread(file, HeadOf(file).Meta))
            .Where(thread => thread.Meta is { IsUserThread: true })
            .ToList();
    }

    /// <summary>
    ///     Pairs processes with threads: a resumed id wins; a new thread belongs to the newest process of
    ///     its folder that started before it; a process left without one takes the newest thread of its
    ///     folder written since it started (a session resumed from the picker).
    /// </summary>
    internal static IReadOnlyList<(AgentProcess Process, RolloutThread? Thread)> Match(
        IReadOnlyList<AgentProcess> processes, IReadOnlyList<RolloutThread> threads)
    {
        var owned = processes.ToDictionary(p => p.Pid, _ => new List<RolloutThread>());
        var taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (var process in processes)
            if (CodexCommandLine.ResumedSessionId(process.Arguments) is { } id
                && threads.Where(t => string.Equals(t.File.ThreadId, id, StringComparison.OrdinalIgnoreCase))
                    .MaxBy(t => t.File.LastWriteUtc) is { } thread)
            {
                owned[process.Pid].Add(thread);
                taken.Add(thread.File.Path);
            }

        var resumedPids = owned.Where(pair => pair.Value.Count > 0).Select(pair => pair.Key).ToHashSet();
        foreach (var thread in threads.Where(t => !taken.Contains(t.File.Path)))
        {
            var owner = processes
                .Where(p => !resumedPids.Contains(p.Pid) && SameFolder(p.Cwd, thread.Meta!.Cwd)
                                                         && p.StartTime is { } start &&
                                                         start.ToUniversalTime() <= thread.Meta.StartedAt.UtcDateTime +
                                                         StartTolerance)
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
                .Where(t => !taken.Contains(t.File.Path) && SameFolder(process.Cwd, t.Meta!.Cwd) &&
                            t.File.LastWriteUtc >= start - StartTolerance)
                .MaxBy(t => t.File.LastWriteUtc);
            if (thread is not null)
            {
                owned[process.Pid].Add(thread);
                taken.Add(thread.File.Path);
            }
        }

        return processes.Select(p => (p, owned[p.Pid].MaxBy(t => t.File.LastWriteUtc))).ToList();
    }

    private ActiveSession Describe(AgentProcess process, RolloutThread? thread, string accountId,
        IReadOnlyDictionary<string, string> names, DateTimeOffset now)
    {
        var start = process.StartTime is { } local ? new DateTimeOffset(local.ToUniversalTime(), TimeSpan.Zero) : now;
        var procStart = _os == HostOs.Windows && process.StartTime is { } time ? time.ToFileTimeUtc() : (long?)null;
        var cwd = thread?.Meta?.Cwd ?? process.Cwd ?? "";
        if (thread is null)
            // A session shows its rollout only after the first prompt.
            return new ActiveSession(process.Pid, "codex-" + process.Pid, ActiveSession.FolderNameOf(cwd),
                SessionStatus.Idle, cwd,
                accountId, null, null, null, null, start, procStart) { Agent = AgentKind.Codex };

        var tail = TailOf(thread.File);
        var busy = tail.Busy ?? now - new DateTimeOffset(thread.File.LastWriteUtc, TimeSpan.Zero) < RecentWrite;
        var title = TitleOf(thread.File.ThreadId, HeadOf(thread.File), names) ?? ActiveSession.FolderNameOf(cwd);
        return new ActiveSession(
            process.Pid,
            thread.File.ThreadId,
            title,
            tail.AsksUser ? SessionStatus.Waiting : busy ? SessionStatus.Busy : SessionStatus.Idle,
            cwd,
            accountId,
            ContextMath.Percent(tail.UsedTokens, tail.WindowTokens),
            tail.WindowTokens is null ? null : tail.UsedTokens,
            tail.WindowTokens,
            tail.Model,
            start,
            procStart) { Agent = AgentKind.Codex };
    }

    /// <summary>The newest limits any recent rollout of one Codex folder recorded.</summary>
    private CodexRateLimits? LatestLimits(IReadOnlyList<CodexRolloutFile> files)
    {
        return files.Take(LimitFiles)
            .Select(file => TailOf(file).RateLimits)
            .OfType<CodexRateLimits>()
            .MaxBy(limits => limits.ObservedAt);
    }

    private CodexSessionIndex IndexOf(CodexHome home)
    {
        return ImmutableInterlocked.GetOrAdd(ref _indexes, home.Paths.SessionIndexFile,
            path => new CodexSessionIndex(path));
    }

    private static string? TitleOf(string threadId, Head head, IReadOnlyDictionary<string, string> names)
    {
        if (names.TryGetValue(threadId, out var name)) return name;

        var line = head.Prompt?.Split('\n', 2)[0].Trim();
        return string.IsNullOrEmpty(line) ? null :
            line.Length > PromptTitleLength ? line[..PromptTitleLength] + "…" : line;
    }

    /// <summary>The head never changes once the first prompt is in; until then it is read again as the file grows.</summary>
    private Head HeadOf(CodexRolloutFile file)
    {
        if (_heads.TryGetValue(file.Path, out var cached) &&
            (cached.Prompt is not null || cached.Length == file.Length)) return cached;

        var head = new Head(CodexRolloutReader.ReadMeta(file.Path), CodexRolloutReader.ReadFirstPrompt(file.Path),
            file.Length);
        ImmutableInterlocked.Update(ref _heads, map => map.SetItem(file.Path, head));
        return head;
    }

    private CodexTailFacts TailOf(CodexRolloutFile file)
    {
        if (_tails.TryGetValue(file.Path, out var cached) && cached.Length == file.Length &&
            cached.WriteUtc == file.LastWriteUtc) return cached.Facts;

        var facts = CodexRolloutReader.ReadTail(file.Path);
        ImmutableInterlocked.Update(ref _tails,
            map => map.SetItem(file.Path, new Tail(file.Length, file.LastWriteUtc, facts)));
        return facts;
    }

    internal static bool SameFolder(string? a, string? b)
    {
        if (a is null || b is null) return a is null;

        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), comparison);
    }

    internal sealed record RolloutThread(CodexRolloutFile File, CodexSessionMeta? Meta);

    private sealed record Head(CodexSessionMeta? Meta, string? Prompt, long Length);

    private sealed record Tail(long Length, DateTime WriteUtc, CodexTailFacts Facts);
}