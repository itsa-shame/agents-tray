using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection.Codex;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

/// <summary>The shared memory's hooks and MCP tables in a Codex folder, beside what the user keeps there.</summary>
public sealed class CodexMemoryEntriesTests
{
    private const string UserConfig =
        "model = \"gpt-6\"\ncheck_for_update_on_startup = false\n\n[mcp_servers.context7]\ncommand = \"npx\"\n" +
        "args = [\"-y\", \"@upstash/context7-mcp\"]\n\n[projects.'D:\\Projects\\site']\ntrust_level = \"trusted\"\n";

    [Fact]
    public void The_hooks_are_powershell_lines_on_windows_and_sh_lines_elsewhere()
    {
        var windows = JsonNode.Parse(CodexMemoryEntries.WithHooks(null, MemoryLinks.Windows, true)!)!["hooks"]!.AsObject();
        var linux = JsonNode.Parse(CodexMemoryEntries.WithHooks(null, MemoryLinks.Linux, true)!)!["hooks"]!.AsObject();

        Assert.Equal(
            ["SessionStart", "UserPromptSubmit", "PreToolUse", "PostToolUse", "PreCompact", "Stop", "Interrupt", "SessionEnd"],
            windows.Select(pair => pair.Key));
        Assert.Equal(
            $"& '{MemoryLinks.Windows.Executable}' --data-dir '{MemoryLinks.Windows.DataDir}' hook --event stop --agent codex",
            (string?)windows["Interrupt"]![0]!["hooks"]![0]!["command"]);
        Assert.StartsWith($"'{MemoryLinks.Linux.Executable}' '--data-dir'",
            (string?)linux["SessionStart"]![0]!["hooks"]![0]!["command"]);
    }

    [Fact]
    public void The_users_hooks_stay_and_removing_takes_only_the_trays()
    {
        const string users = """{ "hooks": { "Stop": [ { "matcher": "", "hooks": [ { "type": "command", "command": "say done" } ] } ] } }""";

        var connected = CodexMemoryEntries.WithHooks(users, MemoryLinks.Windows, true);
        var removed = CodexMemoryEntries.WithHooks(connected, MemoryLinks.Windows, false);

        Assert.Equal(2, JsonNode.Parse(connected!)!["hooks"]!["Stop"]!.AsArray().Count);
        Assert.True(JsonNode.DeepEquals(JsonNode.Parse(users), JsonNode.Parse(removed!)));
        Assert.Same(connected, CodexMemoryEntries.WithHooks(connected, MemoryLinks.Windows, true));
    }

    [Fact]
    public void The_tables_go_to_the_end_of_the_config_and_every_other_line_stays()
    {
        var text = CodexMemoryConfig.With(UserConfig, MemoryLinks.Windows, true, out var foreign)!;

        Assert.False(foreign);
        Assert.StartsWith(UserConfig, text);
        var added = text[UserConfig.Length..];
        Assert.StartsWith("\n[mcp_servers.ai-memory]\n" +
                          $"command = '{MemoryLinks.Windows.Executable}'\n" +
                          $"args = ['mcp-bridge', '--no-session-id', '--data-dir', '{MemoryLinks.Windows.DataDir}']\n" +
                          "default_tools_approval_mode = \"approve\"\n", added);
        Assert.Contains("\n[mcp_servers.ai-memory.tools.memory_delete_page]\napproval_mode = \"prompt\"\n", added);
        Assert.Equal(10, added.Split("approval_mode = \"prompt\"").Length - 1);
        Assert.EndsWith("\n", text);
    }

    [Fact]
    public void Adding_twice_changes_nothing_and_removing_gives_the_config_back()
    {
        var once = CodexMemoryConfig.With(UserConfig, MemoryLinks.Windows, true, out _);

        Assert.Same(once, CodexMemoryConfig.With(once, MemoryLinks.Windows, true, out _));
        Assert.Equal(UserConfig, CodexMemoryConfig.With(once, MemoryLinks.Windows, false, out _));
        Assert.Same(UserConfig, CodexMemoryConfig.With(UserConfig, MemoryLinks.Windows, false, out _));
        Assert.Null(CodexMemoryConfig.With(null, MemoryLinks.Windows, false, out _));
    }

    [Fact]
    public void An_earlier_versions_tables_are_replaced_wherever_they_stand()
    {
        var earlier = CodexMemoryConfig.With("model = \"gpt-6\"\n", MemoryLinks.EarlierWindows, true, out _) +
                      "\n[profiles.fast]\nmodel = \"gpt-6-mini\"\n";

        var upgraded = CodexMemoryConfig.With(earlier, MemoryLinks.Windows, true, out var foreign)!;

        Assert.False(foreign);
        Assert.DoesNotContain("3.6.0", upgraded);
        Assert.Contains("[profiles.fast]\nmodel = \"gpt-6-mini\"\n", upgraded);
        Assert.Single(upgraded.Split('\n'), line => line == "[mcp_servers.ai-memory]");
        Assert.True(upgraded.IndexOf("[profiles.fast]", StringComparison.Ordinal) <
                    upgraded.IndexOf("[mcp_servers.ai-memory]", StringComparison.Ordinal));
    }

    [Fact]
    public void A_table_of_that_name_that_is_the_users_own_is_left_alone()
    {
        const string users = "[mcp_servers.ai-memory]\nurl = \"http://127.0.0.1:49374/mcp\"\n";

        Assert.Same(users, CodexMemoryConfig.With(users, MemoryLinks.Windows, true, out var connecting));
        Assert.True(connecting);
        Assert.Same(users, CodexMemoryConfig.With(users, MemoryLinks.Windows, false, out var removing));
        Assert.True(removing);
    }

    [Fact]
    public void Windows_line_endings_are_kept_and_a_path_with_a_quote_is_written_as_a_basic_string()
    {
        var crlf = CodexMemoryConfig.With("model = \"gpt-6\"\r\n", MemoryLinks.Windows, true, out _)!;
        var quoted = MemoryLinks.Linux with { Executable = "/home/o'neil/memory/3.7.5/ai-memory" };

        Assert.DoesNotContain("\n", crlf.Replace("\r\n", ""));
        Assert.Contains("command = \"/home/o'neil/memory/3.7.5/ai-memory\"",
            CodexMemoryConfig.With(null, quoted, true, out _));
    }
}
