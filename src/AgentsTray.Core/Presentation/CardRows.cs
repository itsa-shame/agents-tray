using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Launch;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;
using AgentsTray.Core.Usage;

namespace AgentsTray.Core.Presentation;

public enum LimitLevel
{
    Normal,
    Caution,
    Critical,
}

/// <param name="Group">The model pool the limit belongs to (Antigravity); shown above its first window.</param>
public sealed record LimitRow(string Label, double Percent, string PercentText, string ResetText, LimitLevel Level, string? Group = null)
{
    public LimitWindow Window { get; init; }

    /// <summary>Whether this row opens its group and shows the group's name.</summary>
    public bool ShowGroup { get; init; }

    public bool IsCaution => Level == LimitLevel.Caution;

    public bool IsCritical => Level == LimitLevel.Critical;
}

/// <summary>
/// A Claude subscription or the single login of Codex or Antigravity: a tile of the card. "New agent"
/// starts the selected tile's agent (<see cref="NewAgentRequest"/>).
/// </summary>
/// <param name="IsDefault">The default: its agent is the default agent (the tray menu's "New agent") and, for Claude, its subscription the default one (also for "Resume").</param>
public sealed record AccountRow(
    string Id,
    string Name,
    string Plan,
    bool IsDefault,
    bool CanRemove,
    ValueList<LimitRow> Limits,
    string? NoDataText,
    string UpdatedText)
{
    private const string Separator = " · ";

    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The plan alone ("Max 5x", "token", "Plus"), without the agent <see cref="Plan"/> may carry.</summary>
    public string PlanName { get; init; } = "";

    /// <summary>What "New agent" starts with this tile selected, for its tooltip: "Claude · Work", "Codex".</summary>
    public string LaunchName => Agent == AgentKind.Claude ? AgentKinds.DisplayName(Agent) + Separator + Name : Name;

    /// <summary>"New agent" with this tile selected: its agent, on this subscription for Claude.</summary>
    /// <param name="defaultAccountId">The account the request carries for Codex and Antigravity (they run on their own login).</param>
    public LaunchRequest NewAgentRequest(string folder, string defaultAccountId) =>
        new(folder, Agent == AgentKind.Claude ? Id : defaultAccountId, null, Agent);

    public LimitRow? FiveHour => Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.FiveHour);

    public LimitRow? Weekly => Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.Weekly);

    /// <summary>The outer ring: the busiest 5-hour window, of any model pool.</summary>
    public LimitRow? FiveHourRing => Busiest(LimitWindow.FiveHour);

    /// <summary>The inner ring: the busiest weekly window of any model pool, else the monthly one (Codex's free plan).</summary>
    public LimitRow? LongRing => Busiest(LimitWindow.Weekly) ?? Busiest(LimitWindow.Monthly);

    /// <summary>The tile's tooltip: name and plan, then what both rings show.</summary>
    public string Tooltip
    {
        get
        {
            var title = HasPlan ? Name + Separator + Plan : Name;
            var rings = string.Join(Separator, new[] { FiveHourRing, LongRing }.OfType<LimitRow>()
                .Select(ring => ring.Group is null ? $"{ring.Label} {ring.PercentText}" : $"{ring.Label} {ring.PercentText} ({ring.Group})"));
            return rings.Length > 0 ? title + "\n" + rings : title;
        }
    }

    public bool HasNoData => NoDataText is not null;

    public bool HasUpdated => UpdatedText.Length > 0;

    public bool HasPlan => Plan.Length > 0;

    private LimitRow? Busiest(LimitWindow window) => Limits.Where(limit => limit.Window == window).MaxBy(limit => limit.Percent);
}

public sealed record SessionRow(
    int Pid,
    long? ProcStart,
    DateTimeOffset StartedAt,
    string SessionId,
    string Title,
    string Details,
    bool Working,
    bool HasPercent,
    double Percent,
    string PercentText,
    bool Warn,
    string Cwd)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The agent waits for a tool call to be approved.</summary>
    public bool Waiting { get; init; }
}

public sealed record RecentRow(string SessionId, string Title, string Details, string Cwd)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;
}

