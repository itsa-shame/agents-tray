using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;

namespace AgentsTray.Domain.Tests.Accounts;

public class AccountsStateTests
{
    private const string Token = "sk-ant-oat01-abcdefghijklmnopqrstuvwxyz0123456789";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static readonly ITokenProtector Protector = new ReversingProtector();

    [Fact]
    public void Starts_with_the_main_account_as_default()
    {
        var state = AccountsState.Initial(Now);

        var main = Assert.Single(state.Of(AgentKind.Claude));
        Assert.True(main.IsMain);
        Assert.Equal(AccountsState.MainId, main.Id);
        Assert.Equal(main, state.Default);
    }

    [Fact]
    public void Adds_an_account_with_a_protected_token_without_touching_the_old_state()
    {
        var initial = AccountsState.Initial(Now);

        var result = initial.AddWithToken("  Work  ", " " + Token + " ", Protector, Now);

        Assert.True(result.IsOk);
        var added = result.Value!.Accounts[^1];
        Assert.Equal("work", added.Id);
        Assert.Equal("Work", added.Name);
        Assert.False(added.IsMain);
        Assert.Equal(Token, Protector.Unprotect(added.ProtectedToken!));
        Assert.Single(initial.Of(AgentKind.Claude));
    }

    [Fact]
    public void Ids_stay_unique_and_safe()
    {
        var state = AccountsState.Initial(Now).AddWithToken("Work", Token, Protector, Now).Value!;
        state = state.AddWithToken("work!", Token, Protector, Now).Value!;
        state = state.AddWithToken("Личный", Token, Protector, Now).Value!;

        Assert.Equal(["main", "work", "work-2", "account"], state.Of(AgentKind.Claude).Select(a => a.Id));
    }

    [Theory]
    [InlineData("", Token, AccountError.NameRequired)]
    [InlineData("   ", Token, AccountError.NameRequired)]
    [InlineData("Main", Token, AccountError.NameTaken)]
    [InlineData("A name that is far too long for a row in the card", Token, AccountError.NameTooLong)]
    [InlineData("Work", "", AccountError.TokenInvalid)]
    [InlineData("Work", "sk-ant-oat01-has space inside-xxxxxxxxxxxxxxxx", AccountError.TokenInvalid)]
    [InlineData("Work", "not-a-claude-token-xxxxxxxxxxxxxxxxxx", AccountError.TokenInvalid)]
    [InlineData("Work", "sk-ant-short", AccountError.TokenInvalid)]
    public void Validates_names_and_tokens(string name, string token, AccountError expected)
    {
        var result = AccountsState.Initial(Now).AddWithToken(name, token, Protector, Now);

        Assert.False(result.IsOk);
        Assert.Equal(expected, result.Error);
    }

    [Fact]
    public void Sets_and_resets_the_default()
    {
        var state = AccountsState.Initial(Now).AddWithToken("Work", Token, Protector, Now).Value!;

        var withDefault = state.SetDefault("work").Value!;
        Assert.Equal("work", withDefault.Default.Id);

        var removed = withDefault.Remove("work").Value!;
        Assert.Equal(AccountsState.MainId, removed.Default.Id);
        Assert.Single(removed.Of(AgentKind.Claude));
    }

    [Fact]
    public void The_main_account_cannot_be_removed_and_unknown_ids_fail()
    {
        var state = AccountsState.Initial(Now);

        Assert.Equal(AccountError.MainImmutable, state.Remove("main").Error);
        Assert.Equal(AccountError.NotFound, state.Remove("nope").Error);
        Assert.Equal(AccountError.NotFound, state.SetDefault("nope").Error);
    }

    [Fact]
    public void Renames_keep_the_id()
    {
        var state = AccountsState.Initial(Now).AddWithToken("Work", Token, Protector, Now).Value!;

        var renamed = state.Rename("work", "Office").Value!;

        Assert.Equal("Office", renamed.Find("work")!.Name);
        Assert.Equal(AccountError.NameTaken, renamed.Rename("work", "main").Error);
    }

    [Fact]
    public void A_claude_subscription_can_be_a_folder_besides_a_token()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.AddWithToken("Work", Token, Protector, Now).Value!;

        Assert.True(state.Find("team")!.HasFolder);
        Assert.Null(state.Find("team")!.ProtectedToken);
        Assert.False(state.Find("work")!.HasFolder);
        Assert.False(state.Find("main")!.HasFolder);
        Assert.Equal(AccountError.NameTaken, state.AddWithFolder(AgentKind.Claude, "team", Now).Error);

        // What clients get has no token, and still tells a token from a folder.
        var published = state.Accounts.Select(account => account.WithoutToken()).ToList();
        Assert.All(published, account => Assert.Null(account.ProtectedToken));
        Assert.True(published.Single(account => account.Id == "work").IsToken);
        Assert.False(published.Single(account => account.Id == "work").HasFolder);
        Assert.True(published.Single(account => account.Id == "team").HasFolder);
        Assert.False(published.Single(account => account.Id == "work").CanBeMaster);
    }

    [Fact]
    public void Each_agent_starts_with_its_main_one_as_master()
    {
        var state = AccountsState.Initial(Now);

        Assert.All(AgentKinds.All, agent => Assert.True(state.MasterOf(agent).IsMain));
        Assert.Equal(3, state.Accounts.Count(account => account.IsMaster));
    }

    [Fact]
    public void A_master_is_one_per_agent_and_never_a_token()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.AddWithToken("Work", Token, Protector, Now).Value!;
        state = state.AddWithFolder(AgentKind.Codex, "Team", Now).Value!;

        var claude = state.SetMaster("team").Value!;

        Assert.Equal("team", claude.MasterOf(AgentKind.Claude).Id);
        Assert.False(claude.Find("main")!.IsMaster);
        Assert.Equal("codex", claude.MasterOf(AgentKind.Codex).Id);
        Assert.Equal(AccountError.MasterNeedsFolder, claude.SetMaster("work").Error);
        Assert.Equal(AccountError.NotFound, claude.SetMaster("nobody").Error);
        Assert.True(state.Find("main")!.IsMaster);
    }

    [Fact]
    public void A_removed_master_gives_way_to_the_main_one_and_a_rename_keeps_it()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!;
        state = state.SetMaster("team").Value!.Rename("team", "Office").Value!;

        Assert.Equal("team", state.MasterOf(AgentKind.Claude).Id);

        var removed = state.Remove("team").Value!;

        Assert.Equal("main", removed.MasterOf(AgentKind.Claude).Id);
        Assert.True(removed.Find("main")!.IsMaster);
    }

    [Fact]
    public void A_server_s_masters_stay_its_own()
    {
        var server = AccountsState.Initial(Now).AddWithFolder(AgentKind.Claude, "Team", Now).Value!
            .SetMaster("team").Value!;

        var merged = AccountsState.Initial(Now).WithServer("box", server.Accounts);

        Assert.Equal("main", merged.MasterOf(AgentKind.Claude).Id);
        Assert.True(merged.Find("box", "team")!.IsMaster);
    }

    private sealed class ReversingProtector : ITokenProtector
    {
        public string Protect(string token)
        {
            return new string(token.Reverse().ToArray());
        }

        public string Unprotect(string protectedToken)
        {
            return new string(protectedToken.Reverse().ToArray());
        }
    }
}