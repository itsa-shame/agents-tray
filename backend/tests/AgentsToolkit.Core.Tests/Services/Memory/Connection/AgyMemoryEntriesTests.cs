using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection.Antigravity;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

/// <summary>The shared memory's server, hooks and permission in an Antigravity CLI folder, beside what the user keeps there.</summary>
public sealed class AgyMemoryEntriesTests
{
    private static JsonObject Parse(string? json)
    {
        return JsonNode.Parse(json!)!.AsObject();
    }

    [Fact]
    public void The_server_goes_into_an_empty_file_as_the_plain_bridge_with_the_clis_time_limit()
    {
        var root = Parse(AgyMemoryEntries.WithServer("", MemoryLinks.Windows, true, out var foreign));

        Assert.False(foreign);
        var server = root["mcpServers"]!["ai-memory"]!.AsObject();
        Assert.Equal(MemoryLinks.Windows.Executable, (string?)server["command"]);
        Assert.Equal(["mcp-bridge", "--no-session-id", "--data-dir", MemoryLinks.Windows.DataDir],
            server["args"]!.AsArray().Select(arg => (string?)arg));
        Assert.Equal(5000, (int?)server["timeout"]);
        Assert.Null(Parse(AgyMemoryEntries.WithServer(root.ToJsonString(), MemoryLinks.Windows, false, out _))
            ["mcpServers"]!["ai-memory"]);
    }

    [Fact]
    public void A_server_of_that_name_that_is_the_users_own_is_left_alone()
    {
        const string users = """{ "mcpServers": { "ai-memory": { "serverUrl": "http://127.0.0.1:49374/mcp" } } }""";

        Assert.Same(users, AgyMemoryEntries.WithServer(users, MemoryLinks.Windows, true, out var foreign));
        Assert.True(foreign);
    }

    [Fact]
    public void The_hooks_are_one_group_of_five_events_as_cmd_lines_on_windows()
    {
        const string users = """{ "lint": { "Stop": [ { "type": "command", "command": "node lint.js" } ] } }""";

        var root = Parse(AgyMemoryEntries.WithHooks(users, MemoryLinks.Windows, true));

        Assert.NotNull(root["lint"]);
        var group = root["ai-memory"]!.AsObject();
        Assert.Equal(["PreToolUse", "PostToolUse", "SessionStart", "PreInvocation", "Stop"], group.Select(pair => pair.Key));
        Assert.Equal("", (string?)group["PreToolUse"]![0]!["matcher"]);
        Assert.Equal(
            $"{MemoryLinks.Windows.Executable} --data-dir {MemoryLinks.Windows.DataDir} hook --event pre-tool-use --agent antigravity-cli",
            (string?)group["PreToolUse"]![0]!["hooks"]![0]!["command"]);
        Assert.Equal("command", (string?)group["SessionStart"]![0]!["type"]);
        Assert.EndsWith("hook --event pre-invocation --agent antigravity-cli",
            (string?)group["PreInvocation"]![0]!["command"]);
    }

    [Fact]
    public void Adding_the_hooks_twice_changes_nothing_and_removing_leaves_the_users_groups()
    {
        const string users = """{ "lint": { "Stop": [ { "type": "command", "command": "node lint.js" } ] } }""";
        var connected = AgyMemoryEntries.WithHooks(users, MemoryLinks.Linux, true);

        Assert.Same(connected, AgyMemoryEntries.WithHooks(connected, MemoryLinks.Linux, true));
        Assert.StartsWith($"'{MemoryLinks.Linux.Executable}' ",
            (string?)Parse(connected)["ai-memory"]!["Stop"]![0]!["command"]);
        Assert.True(JsonNode.DeepEquals(Parse(users), Parse(AgyMemoryEntries.WithHooks(connected, MemoryLinks.Linux, false))));
    }

    [Fact]
    public void A_hooks_group_of_that_name_with_no_command_of_the_trays_stays()
    {
        const string users = """{ "ai-memory": { "Stop": [ { "type": "command", "command": "/usr/local/bin/ai-memory hook --event stop" } ] } }""";

        Assert.Same(users, AgyMemoryEntries.WithHooks(users, MemoryLinks.Linux, true));
        Assert.Same(users, AgyMemoryEntries.WithHooks(users, MemoryLinks.Linux, false));
    }

    [Fact]
    public void The_permission_is_added_once_among_the_users_rules_and_removed_alone()
    {
        const string users = """{ "statusLine": { "command": "x" }, "permissions": { "allow": [ "command(git)" ] } }""";

        var connected = AgyMemoryEntries.WithPermission(users, true);

        Assert.Equal(["command(git)", "mcp(ai-memory/*)"],
            Parse(connected)["permissions"]!["allow"]!.AsArray().Select(rule => (string?)rule));
        Assert.Same(connected, AgyMemoryEntries.WithPermission(connected, true));
        Assert.True(JsonNode.DeepEquals(Parse(users), Parse(AgyMemoryEntries.WithPermission(connected, false))));
        Assert.Same(users, AgyMemoryEntries.WithPermission(users, false));
        Assert.Equal(["mcp(ai-memory/*)"],
            Parse(AgyMemoryEntries.WithPermission(null, true))["permissions"]!["allow"]!.AsArray().Select(rule => (string?)rule));
    }
}
