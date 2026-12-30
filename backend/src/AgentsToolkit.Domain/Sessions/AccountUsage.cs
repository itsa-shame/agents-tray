namespace AgentsToolkit.Domain.Sessions;

/// <summary>
///     The known limits of a subscription or agent login, newest values first observed at
///     <paramref name="ObservedAt" />.
/// </summary>
/// <param name="Plan">The plan the source reported (Codex, Antigravity); Claude's comes from its credentials.</param>
public sealed record AccountUsage(
    string AccountId,
    IReadOnlyList<UsageWindow> Windows,
    DateTimeOffset ObservedAt,
    string? Plan = null)
{
    /// <summary>The machine of the subscription; null = this computer.</summary>
    public string? MachineId { get; init; }

    public WindowState? FiveHour => Find(LimitWindow.FiveHour);

    public WindowState? SevenDay => Find(LimitWindow.Weekly);

    /// <summary>A subscription with one 5-hour and one weekly window (Claude's limits).</summary>
    public static AccountUsage Of(string accountId, WindowState? fiveHour, WindowState? sevenDay,
        DateTimeOffset observedAt)
    {
        return new AccountUsage(accountId, Pair(null, fiveHour, sevenDay), observedAt);
    }

    public static IReadOnlyList<UsageWindow> Pair(string? group, WindowState? fiveHour, WindowState? weekly)
    {
        var windows = new List<UsageWindow>();
        if (fiveHour is not null) windows.Add(new UsageWindow(LimitWindow.FiveHour, group, fiveHour));

        if (weekly is not null) windows.Add(new UsageWindow(LimitWindow.Weekly, group, weekly));

        return windows;
    }

    private WindowState? Find(LimitWindow window)
    {
        return Windows.FirstOrDefault(w => w.Window == window && w.Group is null)?.State;
    }
}