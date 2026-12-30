using System.Text.Json;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Antigravity;

/// <summary>
///     Antigravity sessions: the status-line records whose agent process still runs, plus any other
///     interactive <c>agy</c> process (no status line installed, or no state change yet), shown with its
///     folder and the folder's last conversation from the CLI's own cache. Each belongs to the subscription
///     whose folder the agent runs on: the --gemini_dir in the record or on the command line, else the main one.
/// </summary>
public sealed class AgySessionScanner
{
    /// <summary>The account of a session whose folder belongs to no subscription.</summary>
    public const string UnknownAccount = "";

    private readonly Func<IReadOnlyList<AntigravityHome>> _homes;
    private readonly HostOs _os;
    private readonly IProcessProbe _probe;
    private readonly IProcessLister _processes;
    private readonly AgyStatusStore _store;

    /// <summary>Antigravity's own folder only (one subscription).</summary>
    public AgySessionScanner(AntigravityPaths paths, AgyStatusStore store, IProcessLister processes,
        IProcessProbe probe, HostOs os)
        : this(() => [new AntigravityHome(AccountsState.AntigravityMainId, paths)], store, processes, probe, os)
    {
    }

    /// <param name="homes">The subscriptions' folders, the main one first; asked on every scan, so added ones show up.</param>
    public AgySessionScanner(Func<IReadOnlyList<AntigravityHome>> homes, AgyStatusStore store, IProcessLister processes,
        IProcessProbe probe, HostOs os)
    {
        _homes = homes;
        _store = store;
        _processes = processes;
        _probe = probe;
        _os = os;
    }

    public AgyScan Scan(DateTimeOffset now)
    {
        var homes = _homes();
        var records = _store.ReadAll();
        var live = records
            .Where(record => record.Pid is { } pid && _probe.IsAlive(pid, record.ProcStart, record.StartedAt))
            .GroupBy(record => record.Pid!.Value)
            .Select(group => group.MaxBy(record => record.ObservedAt)!)
            .ToList();
        var livePids = live.Select(record => record.Pid!.Value).ToHashSet();
        var sessions = live.Select(record => FromRecord(record, AccountOf(record.GeminiDir, homes))).ToList();
        var others = _processes.List(AgyCommandLine.ProcessNames)
            .Where(process => !livePids.Contains(process.Pid) &&
                              AgyCommandLine.IsInteractive(process.Arguments))
            .ToList();
        foreach (var group in others.GroupBy(process =>
                     HomeOf(AgyCommandLine.GeminiDir(process.Arguments), homes)))
        {
            var lastConversations = group.Key is { } home
                ? LastConversations(home.Paths.LastConversationsFile)
                : new Dictionary<string, string>();
            sessions.AddRange(group.Select(process =>
                FromProcess(process, group.Key?.AccountId ?? UnknownAccount, records, lastConversations, now)));
        }

        var latestQuota = records
            .Where(record => record.Quota.Count > 0)
            .GroupBy(record => AccountOf(record.GeminiDir, homes))
            .Where(group => group.Key != UnknownAccount)
            .ToDictionary(group => group.Key, group => group.MaxBy(record => record.ObservedAt)!);
        return new AgyScan(sessions.OrderByDescending(session => session.StartedAt).ToList(), records, latestQuota);
    }

    /// <summary>
    ///     Conversations seen in the last two weeks, newest first, that can be resumed with
    ///     <c>agy --conversation &lt;id&gt;</c> on their subscription's folder.
    /// </summary>
    public IReadOnlyList<RecentSession> Recent(IReadOnlyList<AgyStatusRecord> records, IReadOnlySet<string> excludeIds,
        int max)
    {
        var homes = _homes();
        return records
            .Where(record => record.ConversationId is { } id && !excludeIds.Contains(id))
            .OrderByDescending(record => record.ObservedAt)
            .Select(record => (Record: record, AccountId: AccountOf(record.GeminiDir, homes)))
            .Where(item => item.AccountId != UnknownAccount)
            .Take(max)
            .Select(item => new RecentSession(item.Record.ConversationId!,
                item.Record.Title ?? ActiveSession.FolderNameOf(item.Record.Cwd), item.Record.Cwd,
                item.Record.ObservedAt)
            {
                Agent = AgentKind.Antigravity,
                AccountId = item.AccountId,
                ContextPercent = item.Record.ContextPercent is { } percent
                    ? (int)Math.Round(percent, MidpointRounding.AwayFromZero)
                    : ContextMath.Percent(item.Record.UsedTokens, item.Record.WindowTokens),
                UsedTokens = item.Record.WindowTokens is null ? null : item.Record.UsedTokens,
                WindowTokens = item.Record.WindowTokens,
                Model = item.Record.Model
            })
            .ToList();
    }

