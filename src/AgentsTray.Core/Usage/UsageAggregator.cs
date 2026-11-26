using AgentsTray.Core.Sessions.Antigravity;
using AgentsTray.Core.Sessions.Codex;

namespace AgentsTray.Core.Usage;

/// <summary>A rate-limit window as the card shows it; a window past its reset time reads as reset.</summary>
public sealed record WindowState(double Percent, DateTimeOffset? ResetsAt, bool IsReset);

public enum LimitWindow
{
    FiveHour,
    Weekly,

    /// <summary>A 30-day window (Codex's free plan meters only this one).</summary>
    Monthly,
}

/// <summary>One limit of a subscription; <paramref name="Group"/> names a model pool (Antigravity), null otherwise.</summary>
public sealed record UsageWindow(LimitWindow Window, string? Group, WindowState State);

/// <summary>The known limits of a subscription or agent login, newest values first observed at <paramref name="ObservedAt"/>.</summary>
/// <param name="Plan">The plan the source reported (Codex, Antigravity); Claude's comes from its credentials.</param>
public sealed record AccountUsage(string AccountId, IReadOnlyList<UsageWindow> Windows, DateTimeOffset ObservedAt, string? Plan = null)
{
    public AccountUsage(string accountId, WindowState? fiveHour, WindowState? sevenDay, DateTimeOffset observedAt)
        : this(accountId, Pair(null, fiveHour, sevenDay), observedAt)
    {
    }

    public WindowState? FiveHour => Find(LimitWindow.FiveHour);

    public WindowState? SevenDay => Find(LimitWindow.Weekly);

    internal static IReadOnlyList<UsageWindow> Pair(string? group, WindowState? fiveHour, WindowState? weekly)
    {
        var windows = new List<UsageWindow>();
        if (fiveHour is not null)
        {
            windows.Add(new UsageWindow(LimitWindow.FiveHour, group, fiveHour));
        }

        if (weekly is not null)
        {
            windows.Add(new UsageWindow(LimitWindow.Weekly, group, weekly));
        }

        return windows;
    }

    private WindowState? Find(LimitWindow window) => Windows.FirstOrDefault(w => w.Window == window && w.Group is null)?.State;
}

public static class UsageAggregator
{
    /// <summary>Antigravity's model pools, in the order the card shows them: bucket-id prefix → name.</summary>
    private static readonly (string Prefix, string Name)[] AgyGroups = [("gemini", "Gemini"), ("3p", "Claude & GPT")];

    /// <summary>The newest known value of each window, per subscription.</summary>
    public static IReadOnlyDictionary<string, AccountUsage> Latest(IEnumerable<StatusRecord> records, DateTimeOffset now)
    {
        var result = new Dictionary<string, AccountUsage>();
        foreach (var group in records.GroupBy(record => record.AccountId))
        {
            var fiveHour = group.Where(r => r.FiveHour is not null).MaxBy(r => r.ObservedAt);
            var sevenDay = group.Where(r => r.SevenDay is not null).MaxBy(r => r.ObservedAt);
            if (fiveHour is null && sevenDay is null)
            {
                continue;
            }

            var observed = new[] { fiveHour?.ObservedAt, sevenDay?.ObservedAt }.Max()!.Value;
            result[group.Key] = new AccountUsage(
                group.Key,
                fiveHour is null ? null : State(fiveHour.FiveHour!.UsedPercentage, fiveHour.FiveHour.ResetsAt, now),
                sevenDay is null ? null : State(sevenDay.SevenDay!.UsedPercentage, sevenDay.SevenDay.ResetsAt, now),
                observed);
        }

        return result;
    }

    /// <summary>Codex's 5-hour and weekly windows from its newest rollout.</summary>
    public static AccountUsage? Codex(string accountId, CodexRateLimits? limits, DateTimeOffset now)
    {
        if (limits is null)
        {
            return null;
        }

        var windows = AccountUsage.Pair(
            null,
            limits.FiveHour is { } five ? State(five.UsedPercent, five.ResetsAt, now) : null,
            limits.Weekly is { } week ? State(week.UsedPercent, week.ResetsAt, now) : null).ToList();
        if (limits.Monthly is { } month)
        {
            windows.Add(new UsageWindow(LimitWindow.Monthly, null, State(month.UsedPercent, month.ResetsAt, now)));
        }

        return windows.Count == 0 ? null : new AccountUsage(accountId, windows, limits.ObservedAt, PlanName(limits.PlanType));
    }

    /// <summary>
    /// Antigravity's pools (Gemini models; Claude and GPT models), each with a 5-hour and a weekly
    /// bucket (<c>gemini-5h</c>, <c>gemini-weekly</c>, <c>3p-5h</c>, <c>3p-weekly</c>). Model-specific
    /// buckets are left out to keep the card short.
    /// </summary>
    public static AccountUsage? Antigravity(string accountId, AgyStatusRecord? record, DateTimeOffset now)
    {
        if (record is null)
        {
            return null;
        }

        var windows = new List<UsageWindow>();
        foreach (var (prefix, name) in AgyGroups)
        {
            foreach (var (suffix, window) in new[] { ("5h", LimitWindow.FiveHour), ("weekly", LimitWindow.Weekly) })
            {
                var bucket = record.Quota.FirstOrDefault(b => !b.Disabled && b.Id == $"{prefix}-{suffix}");
                if (bucket is not null)
                {
                    windows.Add(new UsageWindow(window, name, State((1 - bucket.RemainingFraction) * 100, bucket.ResetsAt, now)));
                }
            }
        }

        return windows.Count == 0 ? null : new AccountUsage(accountId, windows, record.ObservedAt, AgyPlanName(record.PlanTier));
    }

    internal static WindowState State(double usedPercent, DateTimeOffset? resetsAt, DateTimeOffset now) =>
        resetsAt is { } reset && reset <= now
            ? new WindowState(0, null, IsReset: true)
            : new WindowState(Math.Max(0, usedPercent), resetsAt, IsReset: false);

    /// <summary>"plus" → "Plus", "pro" → "Pro".</summary>
    /// <summary>
    /// Antigravity's tier without the product and "Quota" words ("Antigravity Starter Quota" is
    /// "Starter"); a name that would be left empty stays as it is.
    /// </summary>
    internal static string? AgyPlanName(string? tier)
    {
        if (string.IsNullOrWhiteSpace(tier))
        {
            return null;
        }

        var words = tier.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .SkipWhile(word => word.Equals("Antigravity", StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (words.Count > 0 && words[^1].Equals("Quota", StringComparison.OrdinalIgnoreCase))
        {
            words.RemoveAt(words.Count - 1);
        }

        return words.Count > 0 ? string.Join(' ', words) : tier.Trim();
    }

    internal static string? PlanName(string? plan) =>
        string.IsNullOrWhiteSpace(plan) ? null : char.ToUpperInvariant(plan[0]) + plan[1..].ToLowerInvariant();
}
