using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Mcp.Helpers;
using AgentsToolkit.WinUI.Components.Mcp.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Mcp;

/// <summary>The tokens table and a token's sheet (docs/mcp-tokens/PLAN.md).</summary>
public class TokensPageTests
{
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly ICommand Nothing = new RelayCommand(() => { });

    private static readonly IReadOnlyList<AccountRow> Tiles =
    [
        Tile("main", "Main", AgentKind.Claude), Tile("team", "Team", AgentKind.Claude),
        Tile("codex", "Main", AgentKind.Codex), Tile("main", "Main", AgentKind.Claude) with { MachineId = "build" }
    ];

    private static readonly AgentTokens Tokens = new([
        new AgentToken("t1", "Work", new AgentSessions(true, true, true), ["main", "codex"]),
        new AgentToken("t2", "Review", new AgentSessions(true, false), [])
    ]);

    [Fact]
    public void A_row_says_what_the_token_allows_and_who_has_it()
    {
        var rows = TokensPage.Rows(Tokens, "t2", Tiles, En, Nothing, Nothing);

        Assert.Equal(["Work", "Review"], rows.Select(row => row.Name));
        Assert.Equal(["open and send; run without a terminal", "open"], rows.Select(row => row.Rights));
        Assert.Equal(["Claude · Main, Codex · Main", "none"], rows.Select(row => row.Subscriptions));
        Assert.Equal([false, true], rows.Select(row => row.IsSelected));
        Assert.Equal("token:Work", rows[0].RowId);
    }

    [Fact]
    public void A_new_token_has_a_free_name_only_opens_sessions_and_brings_the_skill()
    {
        var tokens = new AgentTokens([new AgentToken("t1", "token 1", new AgentSessions(true, false), [])]);

        var token = TokensPage.New(tokens, En);

        Assert.Equal(("Token 2", new AgentSessions(true, false)), (token.Name, token.Allowed));
        Assert.Empty(token.Subscriptions);
        Assert.True(token.Skill);
    }

    [Fact]
    public void Sending_goes_with_opening()
    {
        var sheet = Sheet(Tokens.Items[0], out _);

        sheet.ToggleOpenCommand.Execute(null);
        Assert.False(sheet.Send);

        sheet.ToggleSendCommand.Execute(null);
        Assert.False(sheet.Send);
        sheet.ToggleOpenCommand.Execute(null);
        sheet.ToggleSendCommand.Execute(null);
        Assert.True(sheet.Send);
    }

    [Fact]
    public void The_sheet_drafts_the_token_and_Cancel_drafts_nothing()
    {
        var sheet = Sheet(Tokens.Items[1], out var kept);
        Assert.Equal(En.ConfigDone, sheet.PrimaryText);
        Assert.Equal(["main", "team", "codex"], sheet.SubscriptionRows.Select(row => row.Id));
        Assert.Equal("now has the token \"Work\"", sheet.SubscriptionRows[0].Note);
        Assert.Equal("", sheet.SubscriptionRows[1].Note);

        sheet.Name = " Second opinion ";
        sheet.ToggleHeadlessCommand.Execute(null);
        Assert.False(sheet.Skill);
        sheet.ToggleSkillCommand.Execute(null);
        sheet.SubscriptionRows[0].Toggle.Execute("main");
        Assert.True(sheet.SubscriptionRows[0].IsChecked);
        sheet.PrimaryCommand.Execute(null);

        Assert.Equal([new AgentToken("t2", "Second opinion", new AgentSessions(true, true), ["main"], true)], kept);
        Sheet(Tokens.Items[1], out var cancelled).CloseCommand.Execute(null);
        Assert.Empty(cancelled);
    }

    [Fact]
    public void A_token_needs_a_name_of_its_own_and_something_to_allow()
    {
        var sheet = Sheet(Tokens.Items[1], out _);

        sheet.Name = "work";
        Assert.Equal((En.TokenNameTaken, false), (sheet.Problem, sheet.CanPrimary));
        sheet.Name = "  ";
        Assert.Equal(("", false), (sheet.Problem, sheet.CanPrimary));
        sheet.Name = "Review";
        sheet.ToggleOpenCommand.Execute(null);
        Assert.Equal((En.TokenNothingAllowed, false), (sheet.Problem, sheet.CanPrimary));
    }

    private static TokenSheetViewModel Sheet(AgentToken token, out List<AgentToken> kept)
    {
        var drafted = kept = [];
        return new TokenSheetViewModel(En, token, Tokens, TokensPage.Local(Tiles), drafted.Add);
    }

    private static AccountRow Tile(string id, string name, AgentKind agent)
    {
        return new AccountRow(id, name, "", false, false, ValueList<LimitRow>.Empty, null, "") { Agent = agent };
    }
}
