using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Usage;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Components.Card.Helpers;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Card;

public class CardRowsTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    private static ActiveSession Session(int? percent = 41, long? used = 412_000,
        SessionStatus status = SessionStatus.Busy, string account = "main")
    {
        return new ActiveSession(4242, "abc", "Fixing tests", status, @"D:\Projects\site", account, percent, used,
            used is null ? null : 1_000_000, "claude-opus-5-5", Now, 777);
    }

    private static AccountsState TwoAccounts()
    {
        return new AccountsState(
            [Account.Main(Now), new Account("work", "Work", false, Now)], "work");
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Session_rows_describe_context_state_and_folder()
    {
        var row = CardRows.Session(Session(), En, AccountsState.Initial(Now));

        Assert.Equal("Fixing tests", row.Title);
        Assert.Equal("412k of 1M · working · site", row.Details);
        Assert.Equal("41%", row.PercentText);
        Assert.Equal(41, row.Percent);
        Assert.True(row.HasPercent);
        Assert.False(row.Warn);
        Assert.True(row.Working);
        Assert.Equal(777, row.ProcStart);
        Assert.Equal(Now, row.StartedAt);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Session_rows_name_the_subscription_when_there_are_several_and_warn_when_full()
    {
        var row = CardRows.Session(Session(85, account: "work", status: SessionStatus.Idle), Ru, TwoAccounts());

        Assert.Equal("412k из 1M · ждёт · site · Work", row.Details);
        Assert.True(row.Warn);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void A_server_s_session_names_the_server_s_subscription_not_this_computer_s_of_the_same_id()
    {
        var accounts = TwoAccounts().WithServer("build", [new Account("work", "Office", false, Now)]);

        var local = CardRows.Session(Session(85, account: "work"), En, accounts);
        var remote = CardRows.Session(Session(85, account: "work") with { MachineId = "build" }, En, accounts);

        Assert.EndsWith("· Work", local.Details, StringComparison.Ordinal);
        Assert.EndsWith("· Office", remote.Details, StringComparison.Ordinal);
        Assert.True(local.IsLocal);
        Assert.False(remote.IsLocal);
    }

    [Fact]
    public void A_server_s_session_no_terminal_here_shows_is_marked_detached_after_its_folder()
    {
        var server = Session() with { MachineId = "build", Launch = "0123456789abcdef0123456789abcdef" };

        var detached = CardRows.Session(server with { Detached = true }, En, AccountsState.Initial(Now));
        var russian = CardRows.Session(server with { Detached = true }, Ru, AccountsState.Initial(Now));
        var attached = CardRows.Session(server, En, AccountsState.Initial(Now));

        Assert.True(detached.Detached);
        Assert.EndsWith("· site · detached", detached.Details, StringComparison.Ordinal);
        Assert.EndsWith("· отключена", russian.Details, StringComparison.Ordinal);
        Assert.False(attached.Detached);
        Assert.DoesNotContain("detached", attached.Details, StringComparison.Ordinal);
    }

    [Fact]
    public void A_run_without_a_terminal_says_so_last_and_offers_no_window()
    {
        var run = CardRows.Session(Session() with { Headless = true }, En, AccountsState.Initial(Now));
        var russian = CardRows.Session(Session() with { Headless = true }, Ru, AccountsState.Initial(Now));

        Assert.EndsWith("· site · no terminal", run.Details, StringComparison.Ordinal);
        Assert.EndsWith("· без терминала", russian.Details, StringComparison.Ordinal);
        Assert.False(run.ShowFocus);
        Assert.False(run.ShowAttach);
        Assert.True(run.CanOpenFolder);
        Assert.True(CardRows.Session(Session(), En, AccountsState.Initial(Now)).ShowFocus);
    }

    [Fact]
    public void A_server_s_tile_is_keyed_by_its_machine_and_starts_on_it()
    {
        var local = CardRows.Account(Account.Main(Now), null, null, true, En, Now);
        var remote = CardRows.Account(Account.Main(Now) with { MachineId = "build" }, null, null, false, En, Now);

        Assert.Equal("main", local.Key);
        Assert.Equal("build/main", remote.Key);
        Assert.Equal("build", remote.NewAgentRequest(@"D:\Projects\site").MachineId);
        Assert.Null(local.NewAgentRequest(@"D:\Projects\site").MachineId);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Session_rows_without_context_data_say_so()
    {
        var row = CardRows.Session(Session(null, null), En, AccountsState.Initial(Now));

        Assert.Equal("no context data yet · working · site", row.Details);
        Assert.Equal("—", row.PercentText);
        Assert.False(row.HasPercent);
    }

    [Fact]
    public void Account_rows_show_the_plan_limits_and_reset_countdowns()
    {
        var usage = AccountUsage.Of("main",
            new WindowState(23.4, Now.AddHours(2).AddMinutes(14), false),
            new WindowState(96, Now.AddDays(3).AddHours(4), false),
            Now.AddMinutes(-3));

        var row = CardRows.Account(Account.Main(Now), "Max 5x", usage, true, En, Now);

        Assert.Equal("Main", row.Name);
        Assert.Equal("Max 5x", row.Plan);
        Assert.Equal("Max 5x", row.PlanName);
        Assert.Equal("Claude · Max 5x", CardRows.Account(Account.Main(Now), "Max 5x", usage, true, En, Now, true).Plan);
        Assert.Equal("Max 5x", CardRows.Account(Account.Main(Now), "Max 5x", usage, true, En, Now, true).PlanName);
        Assert.True(row.IsDefault);
        Assert.False(row.CanRemove);
        Assert.Equal("5-hour", row.FiveHour!.Label);
        Assert.Equal("23%", row.FiveHour.PercentText);
        Assert.Equal("resets in 2h 14m", row.FiveHour.ResetText);
        Assert.Equal(LimitLevel.Normal, row.FiveHour.Level);
        Assert.Equal(LimitLevel.Critical, row.Weekly!.Level);
        Assert.Equal("updated 3m ago", row.UpdatedText);
        Assert.Null(row.NoDataText);
    }

    [Fact]
    public void A_subscription_names_its_agent_and_its_tooltip_reads_both_rings()
    {
        var usage = AccountUsage.Of("main",
            new WindowState(23.4, Now.AddHours(2), false),
            new WindowState(61, Now.AddDays(3), false),
            Now);

        var row = CardRows.Account(Account.Main(Now), "Max 5x", usage, true, En, Now);
        var empty = CardRows.Account(new Account("work", "Work", false, Now), null, null, false, En, Now);

        Assert.Equal(AgentKind.Claude, row.Agent);
        Assert.Equal(23.4, row.FiveHourRing!.Percent, 6);
        Assert.Equal(61, row.LongRing!.Percent, 6);
        Assert.Equal("Main · Max 5x\n5-hour 23% · Weekly 61%", row.Tooltip);
        Assert.Null(empty.FiveHourRing);
        Assert.Null(empty.LongRing);
        Assert.Equal("Work", empty.Tooltip);
    }

    [Fact]
    public void New_agent_starts_the_selected_tiles_agent_on_its_subscription()
    {
        var work = CardRows.Account(new Account("work", "Work", false, Now), null, null, false, En, Now);
        var agy = CardRows.Account(Account.AntigravityMain(Now), null, null, false, En, Now);

        Assert.Equal(new LaunchRequest(@"D:\Projects", "work", null), work.NewAgentRequest(@"D:\Projects"));
        Assert.Equal(new LaunchRequest(@"D:\Projects", "antigravity", null, AgentKind.Antigravity),
            agy.NewAgentRequest(@"D:\Projects"));
        Assert.Equal("Claude · Work", work.LaunchName);
        Assert.Equal("Antigravity · Main", agy.LaunchName);
    }

    [Fact]
    public void A_subscription_without_data_explains_where_limits_come_from()
    {
        var row = CardRows.Account(new Account("work", "Work", false, Now), null, null, false, Ru, Now);

        Assert.Equal("", row.Plan);
        Assert.True(row.HasFolder);
        Assert.True(row.CanRemove);
        Assert.Null(row.FiveHour);
        Assert.Equal(Ru.NoUsageYet, row.NoDataText);
        Assert.Equal("", row.UpdatedText);
    }

    [Fact]
    public void A_reset_window_reads_as_reset_and_levels_follow_thresholds()
    {
        var usage = AccountUsage.Of("main", new WindowState(0, null, true), new WindowState(80, Now.AddDays(1), false),
            Now);

        var row = CardRows.Account(Account.Main(Now), null, usage, true, En, Now);

        Assert.Equal("reset", row.FiveHour!.ResetText);
        Assert.Equal(LimitLevel.Caution, row.Weekly!.Level);
        Assert.Equal("", row.Plan);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Recent_rows_show_folder_and_age()
    {
        var row = CardRows.Recent(new RecentSession("abc", "Release notes", @"D:\Projects\site", Now.AddHours(-2)), En,
            Now);

        Assert.Equal("Release notes", row.Title);
        Assert.Equal("site · 2h ago", row.Details);
        Assert.Equal(@"D:\Projects\site", row.Cwd);
    }

    [Fact]
    public void Codex_subscriptions_are_tiles_named_like_claude_ones_that_start_codex_on_their_folder()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        var limits =
            new CodexRateLimits(new CodexRateWindow(41, 300, Now.AddHours(3)), null, "pro", Now.AddMinutes(-1));
        var usage = UsageAggregator.Codex("work", limits, Now);

        var main = CardRows.Account(state.MainOf(AgentKind.Codex), null, null, true, En, Now, true);
        var work = CardRows.Account(state.Find("work")!, usage?.Plan, usage, false, En, Now, true);

        Assert.Equal((AgentKind.Codex, "Main", "Codex", ""), (main.Agent, main.Name, main.Plan, main.PlanName));
        Assert.Equal(("Work", "Codex · Pro", "Pro"), (work.Name, work.Plan, work.PlanName));
        Assert.False(main.CanRemove);
        Assert.True(work.CanRemove);
        Assert.True(main.IsDefault);
        Assert.Equal("Codex · Work", work.LaunchName);
        Assert.Equal(new LaunchRequest(@"D:\Projects", "work", null, AgentKind.Codex),
            work.NewAgentRequest(@"D:\Projects"));
        Assert.Equal(41, work.FiveHour!.Percent);
        Assert.Equal(En.NoUsageYet, main.NoDataText);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Codex_session_rows_name_the_subscription_only_when_codex_has_several()
    {
        var withWork = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        var session = Session(account: "work") with { Agent = AgentKind.Codex };

        Assert.Equal("412k of 1M · working · site · Work", CardRows.Session(session, En, withWork).Details);
        Assert.Equal("412k of 1M · working · site",
            CardRows.Session(session with { AccountId = "codex" }, En, AccountsState.Initial(Now)).Details);
        Assert.Equal("412k of 1M · working · site", CardRows.Session(Session(account: "main"), En, withWork).Details);
        Assert.Equal("412k of 1M · working · site",
            CardRows.Session(session with { AccountId = "" }, En, withWork).Details);
    }

    [Fact]
    public void Rows_keep_their_machine_and_send_it_back()
    {
        var session = CardRows.Session(Session() with { MachineId = "build-server" }, En, AccountsState.Initial(Now));
        var local = CardRows.Session(Session(), En, AccountsState.Initial(Now));
        var tile = CardRows.Account(Account.Main(Now) with { MachineId = "build-server" }, null, null, false, En, Now);
        var recent = CardRows.Recent(
            new RecentSession("abc", "Release notes", "/home/user/site", Now.AddHours(-2)) { MachineId = "build-server" },
            En, Now);

        Assert.Equal("build-server", session.MachineId);
        Assert.Null(local.MachineId);
        Assert.Equal("build-server", tile.NewAgentRequest("/home/user").MachineId);
        Assert.Equal("build-server", recent.ToSession().MachineId);
    }

    [Fact]
    public void Recent_codex_rows_keep_the_subscription_to_resume_on()
    {
        var recent = new RecentSession("t1", "Port importer", "/home/user/importer", Now.AddHours(-2))
            { Agent = AgentKind.Codex, AccountId = "work" };

        Assert.Equal("work", CardRows.Recent(recent, En, Now).AccountId);
    }

    [Fact]
    public void Limit_and_account_rows_answer_what_the_card_shows()
    {
        var caution = new LimitRow("5-hour", 82, "82%", "", LimitLevel.Caution);
        var critical = caution with { Level = LimitLevel.Critical };
        var account = new AccountRow("main", "Main", "", true, false, new ValueList<LimitRow>([caution]), null, "");

        Assert.True(caution.IsCaution);
        Assert.False(caution.IsCritical);
        Assert.True(critical.IsCritical);
        Assert.Same(caution, account.FiveHour);
        Assert.Null(account.Weekly);
        Assert.False(account.HasNoData);
        Assert.False(account.HasUpdated);
        Assert.False(account.HasPlan);
    }
}