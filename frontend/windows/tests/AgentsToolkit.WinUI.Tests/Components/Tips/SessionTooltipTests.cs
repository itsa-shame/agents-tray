using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Tips.Helpers;
using AgentsToolkit.WinUI.Components.Tips.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Tips;

public class SessionTooltipTests
{
    private const string Site = @"D:\Projects\site";
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly DateTimeOffset Now = new(2026, 11, 28, 15, 0, 0, TimeSpan.Zero);

    private static ActiveSession Active(int? percent, long? used = 412_000, long? window = 1_000_000)
    {
        return new ActiveSession(41, "11111111-2222-4333-8444-555555555555", "Add dark mode to the settings page",
            SessionStatus.Busy,
            Site, "main",
            percent, used, window, "claude-opus-5-5", Now.AddMinutes(-10), null);
    }

    [Fact]
    public void A_running_session_tells_its_title_who_context_model_start_and_folder()
    {
        var tip = SessionTooltips.Active(Active(85), En, AccountsState.Initial(Now), Now, TimeZoneInfo.Utc);

        Assert.Equal("Add dark mode to the settings page", tip.Title);
        Assert.Equal("Claude · Main · working", tip.Subtitle);
        Assert.True(tip.HasContext);
        Assert.Equal(85, tip.ContextPercent);
        Assert.Equal("85% · 412k of 1M", tip.ContextText);
        Assert.True(tip.ContextWarn);
        Assert.False(tip.HasPrompts);
        Assert.Equal([new TipFact("Model", "claude-opus-5-5"), new TipFact("Started", "2026-11-28 14:50 · 10m ago")],
            tip.Facts);
        Assert.Equal(Site, tip.Folder);
    }

    [Fact]
    public void A_session_without_context_data_says_so()
    {
        var tip = SessionTooltips.Active(Active(null, null, null), En, AccountsState.Initial(Now), Now,
            TimeZoneInfo.Utc);

        Assert.False(tip.HasContext);
        Assert.Equal("no context data yet", tip.ContextText);
        Assert.False(tip.ContextWarn);
    }

    [Fact]
    public void A_finished_session_tells_its_title_prompts_context_last_activity_and_folder()
    {
        var recent = new RecentSession("abc", "Release notes", Site, Now.AddHours(-2))
        {
            Agent = AgentKind.Codex,
            AccountId = "codex",
            PromptText = "Summarise the merged\n\npull requests\nAdd the date",
            ContextPercent = 23,
            UsedTokens = 59_000,
            WindowTokens = 258_400,
            Model = "gpt-5.5-codex"
        };

        var tip = SessionTooltips.Recent(recent, En, Now, AccountsState.Initial(Now), TimeZoneInfo.Utc);

        Assert.Equal("Release notes", tip.Title);
        Assert.Equal("Codex · Main", tip.Subtitle);
        Assert.Equal(["Summarise the merged", "pull requests", "Add the date"], tip.Prompts);
        Assert.Equal("23% · 59k of 258k", tip.ContextText);
        Assert.Equal([new TipFact("Model", "gpt-5.5-codex"), new TipFact("Last active", "2026-11-28 13:00 · 2h ago")],
            tip.Facts);
        Assert.Equal(Site, tip.Folder);
    }

    [Fact]
    public void Long_prompts_are_cut_and_whitespace_collapsed()
    {
        var recent = new RecentSession("abc", "Title", Site, Now) { PromptText = "a  b\tc " + new string('x', 400) };

        var prompt = Assert.Single(SessionTooltips.Recent(recent, En, Now, zone: TimeZoneInfo.Utc).Prompts);

        Assert.StartsWith("a b c x", prompt);
        Assert.Equal(SessionTooltips.MaxPromptLength + 1, prompt.Length);
        Assert.EndsWith("…", prompt);
    }
}