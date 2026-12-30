using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Tests.Services.Memory.Browse;

/// <summary>A page's edited text saved over the version it was made from, with everything else the page carries.</summary>
public sealed class MemoryPageEditorTests
{
    private const string Session = "11111111-2222-4333-8444-555555555555";

    private static readonly StorePath Release = new("default", "acme-site", "imported/claude/release-steps.md");

    private static string Written(string id)
    {
        return Result($$"""{"pages":[{"index":0,"path":"x","page_id":"{{id}}"}],"checkpoint":null}""");
    }

    private static string Result(string text)
    {
        return "{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"content\":[{\"type\":\"text\",\"text\":" +
               JsonSerializer.Serialize(text) + "}]}}";
    }

    [Fact]
    public async Task The_text_goes_over_its_version_with_the_page_s_own_title_kind_and_tags()
    {
        using var temp = new TempDir();
        var store = new FakeStore();
        store.Answers["/mcp"] = Written("i2");
        using var reader = store.Reader(temp);

        var version = await new MemoryPageEditor(reader).SaveAsync(Release, "i1", "Сначала тег.\n", CancellationToken.None);

        Assert.Equal("i2", version);
        var call = JsonNode.Parse(Assert.Single(store.Posted))!["params"]!;
        var page = call["arguments"]!["pages"]![0]!;
        Assert.Equal("memory_write_pages_batch", (string?)call["name"]);
        Assert.Equal(("default", "acme-site"),
            ((string?)call["arguments"]!["workspace"], (string?)call["arguments"]!["project"]));
        Assert.Equal(("imported/claude/release-steps.md", "i1", "Сначала тег.\n"),
            ((string?)page["path"], (string?)page["expected_page_id"], (string?)page["body"]));
        Assert.Equal(("release-steps", "rule", "semantic"),
            ((string?)page["title"], (string?)page["kind"], (string?)page["tier"]));
        Assert.Equal(["claude-memory", "feedback"], page["tags"]!.AsArray().Select(tag => (string)tag!));
        // The store's own marks are not a page's to send.
        Assert.Null(page["generated"]);
    }

    [Fact]
    public async Task A_page_changed_or_removed_since_is_not_written()
    {
        using var temp = new TempDir();
        var store = new FakeStore();
        using var reader = store.Reader(temp);
        var editor = new MemoryPageEditor(reader);

        Assert.Null(await editor.SaveAsync(Release, "older", "text", CancellationToken.None));
        Assert.Null(await editor.SaveAsync(Release with { Path = "gone.md" }, "i1", "text", CancellationToken.None));
        Assert.Empty(store.Posted);

        // Changed between this reading and the write: the store itself refuses.
        store.Answers["/mcp"] = """{"error":{"code":-32600,"message":"no","data":{"reason":"precondition_failed"}}}""";
        Assert.Null(await editor.SaveAsync(Release, "i1", "text", CancellationToken.None));
    }

    [Fact]
    public async Task A_refusal_tells_its_reason_and_the_store_s_own_pages_are_never_written()
    {
        using var temp = new TempDir();
        var store = new FakeStore();
        using var reader = store.Reader(temp);
        var editor = new MemoryPageEditor(reader);

        store.Answers["/mcp"] = Result("page body exceeds the size limit");
        var refused = await Assert.ThrowsAsync<MemoryException>(() =>
            editor.SaveAsync(Release, "i1", "text", CancellationToken.None));
        Assert.Contains("exceeds the size limit", refused.Message, StringComparison.Ordinal);

        store.Posted.Clear();
        await Assert.ThrowsAsync<MemoryException>(() =>
            editor.SaveAsync(Release with { Path = "_lint/report.md" }, "l1", "text", CancellationToken.None));
        Assert.Empty(store.Posted);
    }

    [Fact]
    public async Task A_session_s_summary_is_written_with_its_kind_and_its_writers_are_told_for_the_record()
    {
        using var temp = new TempDir();
        var store = new FakeStore();
        store.Answers["/mcp"] = Written("s2");
        var summary = Release with { Path = $"sessions/{Session}.md" };
        store.Answers[$"/api/v1/workspaces/default/projects/acme-site/history/{summary.Path}?limit={MemoryStoreReader.MaxVersions}"] =
            """
            {"versions":[{"id":"s1","created_at":"2026-12-19T10:00:00Z"},{"id":"s0","created_at":"2026-12-19T09:00:00Z"},
             {"id":"known","created_at":"2026-12-19T08:30:00Z"},
             {"id":"there","created_at":"2026-12-19T08:00:00Z","author":{"username":"agents-tray-build"}}]}
            """;
        using var reader = store.Reader(temp);
        var recorded = new Dictionary<string, MemoryWrite> { ["known"] = new("known", null, null, null) };
        var browser = new MemoryBrowser(reader,
            new MemoryWriters(recorded, new Dictionary<string, string> { [Session] = "codex" }, ["build"]));

        var keep = await browser.WritersToKeepAsync(summary, CancellationToken.None);
        var version = await new MemoryPageEditor(reader).SaveAsync(summary, "s1", "shorter", CancellationToken.None);

        Assert.Equal([new MemoryWrite("s1", AgentKind.Codex, "codex", Session), new MemoryWrite("s0", AgentKind.Codex, "codex", Session)],
            keep);
        Assert.Equal("s2", version);
        var page = JsonNode.Parse(Assert.Single(store.Posted))!["params"]!["arguments"]!["pages"]![0]!;
        Assert.Equal(("session", "shorter"), ((string?)page["kind"], (string?)page["body"]));
        // Any other page tells who wrote it after an edit as before it.
        Assert.Empty(await browser.WritersToKeepAsync(Release, CancellationToken.None));
    }
}
