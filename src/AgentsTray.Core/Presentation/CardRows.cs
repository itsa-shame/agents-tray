using AgentsTray.Core.Launch;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Text;
using AgentsTray.Core.Usage;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;

namespace AgentsTray.Core.Presentation;

public enum LimitLevel
{
    Normal,
    Caution,
    Critical
}

/// <param name="Group">The model pool the limit belongs to (Antigravity); shown above its first window.</param>
public sealed record LimitRow(
    string Label,
    double Percent,
    string PercentText,
    string ResetText,
    LimitLevel Level,
    string? Group = null)
{
    public LimitWindow Window { get; init; }

    /// <summary>Whether this row opens its group and shows the group's name.</summary>
    public bool ShowGroup { get; init; }

    /// <summary>The time until the reset alone ("1h 32m"), for a pool's narrow column; "reset" once reset, empty when unknown.</summary>
    public string ResetShort { get; init; } = "";

    public bool IsCaution => Level == LimitLevel.Caution;

    public bool IsCritical => Level == LimitLevel.Critical;
}

/// <summary>
///     A model pool's windows (its name null when the agent has one pool) and its cell in the details' two-column
///     grid.
/// </summary>
public sealed record LimitGroup(string? Name, ValueList<LimitRow> Rows)
{
    public int Column { get; init; }

    public int GridRow { get; init; }
}

/// <summary>
///     A subscription of Claude, Codex or Antigravity: a tile of the card. "New agent"
///     starts the selected tile's agent (<see cref="NewAgentRequest" />).
/// </summary>
/// <param name="IsDefault">
///     The default: its agent is the default agent (the tray menu's "New agent") and its subscription
///     that agent's default one (for Claude also "Resume").
/// </param>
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

    /// <summary>The plan alone ("Max 5x", "token", "Plus"), without the agent <see cref="Plan" /> may carry.</summary>
    public string PlanName { get; init; } = "";

    /// <summary>
    ///     The launch configuration a launch on this subscription uses ("" = none): its own choice, else the agent's
    ///     default.
    /// </summary>
    public string ConfigName { get; init; } = "";

    /// <summary>The tooltip's line naming the configuration ("Configuration: Plan"); "" without one.</summary>
    public string ConfigTip { get; init; } = "";

    public bool HasConfig => ConfigName.Length > 0;

    /// <summary>
    ///     What "New agent" starts with this tile selected: "Claude · Work", "Codex · Main", with the configuration after it
    ///     when there is one ("Claude · Work · Plan").
    /// </summary>
    public string LaunchName =>
        AgentKinds.DisplayName(Agent) + Separator + Name + (HasConfig ? Separator + ConfigName : "");

    public LimitRow? FiveHour =>
        Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.FiveHour);

    public LimitRow? Weekly =>
        Limits.FirstOrDefault(limit => limit.Group is null && limit.Window == LimitWindow.Weekly);

    /// <summary>
    ///     The windows by model pool, in order, each with its place in a two-column grid (Antigravity's pools sit side by
    ///     side, so its details are about as tall as one pool's and the card wastes no height on the others).
    /// </summary>
    public IReadOnlyList<LimitGroup> LimitGroups => Limits
        .GroupBy(limit => limit.Group)
        .Select((group, index) => new LimitGroup(group.Key, new ValueList<LimitRow>(group.ToList()))
            { Column = index % 2, GridRow = index / 2 })
        .ToList();

    /// <summary>More than one named pool: the details show them as columns.</summary>
    public bool HasPools => Limits.Any(limit => limit.Group is not null) && LimitGroups.Count > 1;

    public bool HasOnePool => !HasPools;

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
                .Select(ring =>
                    ring.Group is null
                        ? $"{ring.Label} {ring.PercentText}"
                        : $"{ring.Label} {ring.PercentText} ({ring.Group})"));
            var tip = rings.Length > 0 ? title + "\n" + rings : title;
            return ConfigTip.Length > 0 ? tip + "\n" + ConfigTip : tip;
        }
    }

    public bool HasNoData => NoDataText is not null;

    public bool HasUpdated => UpdatedText.Length > 0;

    public bool HasPlan => Plan.Length > 0;

    /// <summary>"New agent" with this tile selected: its agent, on this subscription.</summary>
    public LaunchRequest NewAgentRequest(string folder)
    {
        return new LaunchRequest(folder, Id, null, Agent);
    }

    private LimitRow? Busiest(LimitWindow window)
    {
        return Limits.Where(limit => limit.Window == window).MaxBy(limit => limit.Percent);
    }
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

    /// <summary>
    ///     The hover tip: full title, agent · subscription · state, context, model, start, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;
}

public sealed record RecentRow(string SessionId, string Title, string Details, string Cwd)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The Codex subscription whose folder holds the thread; resuming runs there.</summary>
    public string? AccountId { get; init; }

    /// <summary>When the session was last active: a pin remembers it.</summary>
    public DateTimeOffset LastActivity { get; init; }

    /// <summary>
    ///     The hover tip: full title, agent, context, prompts, model, last activity, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;

    /// <summary>Pinned to the top of Recent (config <c>pinnedSessions</c>): a pin replaces the history glyph.</summary>
    public bool IsPinned { get; init; }

    public bool IsNotPinned => !IsPinned;

    /// <summary>The session back from the row, for a pin.</summary>
    public RecentSession ToSession()
    {
        return new RecentSession(SessionId, Title, Cwd, LastActivity) { Agent = Agent, AccountId = AccountId };
    }
}

