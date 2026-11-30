using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;

namespace AgentsTray.Core.Tests.Accounts;

public class CodexAccountsTests
{
    private const string Token = "sk-ant-oat01-abcdefghijklmnopqrstuvwxyz0123456789";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void The_initial_state_has_a_main_account_per_agent_with_subscriptions()
    {
        var state = AccountsState.Initial(Now);

        Assert.Equal(["main", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Claude, state.MainOf(AgentKind.Claude).Agent);
        Assert.Equal(AgentKind.Codex, state.MainOf(AgentKind.Codex).Agent);
        Assert.Equal("codex", state.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("main", state.Default.Id);
    }

    [Fact]
    public void Adds_a_codex_account_without_a_token()
    {
        var result = AccountOps.AddCodex(AccountsState.Initial(Now), "  Work  ", Now);

        Assert.True(result.IsOk);
        var added = result.Value!.Accounts[^1];
        Assert.Equal("work", added.Id);
        Assert.Equal("Work", added.Name);
        Assert.Equal(AgentKind.Codex, added.Agent);
        Assert.False(added.IsMain);
        Assert.Null(added.ProtectedToken);
        Assert.Equal(["codex", "work"], result.Value.Of(AgentKind.Codex).Select(a => a.Id));
    }

    [Fact]
    public void Names_are_unique_per_agent_and_ids_across_all()
    {
        var state = AccountOps.Add(AccountsState.Initial(Now), "Work", Token, new PlainProtector(), Now).Value!;

        var codex = AccountOps.AddCodex(state, "Work", Now);

        Assert.True(codex.IsOk);
        Assert.Equal("work-2", codex.Value!.Accounts[^1].Id);
        Assert.Equal(AccountError.NameTaken, AccountOps.AddCodex(codex.Value, "work", Now).Error);
        Assert.Equal(AccountError.NameTaken, AccountOps.AddCodex(codex.Value, "Main", Now).Error);
    }

    [Theory]
    [InlineData("Codex", "codex-2")]
    [InlineData("Main", "main-2")]
    [InlineData("Antigravity", "antigravity-2")]
    [InlineData("Claude", "claude-2")]
    public void Reserved_ids_are_never_given_to_a_claude_subscription(string name, string expectedId)
    {
        var state = AccountsState.Initial(Now) with
        {
            Accounts =
            [
                Account.Main(Now) with { Name = "Personal" }, Account.CodexMain(Now) with { Name = "Personal" }
            ]
        };

        var added = AccountOps.Add(state, name, Token, new PlainProtector(), Now).Value!;

        Assert.Equal(expectedId, added.Accounts[^1].Id);
    }

    [Fact]
    public void The_default_is_kept_per_agent()
    {
        var state = AccountOps.Add(AccountsState.Initial(Now), "Office", Token, new PlainProtector(), Now).Value!;
        state = AccountOps.AddCodex(state, "Work", Now).Value!;

        state = AccountOps.SetDefault(state, "work").Value!;
        state = AccountOps.SetDefault(state, "office").Value!;

        Assert.Equal("work", state.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("office", state.DefaultFor(AgentKind.Claude).Id);
    }

    [Fact]
    public void Removing_the_default_codex_account_falls_back_to_the_main_one()
    {
        var state = AccountOps.AddCodex(AccountsState.Initial(Now), "Work", Now).Value!;
        state = AccountOps.SetDefault(state, "work").Value!;

        var removed = AccountOps.Remove(state, "work").Value!;

        Assert.Equal("codex", removed.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal(AccountError.MainImmutable, AccountOps.Remove(removed, "codex").Error);
    }

    [Fact]
    public void A_default_of_another_agent_is_not_taken()
    {
        var state = AccountsState.Initial(Now) with { DefaultCodexAccountId = "main" };

        Assert.Equal("codex", state.DefaultFor(AgentKind.Codex).Id);
    }

    [Fact]
    public void Codex_accounts_can_be_renamed_within_their_agent()
    {
        var state = AccountOps.AddCodex(AccountsState.Initial(Now), "Work", Now).Value!;

        var renamed = AccountOps.Rename(state, "work", "Office").Value!;

        Assert.Equal("Office", renamed.Find("work")!.Name);
        Assert.Equal(AccountError.NameTaken, AccountOps.Rename(renamed, "work", "main").Error);
        Assert.True(AccountOps.Rename(renamed, "codex", "Personal").IsOk);
    }

    [Fact]
    public void Saves_and_loads_codex_accounts_and_their_default()
    {
        using var dir = new TempDir();
        var store = new AccountStore(dir.Combine("accounts.json"));
        var state = AccountOps.AddCodex(AccountsState.Initial(Now), "Work", Now).Value!;
        state = AccountOps.SetDefault(state, "work").Value!;
        state = AccountOps.Rename(state, "codex", "Personal").Value!;

        store.Save(state);
        var loaded = store.Load(Now);

        Assert.Equal(["main", "codex", "antigravity", "work"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Codex, loaded.Find("work")!.Agent);
        Assert.Equal("Personal", loaded.MainOf(AgentKind.Codex).Name);
        Assert.Equal("work", loaded.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("main", loaded.Default.Id);
    }

    [Fact]
    public void A_file_from_before_codex_accounts_loads_with_the_main_codex_account()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", """
                                              {"defaultAccountId":"work","accounts":[
                                                {"id":"main","name":"Main","isMain":true,"createdAt":"2026-11-17T10:00:00+00:00"},
                                                {"id":"work","name":"Work","isMain":false,"protectedToken":"c","createdAt":"2026-11-17T10:00:00+00:00"}
                                              ]}
                                              """);

        var state = new AccountStore(path).Load(Now);

        Assert.Equal(["main", "work", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal("work", state.Default.Id);
        Assert.Equal("codex", state.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("antigravity", state.DefaultFor(AgentKind.Antigravity).Id);
    }

    [Fact]
    public void A_claude_subscription_with_a_reserved_id_gets_a_new_one_on_load()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", """
                                              {"defaultAccountId":"codex","accounts":[
                                                {"id":"codex","name":"Codex","isMain":false,"protectedToken":"c"}
                                              ]}
                                              """);

        var state = new AccountStore(path).Load(Now);

        var moved = state.Accounts.Single(a => a.Agent == AgentKind.Claude && !a.IsMain);
        Assert.Equal("codex-2", moved.Id);
        Assert.Equal("c", moved.ProtectedToken);
        Assert.Equal("codex-2", state.Default.Id);
        Assert.Equal(AgentKind.Codex, state.Find("codex")!.Agent);
    }

    [Fact]
    public void Codex_and_antigravity_entries_need_a_valid_id_and_name_but_no_token()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", """
                                              {"accounts":[
                                                {"id":"work","name":"Work","isMain":false,"agent":"codex"},
                                                {"id":"BAD ID","name":"x","isMain":false,"agent":"codex"},
                                                {"id":"noname","name":" ","isMain":false,"agent":"codex"},
                                                {"id":"gemini","name":"Gemini","isMain":false,"agent":"antigravity"},
                                                {"id":"other","name":"Other","isMain":false,"agent":"unknown-agent"}
                                              ]}
                                              """);

        var state = new AccountStore(path).Load(Now);

        Assert.Equal(["main", "work", "gemini", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Antigravity, state.Find("gemini")!.Agent);
    }

    private sealed class PlainProtector : ITokenProtector
    {
        public string Protect(string token)
        {
            return token;
        }

        public string Unprotect(string protectedToken)
        {
            return protectedToken;
        }
    }
}