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
using AgentsToolkit.Domain.Config.Tokens;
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
    public void Each_subscription_s_settings_hold_the_token_it_was_given_and_no_other_has_an_entry()
    {
        Give(new AgentToken("t1", "Work", new AgentSessions(true, true, true), ["main"]),
            new AgentToken("t2", "Review", new AgentSessions(false, true), ["work"]));

        var claude = JsonNode.Parse(File.ReadAllText(ClaudeJson))!["mcpServers"]!["agents-toolkit"]!;
        Assert.Equal(["mcp", "--open-session", "--send", "--headless"],
            claude["args"]!.AsArray().Select(arg => (string?)arg));
        Assert.Equal(TextOf("t1"), (string?)claude["env"]!["AGENTS_TOOLKIT_TOKEN"]);
        var work = File.ReadAllText(Path.Combine(_state.Paths.FolderFor(AgentKind.Codex, "work"), "config.toml"));
        Assert.Contains($"args = ['mcp', '--headless']\nenv = {{ AGENTS_TOOLKIT_TOKEN = '{TextOf("t2")}' }}\n", work,
            StringComparison.Ordinal);
        Assert.False(File.Exists(CodexToml));
        Assert.False(File.Exists(AgyJson));
    }

    [Fact]
    public void A_deleted_token_goes_from_the_settings_and_a_moved_one_is_replaced()
    {
        var work = new AgentToken("t1", "Work", new AgentSessions(true, false), ["codex"]);
        Give(work, new AgentToken("t2", "Review", new AgentSessions(false, true), ["antigravity"]));

        Give(work with { Subscriptions = ["antigravity"] });

        Assert.Equal("", File.ReadAllText(CodexToml));
        var env = JsonNode.Parse(File.ReadAllText(AgyJson))!["mcpServers"]!["agents-toolkit"]!["env"]!;
        Assert.Equal(TextOf("t1"), (string?)env["AGENTS_TOOLKIT_TOKEN"]);
    }

    [Fact]
    public void The_skill_comes_with_a_token_that_brings_it_and_goes_with_it()
    {
        var token = new AgentToken("t1", "Work", new AgentSessions(true, false), ["main", "work", "antigravity"], true);
        Give(token, new AgentToken("t2", "Plain", new AgentSessions(true, false), ["codex"]));

        string[] with =
        [
            SkillIn(_temp.Combine("home", ".claude", "skills")), SkillIn(_temp.Combine("home", ".gemini", "config", "skills")),
            SkillIn(Path.Combine(_state.Paths.FolderFor(AgentKind.Codex, "work"), "skills"))
        ];
        Assert.All(with, file => Assert.Equal(ToolsSkill.Text, File.ReadAllText(file)));
        Assert.False(File.Exists(SkillIn(_temp.Combine("home", ".codex", "skills"))));

        File.WriteAllText(with[0], ToolsSkill.Text.Replace("# Working", "# An older build's", StringComparison.Ordinal));
        _connections.Reconcile();
        Assert.Equal(ToolsSkill.Text, File.ReadAllText(with[0]));

        Give(token with { Skill = false });
        Assert.All(with, file => Assert.False(Directory.Exists(Path.GetDirectoryName(file))));
        Assert.Contains("--open-session", File.ReadAllText(ClaudeJson), StringComparison.Ordinal);
    }

    [Fact]
    public void The_skill_s_text_is_plain_ASCII_since_some_shells_read_it_in_the_system_s_code_page()
    {
        Assert.True(ToolsSkill.IsOwn(ToolsSkill.Text));
        Assert.All(ToolsSkill.Text, letter => Assert.True(char.IsAscii(letter), $"'{letter}'"));
    }

    [Fact]
    public void A_skill_of_the_user_s_own_stays_and_so_do_files_beside_the_tray_s()
    {
        var claude = SkillIn(_temp.Combine("home", ".claude", "skills"));
        var codex = SkillIn(_temp.Combine("home", ".codex", "skills"));
        const string mine = "---\nname: agents-toolkit\ndescription: mine\n---\n\nmetadata:\n  managed-by: agents-toolkit\n";
        Directory.CreateDirectory(Path.GetDirectoryName(claude)!);
        File.WriteAllText(claude, mine);

        Give(new AgentToken("t1", "Work", new AgentSessions(true, false), ["main", "codex"], true));
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(codex)!, "notes.md"), "kept");
        Give();

        Assert.Equal(mine, File.ReadAllText(claude));
        Assert.False(File.Exists(codex));
        Assert.True(File.Exists(Path.Combine(Path.GetDirectoryName(codex)!, "notes.md")));
    }

    [Fact]
    public void The_entry_to_copy_holds_the_token_and_its_words_for_the_log_do_not()
    {
        var server = ToolsServer.For(Cli, new AgentSessions(true, false), "atk_secret")!;

        var entry = JsonNode.Parse(server.ToJson())!["mcpServers"]!["agents-toolkit"]!;
        Assert.Equal((Cli, "atk_secret"), ((string?)entry["command"], (string?)entry["env"]!["AGENTS_TOOLKIT_TOKEN"]));
        Assert.Equal("mcp --open-session", server.ToString());
    }

    [Fact]
    public void What_is_allowed_stands_in_the_settings_of_every_subscription_that_has_the_token()
    {
        Allow(new AgentSessions(true, true));

        var claude = JsonNode.Parse(File.ReadAllText(ClaudeJson))!["mcpServers"]!["agents-toolkit"]!;
        Assert.Equal(Cli, (string?)claude["command"]);
        Assert.Equal(["mcp", "--open-session", "--headless"], claude["args"]!.AsArray().Select(arg => (string?)arg));
        Assert.Equal(120_000, (int?)JsonNode.Parse(File.ReadAllText(AgyJson))!["mcpServers"]!["agents-toolkit"]!["timeout"]);
        var table = "[mcp_servers.agents-toolkit]\ncommand = '" + Cli +
                    "'\nargs = ['mcp', '--open-session', '--headless']\n" +
                    $"env = {{ AGENTS_TOOLKIT_TOKEN = '{TextOf("t1")}' }}\ntool_timeout_sec = 120\n";
        Assert.Equal(table, File.ReadAllText(CodexToml));
        Assert.Equal(table, File.ReadAllText(Path.Combine(_state.Paths.FolderFor(AgentKind.Codex, "work"), "config.toml")));
    }

    [Fact]
    public void A_change_of_the_token_changes_the_entry_and_without_it_the_file_is_as_it_was()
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
            ToolsServer.OnServer(Cli, new AgentSessions(true, false))!.Arguments);
        Assert.Null(ToolsServer.OnServer(Cli, AgentSessions.None));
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

    /// <summary>One token with these rights for every subscription.</summary>
    private void Allow(AgentSessions sessions)
    {
        Give(new AgentToken("t1", "All", sessions, _state.Accounts.LocalIds));
    }

    private void Give(params AgentToken[] tokens)
    {
        var given = new AgentTokens(tokens);
        _state.UpdateConfig(_state.Config with
        {
            AgentTokens = given, AgentTokenSecrets = _state.Config.AgentTokenSecrets.For(given)
        });
        _connections.Reconcile();
    }

    private static string SkillIn(string skills)
    {
        return Path.Combine(skills, "agents-toolkit", "SKILL.md");
    }

    private string TextOf(string token)
    {
        return _state.Config.AgentTokenSecrets.Of(token)!;
    }
}