/// <summary>Turns sessions, subscriptions and usage into the texts and values the card shows.</summary>
public static class CardRows
{
    public const int ContextWarnPercent = 80;
    public const int LimitCautionPercent = 80;
    public const int LimitCriticalPercent = 95;
    private const string Separator = " · ";

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    /// <param name="now">The moment the tooltip's "started … ago" counts from; null = now.</param>
    public static SessionRow Session(ActiveSession session, Texts texts, AccountsState accounts, bool showAgent = false,
        DateTimeOffset? now = null)
    {
        var parts = new List<string>();
        if (showAgent) parts.Add(AgentKinds.DisplayName(session.Agent));

        parts.Add(session.UsedTokens is { } used && session.WindowTokens is { } window
            ? string.Format(texts.TokensOf, Formatting.Tokens(used), Formatting.Tokens(window))
            : texts.NoContext);
        parts.Add(session.Status switch
        {
            SessionStatus.Busy => texts.Working,
            SessionStatus.Waiting => texts.Waiting,
            SessionStatus.Unknown when session.Agent != AgentKind.Claude => texts.Running,
            _ => texts.Idle
        });
        parts.Add(session.FolderName);
        if (AgentKinds.HasSubscriptions(session.Agent) && accounts.Of(session.Agent).Count > 1
                                                       && accounts.Find(session.AccountId) is { } account &&
                                                       account.Agent == session.Agent)
            parts.Add(texts.AccountName(account));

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
            Tip = SessionTooltips.Active(session, texts, accounts, now ?? DateTimeOffset.UtcNow)
        };
    }

    /// <summary>A subscription of any agent.</summary>
    /// <param name="planLabel">
    ///     The plan: Claude's main one from its credentials, a Codex or Antigravity one as the agent
    ///     reports it.
    /// </param>
    /// <param name="showAgent">Whether to put the agent before the plan (other agents are listed too).</param>
    public static AccountRow Account(Account account, string? planLabel, AccountUsage? usage, bool isDefault,
        Texts texts, DateTimeOffset now,
        bool showAgent = false)
    {
        var plan = planLabel ?? (account.IsMain || account.Agent != AgentKind.Claude ? "" : texts.TokenBadge);
        var limits = Limits(usage, texts, now);
        return new AccountRow(
            account.Id,
            texts.AccountName(account),
            showAgent
                ? string.Join(Separator, new[] { AgentKinds.DisplayName(account.Agent), plan }.Where(p => p.Length > 0))
                : plan,
            isDefault,
            !account.IsMain,
            limits,
            limits.Count > 0 ? null : account.Agent == AgentKind.Antigravity ? texts.NoAgyDataYet : texts.NoUsageYet,
            UpdatedText(usage, texts, now))
        {
            Agent = account.Agent,
            PlanName = plan
        };
    }

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    /// <param name="pinned">Pinned to the top of Recent.</param>
    /// <param name="accounts">The subscriptions, so the tip can name a Codex or Antigravity session's.</param>
    public static RecentRow Recent(RecentSession recent, Texts texts, DateTimeOffset now, bool showAgent = false,
        bool pinned = false,
        AccountsState? accounts = null)
    {
        var parts = new List<string>();
        if (showAgent) parts.Add(AgentKinds.DisplayName(recent.Agent));

        parts.Add(recent.FolderName);
        parts.Add(string.Format(texts.Ago, Formatting.Duration(now - recent.LastActivity, texts.Language)));
        return new RecentRow(recent.SessionId, recent.Title, string.Join(Separator, parts), recent.Cwd)
        {
            Agent = recent.Agent,
            AccountId = recent.AccountId,
            LastActivity = recent.LastActivity,
            IsPinned = pinned,
            Tip = SessionTooltips.Recent(recent, texts, now, accounts)
        };
    }

    private static ValueList<LimitRow> Limits(AccountUsage? usage, Texts texts, DateTimeOffset now)
    {
        if (usage is null) return ValueList<LimitRow>.Empty;

        string? previousGroup = null;
        var rows = new List<LimitRow>();
        foreach (var window in usage.Windows)
        {
            var label = window.Window switch
            {
                LimitWindow.FiveHour => texts.FiveHourLimit,
                LimitWindow.Monthly => texts.MonthlyLimit,
                _ => texts.WeeklyLimit
            };
            rows.Add(Limit(label, window.State, texts, now) with
            {
                Group = window.Group,
                Window = window.Window,
                ShowGroup = window.Group is not null && window.Group != previousGroup
            });
            previousGroup = window.Group;
        }

        return new ValueList<LimitRow>(rows);
    }

    private static string UpdatedText(AccountUsage? usage, Texts texts, DateTimeOffset now)
    {
        return usage is null
            ? ""
            : string.Format(texts.UpdatedAgo, Formatting.Duration(now - usage.ObservedAt, texts.Language));
    }

    private static LimitRow Limit(string label, WindowState window, Texts texts, DateTimeOffset now)
    {
        var left = window.ResetsAt is { } resetsAt ? Formatting.Duration(resetsAt - now, texts.Language) : null;
        var reset = window.IsReset ? texts.WindowReset : left is not null ? string.Format(texts.ResetsIn, left) : "";
        var level = window.Percent >= LimitCriticalPercent ? LimitLevel.Critical
            : window.Percent >= LimitCautionPercent ? LimitLevel.Caution
            : LimitLevel.Normal;
        return new LimitRow(label, Math.Clamp(window.Percent, 0, 100), Formatting.Percent(window.Percent), reset, level)
        {
            ResetShort = window.IsReset ? texts.WindowReset : left ?? ""
        };
    }
}