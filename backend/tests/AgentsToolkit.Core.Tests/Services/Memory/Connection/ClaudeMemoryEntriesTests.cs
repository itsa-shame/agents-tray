using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection.Claude;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

/// <summary>The shared memory's hooks and MCP server in a Claude Code folder, beside what the user keeps there.</summary>
public sealed class ClaudeMemoryEntriesTests
{
    private const string UserSettings =
        """
        {
          "model": "opus",
          "statusLine": { "type": "command", "command": "agents-toolkit-cli statusline" },
          "hooks": {
            "Stop": [ { "matcher": "", "hooks": [ { "type": "command", "command": "notify-send done" } ] } ]
          }
        }
        """;

    private static JsonObject Parse(string? json)
    {
        return JsonNode.Parse(json!)!.AsObject();
    }

    [Fact]
    public void The_hooks_are_added_for_every_event_beside_the_users_own()
    {
        var root = Parse(ClaudeMemoryEntries.WithHooks(UserSettings, MemoryLinks.Windows, true));

        var hooks = root["hooks"]!.AsObject();
        Assert.Equal(12, hooks.Count);
        Assert.Equal("opus", (string?)root["model"]);
        Assert.NotNull(root["statusLine"]);
        var stop = hooks["Stop"]!.AsArray();
        Assert.Equal(2, stop.Count);
        Assert.Equal("notify-send done", (string?)stop[0]!["hooks"]![0]!["command"]);
        var handler = stop[1]!["hooks"]![0]!.AsObject();
        Assert.Equal(MemoryLinks.Windows.Executable, (string?)handler["command"]);
        Assert.Equal(["--data-dir", MemoryLinks.Windows.DataDir, "hook", "--event", "stop", "--agent", "claude-code"],
            handler["args"]!.AsArray().Select(arg => (string?)arg));
        Assert.Equal(10, (int?)handler["timeout"]);
        Assert.Equal("session-start", (string?)hooks["SessionStart"]![0]!["hooks"]![0]!["args"]![4]);
        Assert.Equal("post-tool-use", (string?)hooks["PostToolUseFailure"]![0]!["hooks"]![0]!["args"]![4]);
    }

    [Fact]
    public void On_linux_a_hook_is_one_line_for_sh()
    {
        var root = Parse(ClaudeMemoryEntries.WithHooks(null, MemoryLinks.Linux, true));

        var handler = root["hooks"]!["SessionEnd"]![0]!["hooks"]![0]!.AsObject();
        Assert.Equal(
            "'/home/user/.local/share/AgentsToolkit/memory/3.7.5/ai-memory' '--data-dir' " +
            "'/home/user/.local/share/AgentsToolkit/memory/data' 'hook' '--event' 'session-end' '--agent' 'claude-code'",
            (string?)handler["command"]);
        Assert.Null(handler["args"]);
        Assert.Equal(15, (int?)handler["timeout"]);
    }

    [Fact]
    public void Adding_twice_changes_nothing_and_an_earlier_versions_hooks_are_replaced()
    {
        var once = ClaudeMemoryEntries.WithHooks(UserSettings, MemoryLinks.Windows, true);

        Assert.Same(once, ClaudeMemoryEntries.WithHooks(once, MemoryLinks.Windows, true));

        var earlier = ClaudeMemoryEntries.WithHooks(UserSettings, MemoryLinks.EarlierWindows, true);
        var upgraded = Parse(ClaudeMemoryEntries.WithHooks(earlier, MemoryLinks.Windows, true));
        Assert.Equal(2, upgraded["hooks"]!["Stop"]!.AsArray().Count);
        Assert.DoesNotContain("3.6.0", upgraded.ToJsonString());
    }

    [Fact]
    public void Removing_takes_only_the_trays_hooks_and_leaves_a_file_without_them_as_it_is()
    {
        var connected = ClaudeMemoryEntries.WithHooks(UserSettings, MemoryLinks.Windows, true);

        var removed = Parse(ClaudeMemoryEntries.WithHooks(connected, MemoryLinks.Windows, false));

        Assert.True(JsonNode.DeepEquals(Parse(UserSettings), removed));
        Assert.Same(UserSettings, ClaudeMemoryEntries.WithHooks(UserSettings, MemoryLinks.Windows, false));
        Assert.Null(ClaudeMemoryEntries.WithHooks(null, MemoryLinks.Windows, false));
        Assert.Null(Parse(ClaudeMemoryEntries.WithHooks(
            ClaudeMemoryEntries.WithHooks(null, MemoryLinks.Windows, true), MemoryLinks.Windows, false))["hooks"]);
    }

    [Fact]
    public void The_server_is_the_session_aware_bridge_beside_the_users_servers()
    {
        const string config = """{ "numStartups": 7, "mcpServers": { "context7": { "command": "npx" } } }""";

        var root = Parse(ClaudeMemoryEntries.WithServer(config, MemoryLinks.Windows, true, out var foreign));

        Assert.False(foreign);
        Assert.Equal(7, (int?)root["numStartups"]);
        Assert.NotNull(root["mcpServers"]!["context7"]);
        var server = root["mcpServers"]!["ai-memory"]!.AsObject();
        Assert.Equal("stdio", (string?)server["type"]);
        Assert.Equal(MemoryLinks.Windows.Executable, (string?)server["command"]);
        Assert.Equal(["mcp-bridge", "--data-dir", MemoryLinks.Windows.DataDir],
            server["args"]!.AsArray().Select(arg => (string?)arg));

        var removed = Parse(ClaudeMemoryEntries.WithServer(root.ToJsonString(), MemoryLinks.Windows, false, out _));
        Assert.Null(removed["mcpServers"]!["ai-memory"]);
        Assert.NotNull(removed["mcpServers"]!["context7"]);
    }

    [Fact]
    public void A_server_of_that_name_that_is_the_users_own_is_left_alone()
    {
        const string config = """{ "mcpServers": { "ai-memory": { "type": "http", "url": "http://127.0.0.1:49374/mcp" } } }""";

        Assert.Same(config, ClaudeMemoryEntries.WithServer(config, MemoryLinks.Windows, true, out var connecting));
        Assert.True(connecting);
        Assert.Same(config, ClaudeMemoryEntries.WithServer(config, MemoryLinks.Windows, false, out var removing));
        Assert.True(removing);
    }

    [Fact]
    public void A_file_that_is_not_a_json_object_is_refused()
    {
        Assert.Throws<FormatException>(() => ClaudeMemoryEntries.WithHooks("[1, 2]", MemoryLinks.Windows, true));
        Assert.Throws<FormatException>(() => ClaudeMemoryEntries.WithServer("{ broken", MemoryLinks.Windows, true, out _));
    }
}
