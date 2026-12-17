using System.Text.Json.Nodes;
using AgentsTray.Core.Services.Subscriptions.Transfer.Antigravity;
using AgentsTray.Core.Services.Subscriptions.Transfer.Claude;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Core.Services.Subscriptions.Transfer.Stores;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Stores;

/// <summary>MCP servers in a JSON file's <c>mcpServers</c>: Claude Code's and Antigravity's entries.</summary>
public class JsonServersStoreTests
{
    private const string ClaudeConfig = """
        {
          "oauthAccount": { "emailAddress": "user@example.com" },
          "mcpServers": {
            "files": { "type": "stdio", "command": "npx", "args": ["-y", "files"], "env": { "ROOT": "D:\\Projects" } },
            "docs": { "type": "http", "url": "https://mcp.example.com/mcp", "headers": { "X-Team": "docs" }, "oauth": { "clientId": "c1" } },
            "feed": { "type": "sse", "url": "https://mcp.example.com/sse" },
            "socket": { "type": "ws", "url": "wss://mcp.example.com" }
          }
        }
        """;

    private readonly JsonServersStore _claude = new(home => Path.Combine(home, ".claude.json"), new ClaudeServerFormat());

    private readonly JsonServersStore _agy =
        new(home => Path.Combine(home, "config", "mcp_config.json"), new AgyServerFormat());

    [Fact]
    public void Claude_servers_are_read_without_the_kinds_no_other_agent_has()
    {
        using var dir = new TempDir();
        dir.Write(".claude.json", ClaudeConfig);

        var servers = _claude.ReadItems(dir.Path);

        Assert.Equal(["files", "docs", "feed"], servers.Select(server => server.Name));
        Assert.Equal(PortableServerKind.Stdio, servers[0].Kind);
        Assert.Equal("npx", servers[0].Command);
        Assert.Equal(["-y", "files"], servers[0].Arguments);
        Assert.Equal([KeyValuePair.Create("ROOT", @"D:\Projects")], servers[0].Environment);
        Assert.Equal(PortableServerKind.Http, servers[1].Kind);
        Assert.Equal([KeyValuePair.Create("X-Team", "docs")], servers[1].Headers);
        Assert.Equal(["oauth"], servers[1].Extras);
        Assert.Equal(PortableServerKind.Sse, servers[2].Kind);
    }

    [Fact]
    public void Claude_servers_become_antigravity_entries_and_the_rest_is_told()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("claude", ".claude.json"), ClaudeConfig);
        var target = dir.Combine("agy");
        dir.Write(Path.Combine("agy", "config", "mcp_config.json"), "");

        var servers = _claude.ReadItems(dir.Combine("claude"));
        var notes = _agy.Notes(target, servers);
        _agy.WriteItem(target, servers[0]);
        _agy.WriteItem(target, servers[1]);

        Assert.Empty(notes[0]);
        Assert.Equal([new TransferNote(TransferNoteKind.AgentOnlyFields, "oauth")], notes[1]);
        Assert.Equal([new TransferNote(TransferNoteKind.Unsupported)], notes[2]);
        var written = JsonNode.Parse(File.ReadAllText(Path.Combine(target, "config", "mcp_config.json")))!;
        Assert.Equal("""{"command":"npx","args":["-y","files"],"env":{"ROOT":"D:\\Projects"}}""",
            written["mcpServers"]!["files"]!.ToJsonString());
        Assert.Equal("""{"serverUrl":"https://mcp.example.com/mcp","headers":{"X-Team":"docs"}}""",
            written["mcpServers"]!["docs"]!.ToJsonString());
        Assert.True(_agy.HoldsItem(target, servers[0]));
    }

    [Fact]
    public void An_antigravity_server_becomes_a_claude_entry_and_the_file_keeps_the_rest()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("agy", "config", "mcp_config.json"),
            """{ "mcpServers": { "docs": { "serverUrl": "https://mcp.example.com/mcp", "disabled": false } } }""");
        var target = dir.Combine("claude");
        dir.Write(Path.Combine("claude", ".claude.json"), ClaudeConfig);
        var backup = dir.Combine("backup");

        var server = Assert.Single(_agy.ReadItems(dir.Combine("agy")));
        Assert.True(_claude.Has(target, "docs"));
        Assert.False(_claude.HoldsItem(target, server));
        _claude.BackUp(target, "docs", backup);
        _claude.WriteItem(target, server);

        var written = JsonNode.Parse(File.ReadAllText(Path.Combine(target, ".claude.json")))!;
        Assert.Equal("user@example.com", written["oauthAccount"]!["emailAddress"]!.GetValue<string>());
        Assert.Equal("""{"type":"http","url":"https://mcp.example.com/mcp"}""",
            written["mcpServers"]!["docs"]!.ToJsonString());
        Assert.NotNull(written["mcpServers"]!["files"]);
        Assert.NotNull(written["mcpServers"]!["socket"]);
        Assert.Contains("\"clientId\": \"c1\"",
            File.ReadAllText(Path.Combine(backup, ".claude.json.mcpServers.docs.json")));
    }

    [Fact]
    public void A_server_of_the_same_agent_is_written_as_it_was()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("one", ".claude.json"), ClaudeConfig);
        var docs = _claude.ReadItems(dir.Combine("one"))[1];

        _claude.WriteItem(dir.Combine("two"), docs);

        var written = JsonNode.Parse(File.ReadAllText(dir.Combine("two", ".claude.json")))!;
        Assert.Equal("c1", written["mcpServers"]!["docs"]!["oauth"]!["clientId"]!.GetValue<string>());
        Assert.Equal([[]], _claude.Notes(dir.Combine("two"), [docs]));
    }

    [Fact]
    public void A_file_that_is_not_json_is_an_error()
    {
        using var dir = new TempDir();
        dir.Write(".claude.json", "{ broken");

        Assert.Throws<IOException>(() => _claude.ReadItems(dir.Path));
    }
}
