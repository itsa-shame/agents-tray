using AgentsToolkit.Core.Services.Sessions.Codex;
using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

/// <summary>Codex's free plan meters one 30-day window; Antigravity reports long plan tier names.</summary>
public class MonthlyLimitTests
{
    private const string FreePlanLine =
        """{"timestamp":"2026-11-22T13:56:10Z","type":"event_msg","payload":{"type":"token_count","info":null,"rate_limits":{"limit_id":"codex","primary":{"used_percent":7.0,"window_minutes":43200,"resets_at":1797947767},"secondary":null,"plan_type":"free"}}}""";

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    [Fact]
    public void A_thirty_day_window_is_monthly_not_weekly()
    {
        var limits = CodexRolloutReader.FromLines([FreePlanLine]).RateLimits!;

        Assert.Null(limits.FiveHour);
        Assert.Null(limits.Weekly);
        Assert.Equal(43200, limits.Monthly!.WindowMinutes);
        Assert.Equal(7, limits.Monthly.UsedPercent);
    }

    [Fact]
    public void The_monthly_window_reads_as_monthly_and_fills_the_inner_ring()
    {
        var limits = CodexRolloutReader.FromLines([FreePlanLine]).RateLimits!;
        var usage = UsageAggregator.Codex("codex", limits, Now)!;

        var row = CardRows.Account(Account.CodexMain(Now), usage.Plan, usage, false, En, Now);
        var ru = CardRows.Account(Account.CodexMain(Now), usage.Plan, usage, false, Ru, Now);

        Assert.Equal([LimitWindow.Monthly], usage.Windows.Select(w => w.Window));
        Assert.Equal("Free", usage.Plan);
        Assert.Equal("Monthly", Assert.Single(row.Limits).Label);
        Assert.Equal("Месяц", Assert.Single(ru.Limits).Label);
        Assert.Null(row.FiveHourRing);
        Assert.Equal(LimitWindow.Monthly, row.LongRing!.Window);
        Assert.Equal("Main · Free\nMonthly 7%", row.Tooltip);
    }

    [Fact]
    public void The_weekly_window_wins_the_inner_ring_over_a_monthly_one()
    {
        var usage = new AccountUsage("x",
        [
            new UsageWindow(LimitWindow.Weekly, null, new WindowState(20, Now.AddDays(3), false)),
            new UsageWindow(LimitWindow.Monthly, null, new WindowState(90, Now.AddDays(20), false))
        ], Now);

        var row = CardRows.Account(Account.CodexMain(Now), usage.Plan, usage, false, En, Now);

        Assert.Equal(LimitWindow.Weekly, row.LongRing!.Window);
    }

    [Theory]
    [InlineData("Antigravity Starter Quota", "Starter")]
    [InlineData("Pro", "Pro")]
    [InlineData("Google AI Ultra", "Google AI Ultra")]
    [InlineData("Antigravity Quota", "Antigravity Quota")]
    public void Antigravity_plan_names_drop_the_product_and_quota_words(string tier, string expected)
    {
        var record = new AgyStatusRecord("c1", "c1", "Title", @"D:\Projects\site", SessionStatus.Idle, null, null, null,
            null,
            [new AgyQuotaBucket("gemini-weekly", 0.9, Now.AddDays(4), false)], tier, 1, null, null, Now);

        Assert.Equal(expected, UsageAggregator.Antigravity("antigravity", record, Now)!.Plan);
    }
}