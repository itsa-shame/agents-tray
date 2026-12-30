using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Persistence.Legacy;

namespace AgentsToolkit.Persistence.Tests.Legacy;

/// <summary>Reading accounts.json of an earlier version, as the import does.</summary>
public class LegacyAccountsFileTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_missing_file_gives_the_initial_state()
    {
        using var dir = new TempDir();

        var state = new LegacyAccountsFile(dir.Combine("accounts.json")).Load(Now);

        Assert.Equal(AccountsState.Initial(Now).Accounts.Select(a => a.Id), state.Accounts.Select(a => a.Id));
    }

    [Fact]
    public void A_corrupt_file_is_kept_aside_and_the_initial_state_is_used()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", "{ broken");

        var state = new LegacyAccountsFile(path).Load(Now);

        Assert.Equal(AccountsState.Initial(Now).Accounts.Select(a => a.Id), state.Accounts.Select(a => a.Id));
        Assert.Single(Directory.GetFiles(dir.Path, "accounts.json.corrupt-*"));
    }

    [Fact]
    public void The_main_account_is_restored_and_bad_entries_are_dropped()
    {
        using var dir = new TempDir();
        var path = dir.Write("accounts.json", """
                                              {"defaultAccountId":"ghost","accounts":[
                                                {"id":"work","name":"Work","isMain":false,"protectedToken":"c","createdAt":"2026-11-17T10:00:00+00:00"},
                                                {"id":"BAD ID","name":"x","isMain":false,"protectedToken":"c"},
                                                {"id":"notoken","name":"No token","isMain":false}
                                              ]}
                                              """);

        var state = new LegacyAccountsFile(path).Load(Now);

        Assert.Equal(["main", "work", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal("main", state.Default.Id);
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

        var state = new LegacyAccountsFile(path).Load(Now);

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

        var state = new LegacyAccountsFile(path).Load(Now);

        var moved = state.Accounts.Single(a => a.Agent == AgentKind.Claude && !a.IsMain);
        Assert.Equal("codex-2", moved.Id);
        // accounts.json kept it as a setup token: it is a folder subscription now, the token not kept.
        Assert.True(moved.HasFolder);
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

        var state = new LegacyAccountsFile(path).Load(Now);

        Assert.Equal(["main", "work", "gemini", "codex", "antigravity"], state.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Antigravity, state.Find("gemini")!.Agent);
    }
}
