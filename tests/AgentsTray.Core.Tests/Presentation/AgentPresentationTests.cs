using System.Text.Json.Nodes;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Sessions.Antigravity;
using AgentsTray.Core.Sessions.Codex;
using AgentsTray.Core.Settings;
using AgentsTray.Core.Text;
using AgentsTray.Core.Usage;

namespace AgentsTray.Core.Tests.Presentation;

public class AgentPresentationTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly Texts Ru = Texts.For(Language.Ru);

    private static AgyStatusRecord Agy(params AgyQuotaBucket[] quota) =>
        new("c1", "c1", "Title", @"D:\Projects\site", SessionStatus.Idle, null, null, null, null, quota, "Pro", 1, null, null, Now.AddMinutes(-2));

    [Fact]
    public void Codex_limits_become_five_hour_and_weekly_windows_with_the_plan()
    {
        var limits = new CodexRateLimits(new CodexRateWindow(41, 300, Now.AddHours(3)), new CodexRateWindow(104, 10080, Now.AddDays(5)), "plus", Now.AddMinutes(-4));

        var usage = UsageAggregator.Codex("codex", limits, Now)!;

        Assert.Equal(41, usage.FiveHour!.Percent);
        Assert.Equal(104, usage.SevenDay!.Percent);
        Assert.Equal("Plus", usage.Plan);
        Assert.Equal(Now.AddMinutes(-4), usage.ObservedAt);
        Assert.Null(UsageAggregator.Codex("codex", null, Now));
        Assert.True(UsageAggregator.Codex("codex", limits with { FiveHour = new CodexRateWindow(90, 300, Now.AddSeconds(-1)) }, Now)!.FiveHour!.IsReset);
    }

    [Fact]
    public void Antigravity_pools_become_grouped_windows_in_a_fixed_order()
    {
        var record = Agy(
            new AgyQuotaBucket("3p-weekly", 0.52, Now.AddDays(4), false),
            new AgyQuotaBucket("gemini-weekly", 0.7, Now.AddDays(4), false),
            new AgyQuotaBucket("gemini-5h", 0.88, Now.AddHours(1), false),
            new AgyQuotaBucket("3p-5h", 0.36, null, true),
            new AgyQuotaBucket("gemini-argon-wtu-weekly", 0.1, null, false));

        var usage = UsageAggregator.Antigravity("antigravity", record, Now)!;

        Assert.Equal(
            [("Gemini", LimitWindow.FiveHour), ("Gemini", LimitWindow.Weekly), ("Claude & GPT", LimitWindow.Weekly)],
            usage.Windows.Select(w => (w.Group!, w.Window)));
        Assert.Equal(12, usage.Windows[0].State.Percent, precision: 6);
        Assert.Equal(48, usage.Windows[2].State.Percent, precision: 6);
        Assert.Equal("Pro", usage.Plan);
        Assert.Null(usage.FiveHour);
        Assert.Null(UsageAggregator.Antigravity("antigravity", Agy(), Now));
    }

    [Fact]
    public void Model_pools_become_columns_side_by_side_and_one_pool_stays_one_column()
    {
        var usage = UsageAggregator.Antigravity("antigravity", Agy(
            new AgyQuotaBucket("gemini-5h", 0.88, Now.AddHours(1), false),
            new AgyQuotaBucket("gemini-weekly", 0.7, null, false),
            new AgyQuotaBucket("3p-5h", 0.04, Now.AddHours(2), false)), Now);

        var row = CardRows.Account(Account.AntigravityMain(Now), usage?.Plan, usage, isDefault: false, En, Now);
        var none = CardRows.Account(Account.CodexMain(Now), null, null, isDefault: false, En, Now);

        Assert.True(row.HasPools);
        Assert.Equal(["Gemini", "Claude & GPT"], row.LimitGroups.Select(group => group.Name));
        Assert.Equal([2, 1], row.LimitGroups.Select(group => group.Rows.Count));
        Assert.Equal([0, 1], row.LimitGroups.Select(group => group.Column));
        Assert.Equal(string.Format(En.ResetsIn, row.Limits[0].ResetShort), row.Limits[0].ResetText);
        Assert.Equal("", row.Limits[1].ResetShort);
        Assert.False(none.HasPools);
        Assert.Empty(none.LimitGroups);
    }

    [Fact]
    public void Agent_login_rows_show_grouped_limits_and_can_be_used_but_not_removed()
    {
        var usage = UsageAggregator.Antigravity("antigravity", Agy(
            new AgyQuotaBucket("gemini-5h", 0.88, Now.AddHours(1), false),
            new AgyQuotaBucket("gemini-weekly", 0.7, null, false),
            new AgyQuotaBucket("3p-5h", 0.04, Now.AddHours(2), false)), Now);

        var row = CardRows.Account(Account.AntigravityMain(Now), usage?.Plan, usage, isDefault: false, En, Now);

        Assert.Equal("antigravity", row.Id);
        Assert.Equal(AgentKind.Antigravity, row.Agent);
        Assert.Equal("Main", row.Name);
        Assert.Equal("Pro", row.Plan);
        Assert.False(row.IsDefault);
        Assert.False(row.CanRemove);
        Assert.Equal([true, false, true], row.Limits.Select(l => l.ShowGroup));
        Assert.Equal(["Gemini", "Gemini", "Claude & GPT"], row.Limits.Select(l => l.Group));
        Assert.Equal("", row.Limits[1].ResetText);
        Assert.Equal(LimitLevel.Critical, row.Limits[2].Level);
        Assert.Equal("updated 2m ago", row.UpdatedText);
        Assert.Equal(row, CardRows.Account(Account.AntigravityMain(Now), usage?.Plan, usage, isDefault: false, En, Now));
        Assert.True(CardRows.Account(Account.CodexMain(Now), null, null, isDefault: true, En, Now).IsDefault);
    }

    [Fact]
    public void Rings_take_the_busiest_window_of_each_length_across_pools()
    {
        var usage = UsageAggregator.Antigravity("antigravity", Agy(
            new AgyQuotaBucket("gemini-5h", 0.88, Now.AddHours(1), false),
            new AgyQuotaBucket("gemini-weekly", 0.7, null, false),
            new AgyQuotaBucket("3p-5h", 0.04, Now.AddHours(2), false)), Now);

        var row = CardRows.Account(Account.AntigravityMain(Now), usage?.Plan, usage, isDefault: false, En, Now);

        Assert.Equal(96, row.FiveHourRing!.Percent, precision: 6);
        Assert.Equal("Claude & GPT", row.FiveHourRing.Group);
        Assert.Equal(30, row.LongRing!.Percent, precision: 6);
        Assert.Equal("Main · Pro\n5-hour 96% (Claude & GPT) · Weekly 30% (Gemini)", row.Tooltip);
    }

    [Fact]
    public void Agent_logins_without_data_say_where_it_comes_from()
    {
        Assert.Equal(En.NoAgyDataYet, CardRows.Account(Account.AntigravityMain(Now), null, null, isDefault: false, En, Now).NoDataText);
        Assert.Equal(Ru.NoUsageYet, CardRows.Account(Account.CodexMain(Now), null, null, isDefault: false, Ru, Now).NoDataText);
        Assert.Equal("Основная", CardRows.Account(Account.CodexMain(Now), null, null, isDefault: false, Ru, Now).Name);
    }

    [Fact]
    public void Claude_rows_name_the_agent_only_when_others_are_listed()
    {
        Assert.Equal("Claude · Max 5x", CardRows.Account(Account.Main(Now), "Max 5x", null, true, En, Now, showAgent: true).Plan);
        Assert.Equal("Claude · token", CardRows.Account(new Account("work", "Work", false, "c", Now), null, null, false, En, Now, showAgent: true).Plan);
        Assert.Equal("Max 5x", CardRows.Account(Account.Main(Now), "Max 5x", null, true, En, Now).Plan);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Session_rows_name_the_agent_and_a_pending_approval()
    {
        var accounts = new AccountsState([Account.Main(Now), new Account("work", "Work", false, "c", Now)], "main");
        var session = new ActiveSession(7, "c1", "Sketch screens", SessionStatus.Waiting, @"D:\Projects\mobile", "antigravity", 9, 94_000, 1_048_576,
            null, Now, null) { Agent = AgentKind.Antigravity };

        var row = CardRows.Session(session, En, accounts, showAgent: true);
        var unknown = CardRows.Session(session with { Status = SessionStatus.Unknown, UsedTokens = null }, Ru, accounts, showAgent: true);

        Assert.Equal("Antigravity · 94k of 1M · needs approval · mobile", row.Details);
        Assert.True(row.Waiting);
        Assert.False(row.Working);
        Assert.Equal(AgentKind.Antigravity, row.Agent);
        Assert.Equal("Antigravity · данных о контексте пока нет · запущена · mobile", unknown.Details);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Recent_rows_carry_the_agent_for_resume()
    {
        var recent = new RecentSession("t1", "Port importer", @"D:\Projects\importer", Now.AddHours(-2)) { Agent = AgentKind.Codex };

        var row = CardRows.Recent(recent, En, Now, showAgent: true);

        Assert.Equal("Codex · importer · 2h ago", row.Details);
        Assert.Equal(AgentKind.Codex, row.Agent);
    }

    [Fact]
    public void The_default_agent_is_saved_and_a_bad_value_falls_back()
    {
        using var dir = new TempDir();
        var store = new AppConfigStore(dir.Combine("config.json"));
        var defaults = AppConfig.Defaults(dir.Path);

        store.Save(defaults with { DefaultAgent = AgentKind.Codex });
        var loaded = store.Load(defaults);
        File.WriteAllText(dir.Combine("config.json"), """{"defaultAgent":"gemini"}""");

        Assert.Equal(AgentKind.Codex, loaded.DefaultAgent);
        Assert.Equal(AgentKind.Claude, store.Load(defaults).DefaultAgent);
    }

    [Fact]
    public void Antigravity_status_line_keeps_the_built_in_one_and_refuses_a_foreign_command()
    {
        const string command = @"C:\Users\user\AppData\Local\Programs\AgentsTray\agents-tray-cli.exe statusline --agent antigravity";

        var (json, outcome) = AgySettingsEditor.WithStatusLine("""{"model":"x"}""", command);
        var (_, conflict) = AgySettingsEditor.WithStatusLine("""{"statusLine":{"command":"~/my-line.sh"}}""", command);
        var (_, again) = AgySettingsEditor.WithStatusLine(json, command);
        var (removed, wasRemoved) = AgySettingsEditor.WithoutStatusLine(json, command);

        Assert.Equal(StatusLineOutcome.Added, outcome);
        var block = JsonNode.Parse(json)!["statusLine"]!;
        Assert.Equal(command, (string?)block["command"]);
        Assert.True((bool)block["stack_with_default"]!);
        Assert.Equal(StatusLineOutcome.Conflict, conflict);
        Assert.Equal(StatusLineOutcome.AlreadySet, again);
        Assert.True(wasRemoved);
        Assert.Null(JsonNode.Parse(removed)!["statusLine"]);
        Assert.Throws<FormatException>(() => AgySettingsEditor.WithStatusLine("// comment\n{", command));
    }

    [Fact]
    public void Antigravity_status_line_commands_follow_cmd_and_sh_quoting()
    {
        Assert.Equal(@"C:\Apps\agents-tray-cli.exe statusline --agent antigravity",
            AgySettingsEditor.CommandFor(HostOs.Windows, @"C:\Apps\agents-tray-cli.exe"));
        Assert.Equal(@"""C:\Users\Jo Do\agents-tray-cli.exe"" statusline --agent antigravity",
            AgySettingsEditor.CommandFor(HostOs.Windows, @"C:\Users\Jo Do\agents-tray-cli.exe"));
        Assert.Equal("'/home/user/.local/lib/agents-tray/current/agents-tray-cli' statusline --agent antigravity",
            AgySettingsEditor.CommandFor(HostOs.Linux, "/home/user/.local/lib/agents-tray/current/agents-tray-cli"));
    }

    [Fact]
    public void Value_lists_compare_by_their_items()
    {
        Assert.Equal(new ValueList<int>([1, 2]), new ValueList<int>([1, 2]));
        Assert.Equal(new ValueList<int>([1, 2]).GetHashCode(), new ValueList<int>([1, 2]).GetHashCode());
        Assert.NotEqual(new ValueList<int>([1, 2]), new ValueList<int>([2, 1]));
        Assert.Empty(ValueList<int>.Empty);
    }
}