    /// <summary>All status records, for the session search.</summary>
    public IReadOnlyList<AgyStatusRecord> Records()
    {
        return _store.ReadAll();
    }

    /// <summary>
    ///     The subscription whose folder an agent runs on: no --gemini_dir = the main one; a folder of no subscription =
    ///     none.
    /// </summary>
    internal static AntigravityHome? HomeOf(string? geminiDir, IReadOnlyList<AntigravityHome> homes)
    {
        return geminiDir is null
            ? homes.FirstOrDefault()
            : homes.FirstOrDefault(home => SameFolder(home.Paths.GeminiDir, geminiDir));
    }

    private static string AccountOf(string? geminiDir, IReadOnlyList<AntigravityHome> homes)
    {
        return HomeOf(geminiDir, homes)?.AccountId ?? UnknownAccount;
    }

    private static bool SameFolder(string a, string b)
    {
        var comparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        return string.Equals(a.TrimEnd('\\', '/'), b.TrimEnd('\\', '/'), comparison);
    }

    private static ActiveSession FromRecord(AgyStatusRecord record, string accountId)
    {
        return new ActiveSession(
            record.Pid!.Value,
            record.ConversationId ?? record.Key,
            record.Title ?? ActiveSession.FolderNameOf(record.Cwd),
            record.Status,
            record.Cwd,
            accountId,
            record.ContextPercent is { } percent
                ? (int)Math.Round(percent, MidpointRounding.AwayFromZero)
                : ContextMath.Percent(record.UsedTokens, record.WindowTokens),
            record.WindowTokens is null ? null : record.UsedTokens,
            record.WindowTokens,
            record.Model,
            record.StartedAt ?? record.ObservedAt,
            record.ProcStart) { Agent = AgentKind.Antigravity };
    }

    private ActiveSession FromProcess(AgentProcess process, string accountId, IReadOnlyList<AgyStatusRecord> records,
        IReadOnlyDictionary<string, string> lastConversations, DateTimeOffset now)
    {
        var cwd = process.Cwd ?? "";
        var conversation = AgyCommandLine.ResumedSessionId(process.Arguments)
                           ?? (cwd.Length > 0 && lastConversations.TryGetValue(cwd, out var id) ? id : null);
        var known = conversation is null
            ? null
            : records.FirstOrDefault(record => record.ConversationId == conversation);
        var start = process.StartTime is { } local ? new DateTimeOffset(local.ToUniversalTime(), TimeSpan.Zero) : now;
        var procStart = _os == HostOs.Windows && process.StartTime is { } time ? time.ToFileTimeUtc() : (long?)null;
        return new ActiveSession(
            process.Pid,
            conversation ?? AgyStatusParser.KeyForProcess(process.Pid),
            known?.Title ?? ActiveSession.FolderNameOf(cwd),
            SessionStatus.Unknown,
            cwd,
            accountId,
            null,
            null,
            null,
            known?.Model,
            start,
            procStart) { Agent = AgentKind.Antigravity };
    }

    /// <summary>cache/last_conversations.json: absolute workspace folder → its newest conversation id.</summary>
    internal static IReadOnlyDictionary<string, string> LastConversations(string path)
    {
        var comparer = OperatingSystem.IsLinux() ? StringComparer.Ordinal : StringComparer.OrdinalIgnoreCase;
        var result = new Dictionary<string, string>(comparer);
        try
        {
            if (!File.Exists(path)) return result;

            using var document = JsonRead.TryParse(SharedFile.ReadAllText(path));
            if (document is null || !document.RootElement.IsObject()) return result;

            foreach (var property in document.RootElement.EnumerateObject())
            {
                var folder = SystemProcessLister.Normalize(SessionFileParser.CleanPath(property.Name));
                if (folder is not null && property.Value.ValueKind == JsonValueKind.String
                                       && property.Value.GetString() is { } id && Ids.IsSessionId(id))
                    result[folder] = id;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // No cache: the process is shown with its folder only.
        }

        return result;
    }
}