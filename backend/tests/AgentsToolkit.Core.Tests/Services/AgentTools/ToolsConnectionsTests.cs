using System.Text.Json.Nodes;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.AgentTools;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.AgentTools;

/// <summary>The tray's MCP server in the agents' own settings files, on scratch folders.</summary>
public sealed class ToolsConnectionsTests : IDisposable
{
    private const string Cli = @"C:\Apps\AgentsToolkit\agents-toolkit-cli.exe";
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private readonly TempDir _temp = new();
    private readonly AppState _state;
    private readonly ToolsConnections _connections;

    private string ClaudeJson => _temp.Combine("home", ".claude.json");

    private string CodexToml => _temp.Combine("home", ".codex", "config.toml");

    private string AgyJson => _temp.Combine("home", ".gemini", "config", "mcp_config.json");

    public ToolsConnectionsTests()
    {
        var home = _temp.Combine("home");
        var paths = new AppPaths(_temp.Combine("data"));
        var accounts = AccountsState.Initial(Now).AddWithFolder(AgentKind.Codex, "Work", Now).Value!;
        _state = new AppState(paths, AppConfig.Defaults(home), accounts, new UnsavedSettingsStore());
        var agents = AgentsService.For(AgentMachine.Current(),
            new ClaudePaths(Path.Combine(home, ".claude")) { GlobalConfigFile = ClaudeJson },
            new CodexPaths(Path.Combine(home, ".codex")), new AntigravityPaths(Path.Combine(home, ".gemini")));
        foreach (var folder in new[] { ".claude", ".codex", ".gemini" }) Directory.CreateDirectory(Path.Combine(home, folder));
        Directory.CreateDirectory(paths.FolderFor(AgentKind.Codex, "work"));
        _connections = new ToolsConnections(_state, agents, Cli, NullLogger<ToolsConnections>.Instance);
    }

    public void Dispose()
    {
        _temp.Dispose();
    }

    [Fact]
    public void What_is_allowed_stands_in_every_subscription_s_settings()
    {
        Allow(new AgentSessions(true, true));

        var claude = JsonNode.Parse(File.ReadAllText(ClaudeJson))!["mcpServers"]!["agents-toolkit"]!;
        Assert.Equal(Cli, (string?)claude["command"]);
        Assert.Equal(["mcp", "--open-session", "--headless"], claude["args"]!.AsArray().Select(arg => (string?)arg));
        Assert.Equal(120_000, (int?)JsonNode.Parse(File.ReadAllText(AgyJson))!["mcpServers"]!["agents-toolkit"]!["timeout"]);
        const string table = "[mcp_servers.agents-toolkit]\ncommand = '" + Cli +
                             "'\nargs = ['mcp', '--open-session', '--headless']\ntool_timeout_sec = 120\n";
        Assert.Equal(table, File.ReadAllText(CodexToml));
        Assert.Equal(table, File.ReadAllText(Path.Combine(_state.Paths.FolderFor(AgentKind.Codex, "work"), "config.toml")));
    }

    [Fact]
    public void A_change_of_the_setting_changes_the_entry_and_off_leaves_the_file_as_it_was()
    {
        const string toml = "model = \"x\"\n\n[mcp_servers.other]\ncommand = 'y'\n";
        File.WriteAllText(CodexToml, toml);
        File.WriteAllText(ClaudeJson, """{"mcpServers":{"other":{"command":"y"}},"projects":{}}""");

        Allow(new AgentSessions(true, false));
        Assert.Contains("args = ['mcp', '--open-session']", File.ReadAllText(CodexToml), StringComparison.Ordinal);
        Allow(AgentSessions.None);

        Assert.Equal(toml, File.ReadAllText(CodexToml));
        var servers = JsonNode.Parse(File.ReadAllText(ClaudeJson))!["mcpServers"]!.AsObject();
        Assert.Equal(["other"], servers.Select(server => server.Key));
    }

    [Fact]
    public void A_server_s_entry_says_that_it_is_one()
    {
        Assert.Equal(["mcp", "--server", "--open-session"],
            ToolsServer.For(Cli, new AgentSessions(true, false), true)!.Arguments);
    }

    [Fact]
    public void Nothing_allowed_makes_no_file()
    {
        _connections.Reconcile();

        Assert.False(File.Exists(ClaudeJson));
        Assert.False(File.Exists(CodexToml));
        Assert.False(File.Exists(AgyJson));
    }

    [Fact]
    public void An_entry_of_the_user_s_own_stays_whatever_is_allowed()
    {
        const string claude = """{"mcpServers":{"agents-toolkit":{"command":"mine"}}}""";
        const string codex = "[mcp_servers.agents-toolkit]\ncommand = 'mine'\n";
        File.WriteAllText(ClaudeJson, claude);
        File.WriteAllText(CodexToml, codex);

        Allow(new AgentSessions(true, true));
        Allow(AgentSessions.None);

        Assert.Equal(claude, File.ReadAllText(ClaudeJson));
        Assert.Equal(codex, File.ReadAllText(CodexToml));
    }

    [Fact]
    public void A_broken_file_is_left_alone_and_the_others_go_on()
    {
        File.WriteAllText(ClaudeJson, "{broken");

        Allow(new AgentSessions(true, false));

        Assert.Equal("{broken", File.ReadAllText(ClaudeJson));
        Assert.True(File.Exists(CodexToml));
    }

    private void Allow(AgentSessions sessions)
    {
        _state.UpdateConfig(_state.Config with { AgentSessions = sessions });
        _connections.Reconcile();
    }
}
