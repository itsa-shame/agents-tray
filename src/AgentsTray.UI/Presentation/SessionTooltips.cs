using System.Globalization;
using AgentsTray.Core.Services.Sessions.Models;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.UI.Text;

namespace AgentsTray.UI.Presentation;

/// <summary>A labelled line of a session's tooltip ("Model", "Started").</summary>
public sealed record TipFact(string Label, string Value);

/// <summary>
///     A session row's tooltip, in sections: the full title; agent · subscription (· state); the context (bar,
///     percentage and tokens, or that there is no data); the prompts (finished sessions); labelled facts (model, when
///     it started or was last active); the folder. The view gives it a fixed width and cuts what does not fit.
/// </summary>
public sealed record SessionTip(
    string Title,
    string Subtitle,
    string ContextLabel,
    bool HasContext,
    double ContextPercent,
    string ContextText,
    bool ContextWarn,
    string PromptsLabel,
    ValueList<string> Prompts,
    ValueList<TipFact> Facts,
    string Folder)
{
    public static readonly SessionTip Empty = new("", "", "", false, 0, "", false, "", ValueList<string>.Empty,
        ValueList<TipFact>.Empty, "");

    public bool HasPrompts => Prompts.Count > 0;
}

/// <summary>Builds the tooltips of session rows: a running session's and a finished one's (<see cref="SessionTip" />).</summary>
public static class SessionTooltips
{
    /// <summary>A prompt longer than this is cut before the view's own line limit.</summary>
    public const int MaxPromptLength = 300;

    private const string Separator = " · ";

    public static SessionTip Active(ActiveSession session, Texts texts, AccountsState accounts, DateTimeOffset now,
        TimeZoneInfo? zone = null)
    {
        var who = Who(session.Agent, session.AccountId, accounts, texts);
        who.Add(session.Status switch
        {
            SessionStatus.Busy => texts.Working,
            SessionStatus.Waiting => texts.Waiting,
            SessionStatus.Unknown when session.Agent != AgentKind.Claude => texts.Running,
            _ => texts.Idle
        });
        return Tip(texts, session.Title, who, session.ContextPercent, session.UsedTokens, session.WindowTokens, [],
            Facts(session.Model, (texts.TooltipStarted, When(session.StartedAt, texts, now, zone)), texts),
            session.Cwd);
    }

    public static SessionTip Recent(RecentSession session, Texts texts, DateTimeOffset now,
        AccountsState? accounts = null, TimeZoneInfo? zone = null)
    {
        var prompts = session.PromptText.Split('\n').Select(Cut).Where(prompt => prompt.Length > 0).ToList();
        return Tip(texts, session.Title, Who(session.Agent, session.AccountId, accounts, texts), session.ContextPercent,
            session.UsedTokens,
            session.WindowTokens, prompts,
            Facts(session.Model, (texts.TooltipLastActive, When(session.LastActivity, texts, now, zone)), texts),
            session.Cwd);
    }

    private static SessionTip Tip(Texts texts, string title, List<string> who, int? percent, long? used, long? window,
        List<string> prompts,
        List<TipFact> facts, string folder)
    {
        var tokens = used is { } u && window is { } w
            ? string.Format(texts.TokensOf, Formatting.Tokens(u), Formatting.Tokens(w))
            : "";
        var context = percent is { } p
            ? string.Join(Separator, new[] { Formatting.Percent(p), tokens }.Where(part => part.Length > 0))
            : texts.NoContext;
        return new SessionTip(title, string.Join(Separator, who), texts.TooltipContext, percent is not null,
            Math.Clamp(percent ?? 0, 0, 100), context,
            percent >= CardRows.ContextWarnPercent, texts.TooltipPrompts, new ValueList<string>(prompts),
            new ValueList<TipFact>(facts), folder);
    }

    /// <summary>The agent, and the subscription's name when the agent has subscriptions and the session's is known.</summary>
    private static List<string> Who(AgentKind agent, string? accountId, AccountsState? accounts, Texts texts)
    {
        var who = new List<string> { AgentKinds.DisplayName(agent) };
        if (AgentKinds.HasSubscriptions(agent) && accountId is not null && accounts?.Find(accountId) is { } account &&
            account.Agent == agent) who.Add(texts.AccountName(account));

        return who;
    }

    private static List<TipFact> Facts(string? model, (string Label, string Value) time, Texts texts)
    {
        return
        [
            .. string.IsNullOrWhiteSpace(model) ? Array.Empty<TipFact>() : [new TipFact(texts.TooltipModel, model)],
            new TipFact(time.Label, time.Value)
        ];
    }

    /// <summary>"2026-11-28 14:50 · 10m ago", in the local time zone (or the given one).</summary>
    private static string When(DateTimeOffset time, Texts texts, DateTimeOffset now, TimeZoneInfo? zone)
    {
        var local = TimeZoneInfo.ConvertTime(time, zone ?? TimeZoneInfo.Local);
        var ago = string.Format(texts.Ago, Formatting.Duration(now - time, texts.Language));
        return local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + Separator + ago;
    }

    private static string Cut(string prompt)
    {
        var line = string.Join(' ', prompt.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return line.Length > MaxPromptLength ? line[..MaxPromptLength] + "…" : line;
    }
}