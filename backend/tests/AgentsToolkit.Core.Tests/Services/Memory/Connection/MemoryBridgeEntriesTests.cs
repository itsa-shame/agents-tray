using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Memory.Connection.Antigravity;
using AgentsToolkit.Core.Services.Memory.Connection.Claude;
using AgentsToolkit.Core.Services.Memory.Connection.Codex;

namespace AgentsToolkit.Core.Tests.Services.Memory.Connection;

/// <summary>
///     The agents' MCP entries where the tray's CLI records who writes: the CLI is the command, the store's bridge its
///     arguments; the entry is known as the tray's, taken over from the plain bridge and removed.
/// </summary>
public sealed class MemoryBridgeEntriesTests
{
    private const string Cli = @"C:\Users\user\AppData\Local\Programs\Agents Toolkit\agents-toolkit-cli.exe";

    private static readonly MemoryLink Recorded = MemoryLinks.Windows with { Cli = Cli, AccountId = "work" };

    private static string[] Bridge(string agent, bool sessionAware)
    {
        return
        [
            "memory-bridge", "--agent", agent, "--account", "work", "--", MemoryLinks.Windows.Executable,
            .. MemoryLinks.Windows.BridgeArguments(sessionAware)
        ];
    }

    [Fact]
    public void Claude_s_entry_goes_through_the_cli_replaces_the_plain_one_and_is_removed()
    {
        var plain = ClaudeMemoryEntries.WithServer("{}", MemoryLinks.Windows, true, out _);

        var recorded = ClaudeMemoryEntries.WithServer(plain, Recorded, true, out var foreign);

        var entry = JsonNode.Parse(recorded!)!["mcpServers"]!["ai-memory"]!;
        Assert.False(foreign);
        Assert.Equal(Cli, (string?)entry["command"]);
        Assert.Equal(Bridge("claude", true), entry["args"]!.AsArray().Select(argument => (string)argument!));
        Assert.Same(recorded, ClaudeMemoryEntries.WithServer(recorded, Recorded, true, out _));
        var removed = ClaudeMemoryEntries.WithServer(recorded, Recorded, false, out foreign);
        Assert.False(foreign);
        Assert.Null(JsonNode.Parse(removed!)!["mcpServers"]!["ai-memory"]);
    }

    [Fact]
    public void Antigravity_s_entry_goes_through_the_cli()
    {
        var text = AgyMemoryEntries.WithServer("{}", Recorded, true, out _);

        var entry = JsonNode.Parse(text!)!["mcpServers"]!["ai-memory"]!;
        Assert.Equal(Cli, (string?)entry["command"]);
        Assert.Equal(Bridge("antigravity", false), entry["args"]!.AsArray().Select(argument => (string)argument!));
    }

    [Fact]
    public void Codex_s_table_goes_through_the_cli_and_is_removed()
    {
        var plain = CodexMemoryConfig.With("model = \"m\"\n", MemoryLinks.Windows, true, out _);

        var recorded = CodexMemoryConfig.With(plain, Recorded, true, out var foreign);

        Assert.False(foreign);
        Assert.Contains($"command = '{Cli}'", recorded, StringComparison.Ordinal);
        Assert.Contains("args = [" + string.Join(", ", Bridge("codex", false).Select(text => $"'{text}'")) + "]", recorded,
            StringComparison.Ordinal);
        Assert.Equal("model = \"m\"\n", CodexMemoryConfig.With(recorded, Recorded, false, out _));
    }
}
