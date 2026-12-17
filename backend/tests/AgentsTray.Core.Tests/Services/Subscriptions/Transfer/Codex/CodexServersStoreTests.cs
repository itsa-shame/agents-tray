using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;
using AgentsTray.Core.Services.Subscriptions.Transfer.Models;
using AgentsTray.Domain.Transfer;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Codex;

/// <summary>The MCP servers of a Codex config.toml, read and replaced by whole tables.</summary>
public class CodexServersStoreTests
{
    /// <summary>With the line ends of Linux whatever the checkout's are.</summary>
    private static readonly string Config = """
        model = "gpt-5"

        [mcp_servers.docs]
        command = "npx"
        args = ["-y", "docs-server"]
        startup_timeout_sec = 20

        [mcp_servers.docs.env]
        API_KEY = "k1"

        [mcp_servers.docs.tools.search]
        approval_mode = "approve"

        [projects.'D:\Projects\site']
        trust_level = "trusted"

        [mcp_servers."remote one"]
        url = "https://mcp.example.com/mcp"
        http_headers = { "X-Team" = "docs" }
        bearer_token_env_var = "REMOTE_TOKEN"
        """.Replace("\r\n", "\n");

    private readonly CodexServersStore _store = new();

    [Fact]
    public void Servers_are_read_with_what_is_not_carried_named()
    {
        using var dir = new TempDir();
        dir.Write("config.toml", Config);

        var servers = _store.ReadItems(dir.Path);

        Assert.Equal(["docs", "remote one"], servers.Select(server => server.Name));
        var docs = servers[0];
        Assert.Equal(PortableServerKind.Stdio, docs.Kind);
        Assert.Equal("npx", docs.Command);
        Assert.Equal(["-y", "docs-server"], docs.Arguments);
        Assert.Equal([KeyValuePair.Create("API_KEY", "k1")], docs.Environment);
        Assert.Equal(["startup_timeout_sec", "tools"], docs.Extras);
        var remote = servers[1];
        Assert.Equal(PortableServerKind.Http, remote.Kind);
        Assert.Equal("https://mcp.example.com/mcp", remote.Url);
        Assert.Equal([KeyValuePair.Create("X-Team", "docs")], remote.Headers);
        Assert.Equal(["bearer_token_env_var"], remote.Extras);
    }

    [Fact]
    public void No_file_has_no_servers()
    {
        using var dir = new TempDir();

        Assert.Empty(_store.ReadItems(dir.Path));
        Assert.False(_store.Has(dir.Path, "docs"));
    }

    [Fact]
    public void A_server_from_another_agent_is_one_table_after_the_rest()
    {
        using var dir = new TempDir();
        dir.Write("config.toml", "model = \"gpt-5\"\n");
        var server = new PortableServer("files", PortableServerKind.Stdio)
        {
            Command = @"C:\Tools\files.exe",
            Arguments = ["--root", "D:\\Projects"],
            Environment = [KeyValuePair.Create("MODE", "ro")]
        };

        _store.WriteItem(dir.Path, server);

        Assert.Equal(
            "model = \"gpt-5\"\n\n[mcp_servers.files]\ncommand = 'C:\\Tools\\files.exe'\n" +
            "args = ['--root', 'D:\\Projects']\nenv = { MODE = 'ro' }\n",
            File.ReadAllText(dir.Combine("config.toml")));
        Assert.True(_store.HoldsItem(dir.Path, server));
        var read = Assert.Single(_store.ReadItems(dir.Path));
        Assert.Equal(server.Command, read.Command);
        Assert.Equal(server.Arguments, read.Arguments);
        Assert.Equal(server.Environment, read.Environment);
    }

    [Fact]
    public void A_replaced_server_loses_all_its_tables_and_the_other_lines_stay()
    {
        using var dir = new TempDir();
        dir.Write("config.toml", Config);
        var server = new PortableServer("docs", PortableServerKind.Http)
        {
            Url = "https://docs.example.com/mcp",
            Headers = [KeyValuePair.Create("X Key", "it's")]
        };
        var backup = dir.Combine("backup");

        Assert.False(_store.HoldsItem(dir.Path, server));
        _store.BackUp(dir.Path, "docs", backup);
        _store.WriteItem(dir.Path, server);

        var text = File.ReadAllText(dir.Combine("config.toml"));
        Assert.DoesNotContain("docs-server", text);
        Assert.DoesNotContain("[mcp_servers.docs.env]", text);
        Assert.DoesNotContain("[mcp_servers.docs.tools.search]", text);
        Assert.Contains("[projects.'D:\\Projects\\site']\ntrust_level = \"trusted\"", text);
        Assert.Contains("[mcp_servers.\"remote one\"]", text);
        Assert.EndsWith(
            "\n[mcp_servers.docs]\nurl = 'https://docs.example.com/mcp'\nhttp_headers = { 'X Key' = \"it's\" }\n", text);
        Assert.Contains("[mcp_servers.docs.env]\nAPI_KEY = \"k1\"",
            File.ReadAllText(Path.Combine(backup, "config.toml.mcp_servers.docs.toml")));
    }

    [Fact]
    public void A_server_from_a_codex_folder_is_written_as_it_was()
    {
        using var dir = new TempDir();
        dir.Write(Path.Combine("source", "config.toml"), Config);
        var docs = _store.ReadItems(dir.Combine("source"))[0];

        _store.WriteItem(dir.Combine("target"), docs);

        var text = File.ReadAllText(dir.Combine("target", "config.toml"));
        Assert.Contains("startup_timeout_sec = 20", text);
        Assert.Contains("[mcp_servers.docs.tools.search]", text);
        Assert.True(_store.HoldsItem(dir.Combine("target"), docs));
        Assert.Equal([[]], _store.Notes(dir.Combine("target"), [docs]));
    }

    [Fact]
    public void The_notes_name_what_is_not_carried_and_refuse_sse()
    {
        using var dir = new TempDir();
        var withExtras = new PortableServer("a", PortableServerKind.Stdio) { Command = "x", Extras = ["oauth", "timeout"] };
        var sse = new PortableServer("b", PortableServerKind.Sse) { Url = "https://example.com/sse" };

        var notes = _store.Notes(dir.Path, [withExtras, sse]);

        Assert.Equal([new TransferNote(TransferNoteKind.AgentOnlyFields, "oauth, timeout")], notes[0]);
        Assert.Equal([new TransferNote(TransferNoteKind.Unsupported)], notes[1]);
    }

    [Fact]
    public void A_table_that_is_not_understood_is_an_error_that_names_the_server()
    {
        using var dir = new TempDir();
        dir.Write("config.toml", "[mcp_servers.odd]\ncommand = \"\"\"\nx\n\"\"\"\n");

        var error = Assert.Throws<IOException>(() => _store.ReadItems(dir.Path));

        Assert.Contains("'odd'", error.Message);
    }

    [Fact]
    public void Line_ends_of_the_file_are_kept()
    {
        using var dir = new TempDir();
        dir.Write("config.toml", "model = \"gpt-5\"\r\n");

        _store.WriteItem(dir.Path, new PortableServer("s", PortableServerKind.Stdio) { Command = "x" });

        Assert.Equal("model = \"gpt-5\"\r\n\r\n[mcp_servers.s]\r\ncommand = 'x'\r\n",
            File.ReadAllText(dir.Combine("config.toml")));
    }
}
