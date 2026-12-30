using System.Text.Json.Nodes;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Subscriptions;

public class AntigravityAccountsTests
{
    private const string Command = "agents-toolkit-cli statusline --agent antigravity";

    private static readonly TrayCli Cli = new(HostOs.Windows, "agents-toolkit-cli");
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Adds_an_antigravity_subscription_with_its_own_default()
    {
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Antigravity, "Work", Now).Value!;
        state = state.AddWithFolder(AgentKind.Codex, "Work", Now).Value!;

        var agy = state.Find("work")!;
        state = state.SetDefault("work").Value!;

        Assert.Equal(AgentKind.Antigravity, agy.Agent);
        Assert.True(agy.HasFolder);
        Assert.Equal(["antigravity", "work"], state.Of(AgentKind.Antigravity).Select(a => a.Id));
        Assert.Equal("work", state.DefaultFor(AgentKind.Antigravity).Id);
        Assert.Equal("codex", state.DefaultFor(AgentKind.Codex).Id);
        Assert.Equal("antigravity", state.Remove("work").Value!.DefaultFor(AgentKind.Antigravity).Id);
        Assert.Equal(AccountError.MainImmutable, state.Remove("antigravity").Error);
    }

    [Fact]
    public void Each_agent_with_folders_keeps_them_in_its_own_place()
    {
        var app = new AppPaths(Path.Combine("C:", "data"));
        var main = AntigravityPaths.For(Path.Combine("C:", "home"));
        var state = AccountsState.Initial(Now).AddWithFolder(AgentKind.Antigravity, "Second", Now).Value!;

        var homes = SubscriptionFolders.For(state, AgentKind.Antigravity, main.GeminiDir, app);

        Assert.Equal(["antigravity", "second"], homes.Select(h => h.AccountId));
        Assert.Equal(main.GeminiDir, homes[0].Path);
        Assert.Equal(Path.Combine("C:", "data", "agy", "second"), homes[1].Path);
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

        Assert.Equal([AgySubscriptions.Settings], new AgySubscriptions(main).SeedChoices());

        dir.Write(Path.Combine(".gemini", "config", "mcp_config.json"), "{\"mcpServers\":{}}");
        Assert.Equal([AgySubscriptions.Settings, AgySubscriptions.McpServers], new AgySubscriptions(main).SeedChoices());
    }

    [Fact]
    public void Copied_settings_keep_their_keys_and_get_the_status_line_of_the_running_app()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine(".gemini"));
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "settings.json"),
            """{"statusLine":{"type":"command","command":"C:\\Apps\\agents-toolkit-cli.exe statusline --agent antigravity","stack_with_default":true},"trustedWorkspaces":["D:\\Projects"]}""");
        dir.Write(Path.Combine(".gemini", "config", "mcp_config.json"), "{\"mcpServers\":{\"docs\":{}}}");
        var home = dir.Combine("data", "agy", "second");

        var copied = new AgySubscriptions(main).Seed(home, [AgySubscriptions.Settings, AgySubscriptions.McpServers], Cli);

        Assert.Equal([AgySubscriptions.Settings, AgySubscriptions.McpServers], copied);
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

        new AgySubscriptions(main).Seed(fresh, [AgySubscriptions.Settings], Cli);
        new AgySubscriptions(main).Seed(kept, [], Cli);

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

        var copied = new AgySubscriptions(main).Seed(home, [AgySubscriptions.McpServers], Cli);

        Assert.Equal([AgySubscriptions.McpServers], copied);
        Assert.Equal("{\"mcpServers\":{}}", File.ReadAllText(Path.Combine(home, "config", "mcp_config.json")));
    }

    [Fact]
    public void Deletes_only_an_antigravity_subscription_folder()
    {
        using var dir = new TempDir();
        var app = new AppPaths(dir.Combine("data"));
        dir.Write(Path.Combine("data", "agy", "second", "antigravity-cli", "antigravity-oauth-token"), "{}");
        dir.Write(Path.Combine("data", "antigravity", "c1.json"), "{}");

        FolderSeed.DeleteFolderOf(app, AgentKind.Antigravity, "second");

        Assert.False(Directory.Exists(app.FolderFor(AgentKind.Antigravity, "second")));
        Assert.True(File.Exists(dir.Combine("data", "antigravity", "c1.json")));
        Assert.Throws<ArgumentException>(() => FolderSeed.DeleteFolderOf(app, AgentKind.Antigravity, AccountsState.AntigravityMainId));
    }
}