using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Tips.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Card.Helpers;

/// <summary>Turns sessions, subscriptions and usage into the texts and values the card shows.</summary>
public static class CardRows
{
    public const int ContextWarnPercent = 80;
    public const int LimitCautionPercent = 80;
    public const int LimitCriticalPercent = 95;
    private const string Separator = " · ";

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    /// <param name="now">The moment the tooltip's "started … ago" counts from; null = now.</param>
    /// <param name="folder">The mapping of a server's session's folder (<see cref="FolderMarks.MappingOf" />).</param>
    /// <param name="machineName">A server's name: the row's first detail and its mark; empty for this computer.</param>
    public static SessionRow Session(ActiveSession session, Texts texts, AccountsState accounts, bool showAgent = false,
        DateTimeOffset? now = null, Domain.Folders.FolderState? folder = null, string machineName = "")
    {
        var parts = new List<string>();
        if (machineName.Length > 0) parts.Add(machineName);
        // Right after the server: the row's details end in "…" on a narrow card, and this one asks for something.
        if (FolderMarks.Text(folder, texts) is { } mark) parts.Add(mark);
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
                                                       && accounts.Find(session.MachineId, session.AccountId) is
                                                           { } account &&
                                                       account.Agent == session.Agent)
            parts.Add(texts.AccountName(account));
        // Last (docs/remote-agents/ui.md U19): after the subscription's name too.
        if (session.IsDetached) parts.Add(texts.Detached);
        if (session.IsHeadless) parts.Add(texts.Headless);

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
            MachineId = session.MachineId,
            Waiting = session.Status == SessionStatus.Waiting,
            Detached = session.IsDetached,
            Headless = session.IsHeadless,
            MachineName = machineName,
            LocalFolder = folder?.LocalFolder,
            HasConflicts = FolderMarks.NeedsResolving(folder),
            Tip = SessionTooltips.Active(session, texts, accounts, now ?? DateTimeOffset.UtcNow)
        };
    }

    /// <summary>
    ///     Whether "New agent" on <paramref name="account" /> runs its agent's sign-in first: a server's main Codex or
    ///     Antigravity subscription whose agent that server's part of the scan does not list as signed in. This computer's
    ///     agents ask for their sign-in themselves when they start; on a server Codex's browser sign-in cannot reach it.
    /// </summary>
    public static bool SignsInFirst(Account account, SessionsSnapshot snapshot)
    {
        return !account.IsLocal && account.IsMain && account.Agent is AgentKind.Codex or AgentKind.Antigravity &&
               !snapshot.SignedInOn(account.MachineId).Contains(account.Agent);
    }

    /// <summary>A subscription of any agent.</summary>
    /// <param name="planLabel">
    ///     The plan: Claude's main one from its credentials, a Codex or Antigravity one as the agent
    ///     reports it.
    /// </param>
    /// <param name="showAgent">Whether to put the agent before the plan (other agents are listed too).</param>
    /// <param name="machineName">A server's name, after the plan and in the tooltip; empty for this computer.</param>
    public static AccountRow Account(Account account, string? planLabel, AccountUsage? usage, bool isDefault,
        Texts texts, DateTimeOffset now,
        bool showAgent = false, string machineName = "")
    {
        var plan = planLabel ?? "";
        var limits = Limits(usage, texts, now);
        return new AccountRow(
            account.Id,
            texts.AccountName(account),
            string.Join(Separator, new[] { showAgent ? AgentKinds.DisplayName(account.Agent) : "", plan, machineName }
                .Where(p => p.Length > 0)),
            isDefault,
            !account.IsMain,
            limits,
            limits.Count > 0 ? null : account.Agent == AgentKind.Antigravity ? texts.NoAgyDataYet : texts.NoUsageYet,
            UpdatedText(usage, texts, now))
        {
            Agent = account.Agent,
            MachineId = account.MachineId,
            HasFolder = account.HasFolder,
            IsMaster = account.IsMaster,
            SharedMemory = account.SharedMemory,
            SharedToolkit = account.SharedToolkit,
            PlanName = plan,
            MachineName = machineName,
            MachineTip = machineName.Length > 0 ? Texts.Fill(texts.MachineTip, machineName) : ""
        };
    }

    /// <param name="showAgent">Whether to name the agent (more than one is installed).</param>
    /// <param name="pinned">Pinned to the top of Recent.</param>
    /// <param name="accounts">The subscriptions, so the tip can name a Codex or Antigravity session's.</param>
    /// <param name="places">A server's session: its server's name first, the local folder its copy is of.</param>
    public static RecentRow Recent(RecentSession recent, Texts texts, DateTimeOffset now, bool showAgent = false,
        bool pinned = false,
        AccountsState? accounts = null, RecentPlaces? places = null)
    {
        var parts = new List<string>();
        var machineName = places?.MachineName(recent.MachineId) ?? "";
        var mapping = places?.MappingOf(recent);
        if (machineName.Length > 0) parts.Add(machineName);
        if (showAgent) parts.Add(AgentKinds.DisplayName(recent.Agent));

        parts.Add(mapping is null ? recent.FolderName : ActiveSession.FolderNameOf(mapping.LocalFolder));
        parts.Add(string.Format(texts.Ago, Formatting.Duration(now - recent.LastActivity, texts.Language)));
        return new RecentRow(recent.SessionId, recent.Title, string.Join(Separator, parts), recent.Cwd)
        {
            Agent = recent.Agent,
            MachineId = recent.MachineId,
            LocalFolder = mapping?.LocalFolder,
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