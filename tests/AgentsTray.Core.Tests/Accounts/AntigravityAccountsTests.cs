using System.Text.Json.Nodes;
using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Paths;

namespace AgentsTray.Core.Tests.Accounts;

public class AntigravityAccountsTests
{
    private const string Command = "agents-tray-cli statusline --agent antigravity";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Adds_an_antigravity_subscription_with_its_own_default()
    {
        var state = AccountOps.AddAntigravity(AccountsState.Initial(Now), "Work", Now).Value!;
        state = AccountOps.AddCodex(state, "Work", Now).Value!;

        var agy = state.Find("work")!;
        state = AccountOps.SetDefault(state, "work").Value!;

        Assert.Equal(AgentKind.Antigravity, agy.Agent);
        Assert.Null(agy.ProtectedToken);
        Assert.Equal(["antigravity", "work"], state.Of(AgentKind.Antigravity).Select(a => a.Id));
        Assert.Equal("work", state.DefaultFor(AgentKind.Antigravity).Id);
        Assert.Equal("codex", state.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("antigravity", AccountOps.Remove(state, "work").Value!.DefaultFor(AgentKind.Antigravity).Id);
        Assert.Equal(AccountError.MainImmutable, AccountOps.Remove(state, "antigravity").Error);
    }

    [Fact]
    public void Saves_and_loads_antigravity_subscriptions_and_their_default()
    {
        using var dir = new TempDir();
        var store = new AccountStore(dir.Combine("accounts.json"));
        var state = AccountOps.AddAntigravity(AccountsState.Initial(Now), "Second", Now).Value!;
        state = AccountOps.SetDefault(state, "second").Value!;

        store.Save(state);
        var loaded = store.Load(Now);

        Assert.Equal(["main", "codex", "antigravity", "second"], loaded.Accounts.Select(a => a.Id));
        Assert.Equal(AgentKind.Antigravity, loaded.Find("second")!.Agent);
        Assert.Equal("second", loaded.DefaultFor(AgentKind.Antigravity).Id);
    }

    [Fact]
    public void Each_agent_with_folders_keeps_them_in_its_own_place()
    {
        var app = new AppPaths(Path.Combine("C:", "data"));
        var main = AntigravityPaths.For(Path.Combine("C:", "home"));
        var state = AccountOps.AddAntigravity(AccountsState.Initial(Now), "Second", Now).Value!;

        var homes = AntigravityHomes.For(state, main, app);

        Assert.Equal(["antigravity", "second"], homes.Select(h => h.AccountId));
        Assert.Equal(main, homes[0].Paths);
        Assert.Equal(Path.Combine("C:", "data", "agy", "second"), homes[1].Paths.GeminiDir);
        Assert.Equal(Path.Combine("C:", "data", "agy", "second"), app.FolderFor(AgentKind.Antigravity, "second"));
        Assert.Equal(Path.Combine("C:", "data", "codex", "second"), app.FolderFor(AgentKind.Codex, "second"));
        Assert.Throws<ArgumentException>(() => app.FolderFor(AgentKind.Antigravity, AccountsState.AntigravityMainId));
    }

    [Fact]
    public void Offers_the_settings_and_mcp_servers_the_main_folder_has()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine(".gemini"));
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "settings.json"), "{}");

        Assert.Equal([AgyHomeSeed.Settings], AgyHomeSeed.Available(main));

        dir.Write(Path.Combine(".gemini", "config", "mcp_config.json"), "{\"mcpServers\":{}}");
        Assert.Equal([AgyHomeSeed.Settings, AgyHomeSeed.McpServers], AgyHomeSeed.Available(main));
    }

    [Fact]
    public void Copied_settings_keep_their_keys_and_get_the_status_line_of_the_running_app()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine(".gemini"));
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "settings.json"),
            """{"statusLine":{"type":"command","command":"C:\\Apps\\agents-tray-cli.exe statusline --agent antigravity","stack_with_default":true},"trustedWorkspaces":["D:\\Projects"]}""");
        dir.Write(Path.Combine(".gemini", "config", "mcp_config.json"), "{\"mcpServers\":{\"docs\":{}}}");
        var home = dir.Combine("data", "agy", "second");

        var copied = AgyHomeSeed.Create(main, home, [AgyHomeSeed.Settings, AgyHomeSeed.McpServers], Command);

        Assert.Equal([AgyHomeSeed.Settings, AgyHomeSeed.McpServers], copied);
        var settings = JsonNode.Parse(File.ReadAllText(Path.Combine(home, "antigravity-cli", "settings.json")))!;
        Assert.Equal(Command, (string?)settings["statusLine"]!["command"]);
        Assert.Equal(@"D:\Projects", (string?)settings["trustedWorkspaces"]![0]);
        Assert.Equal("{\"mcpServers\":{\"docs\":{}}}",
            File.ReadAllText(Path.Combine(home, "config", "mcp_config.json")));
    }

    [Fact]
    public void A_folder_without_settings_gets_the_status_line_and_a_kept_one_gets_it_added()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine("missing"));
        var fresh = dir.Combine("data", "agy", "fresh");
        var kept = dir.Combine("data", "agy", "kept");
        dir.Write(Path.Combine("data", "agy", "kept", "antigravity-cli", "settings.json"),
            """{"trustedWorkspaces":["D:\\Site"]}""");
        dir.Write(Path.Combine("data", "agy", "kept", "config", "mcp_config.json"), "");

        AgyHomeSeed.Create(main, fresh, [AgyHomeSeed.Settings], Command);
        AgyHomeSeed.Create(main, kept, [], Command);

        var freshSettings = JsonNode.Parse(File.ReadAllText(Path.Combine(fresh, "antigravity-cli", "settings.json")))!;
        var keptSettings = JsonNode.Parse(File.ReadAllText(Path.Combine(kept, "antigravity-cli", "settings.json")))!;
        Assert.Equal(Command, (string?)freshSettings["statusLine"]!["command"]);
        Assert.True((bool)freshSettings["statusLine"]!["stack_with_default"]!);
        Assert.Equal(Command, (string?)keptSettings["statusLine"]!["command"]);
        Assert.Equal(@"D:\Site", (string?)keptSettings["trustedWorkspaces"]![0]);
    }

    [Fact]
    public void An_empty_file_left_in_a_folder_counts_as_missing()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine(".gemini"));
        dir.Write(Path.Combine(".gemini", "config", "mcp_config.json"), "{\"mcpServers\":{}}");
        var home = dir.Combine("data", "agy", "second");
        dir.Write(Path.Combine("data", "agy", "second", "config", "mcp_config.json"), "");

        var copied = AgyHomeSeed.Create(main, home, [AgyHomeSeed.McpServers], Command);

        Assert.Equal([AgyHomeSeed.McpServers], copied);
        Assert.Equal("{\"mcpServers\":{}}", File.ReadAllText(Path.Combine(home, "config", "mcp_config.json")));
    }

    [Fact]
    public void Deletes_only_an_antigravity_subscription_folder()
    {
        using var dir = new TempDir();
        var app = new AppPaths(dir.Combine("data"));
        dir.Write(Path.Combine("data", "agy", "second", "antigravity-cli", "antigravity-oauth-token"), "{}");
        dir.Write(Path.Combine("data", "antigravity", "c1.json"), "{}");

        AgyHomeSeed.Delete(app, "second");

        Assert.False(Directory.Exists(app.FolderFor(AgentKind.Antigravity, "second")));
        Assert.True(File.Exists(dir.Combine("data", "antigravity", "c1.json")));
        Assert.Throws<ArgumentException>(() => AgyHomeSeed.Delete(app, AccountsState.AntigravityMainId));
    }
}