/// <summary>Turns sessions, subscriptions and usage into the texts and values the card shows.</summary>
public static class CardRows
{
    public const int ContextWarnPercent = 80;
    public const int LimitCautionPercent = 80;
    public const int LimitCriticalPercent = 95;
    private const string Separator = " · ";

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    public static SessionRow Session(ActiveSession session, Texts texts, AccountsState accounts, bool showAgent = false)
    {
        var parts = new List<string>();
        if (showAgent)
        {
            parts.Add(AgentKinds.DisplayName(session.Agent));
        }

        parts.Add(session.UsedTokens is { } used && session.WindowTokens is { } window
            ? string.Format(texts.TokensOf, Formatting.Tokens(used), Formatting.Tokens(window))
            : texts.NoContext);
        parts.Add(session.Status switch
        {
            SessionStatus.Busy => texts.Working,
            SessionStatus.Waiting => texts.Waiting,
            SessionStatus.Unknown when session.Agent != AgentKind.Claude => texts.Running,
            _ => texts.Idle,
        });
        parts.Add(session.FolderName);
        if (session.Agent == AgentKind.Claude && accounts.Accounts.Count > 1 && accounts.Find(session.AccountId) is { } account)
        {
            parts.Add(texts.AccountName(account));
        }

        var percent = session.ContextPercent;
        return new SessionRow(
            session.Pid,
            session.ProcStart,
            session.StartedAt,
            session.SessionId,
            session.Title,
            string.Join(Separator, parts.Where(part => part.Length > 0)),
            session.Working,
            percent is not null,
            percent ?? 0,
            percent is { } p ? Formatting.Percent(p) : "—",
            percent >= ContextWarnPercent,
            session.Cwd)
        {
            Agent = session.Agent,
            Waiting = session.Status == SessionStatus.Waiting,
        };
    }

    /// <summary>A Claude subscription.</summary>
    /// <param name="showAgent">Whether to put "Claude" before the plan (other agents are listed too).</param>
    public static AccountRow Account(Account account, string? planLabel, AccountUsage? usage, bool isDefault, Texts texts, DateTimeOffset now,
        bool showAgent = false)
    {
        var plan = planLabel ?? (account.IsMain ? "" : texts.TokenBadge);
        var limits = Limits(usage, texts, now);
        return new AccountRow(
            account.Id,
            texts.AccountName(account),
            showAgent ? string.Join(Separator, new[] { AgentKinds.DisplayName(AgentKind.Claude), plan }.Where(p => p.Length > 0)) : plan,
            isDefault,
            !account.IsMain,
            limits,
            limits.Count == 0 ? texts.NoUsageYet : null,
            UpdatedText(usage, texts, now))
        {
            PlanName = plan,
        };
    }

    /// <summary>The single login of Codex or Antigravity, with the plan and limits its CLI reported.</summary>
    /// <param name="isDefault">The agent is the default agent.</param>
    public static AccountRow AgentLogin(AgentKind agent, AccountUsage? usage, bool isDefault, Texts texts, DateTimeOffset now)
    {
        var limits = Limits(usage, texts, now);
        return new AccountRow(
            AgentKinds.LoginId(agent),
            AgentKinds.DisplayName(agent),
            usage?.Plan ?? "",
            isDefault,
            CanRemove: false,
            limits,
            limits.Count > 0 ? null : agent == AgentKind.Antigravity ? texts.NoAgyDataYet : texts.NoUsageYet,
            UpdatedText(usage, texts, now))
        {
            Agent = agent,
            PlanName = usage?.Plan ?? "",
        };
    }

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    public static RecentRow Recent(RecentSession recent, Texts texts, DateTimeOffset now, bool showAgent = false)
    {
        var parts = new List<string>();
        if (showAgent)
        {
            parts.Add(AgentKinds.DisplayName(recent.Agent));
        }

        parts.Add(recent.FolderName);
        parts.Add(string.Format(texts.Ago, Formatting.Duration(now - recent.LastActivity, texts.Language)));
        return new RecentRow(recent.SessionId, recent.Title, string.Join(Separator, parts), recent.Cwd) { Agent = recent.Agent };
    }

    private static ValueList<LimitRow> Limits(AccountUsage? usage, Texts texts, DateTimeOffset now)
    {
        if (usage is null)
        {
            return ValueList<LimitRow>.Empty;
        }

        string? previousGroup = null;
        var rows = new List<LimitRow>();
        foreach (var window in usage.Windows)
        {
            var label = window.Window switch
            {
                LimitWindow.FiveHour => texts.FiveHourLimit,
                LimitWindow.Monthly => texts.MonthlyLimit,
                _ => texts.WeeklyLimit,
            };
            rows.Add(Limit(label, window.State, texts, now) with
            {
                Group = window.Group,
                Window = window.Window,
                ShowGroup = window.Group is not null && window.Group != previousGroup,
            });
            previousGroup = window.Group;
        }

        return new ValueList<LimitRow>(rows);
    }

    private static string UpdatedText(AccountUsage? usage, Texts texts, DateTimeOffset now) =>
        usage is null ? "" : string.Format(texts.UpdatedAgo, Formatting.Duration(now - usage.ObservedAt, texts.Language));

    private static LimitRow Limit(string label, WindowState window, Texts texts, DateTimeOffset now)
    {
        var reset = window.IsReset ? texts.WindowReset
            : window.ResetsAt is { } resetsAt ? string.Format(texts.ResetsIn, Formatting.Duration(resetsAt - now, texts.Language))
            : "";
        var level = window.Percent >= LimitCriticalPercent ? LimitLevel.Critical
            : window.Percent >= LimitCautionPercent ? LimitLevel.Caution
            : LimitLevel.Normal;
        return new LimitRow(label, Math.Clamp(window.Percent, 0, 100), Formatting.Percent(window.Percent), reset, level);
    }
}
