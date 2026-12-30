using System.Globalization;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Tests.Services.Memory.Browse;

/// <summary>The memory's browser over a played store: the list with who wrote what, the search, a page and a version.</summary>
public sealed class MemoryBrowserTests
{
    private const string Session = "11111111-2222-4333-8444-555555555555";

    private static readonly MemoryWriters Writers = new(
        new Dictionary<string, MemoryWrite> { ["v1"] = new("v1", AgentKind.Claude, "work", "aaaa") },
        new Dictionary<string, string> { [Session] = "codex" }, ["build"]);

    [Fact]
    public async Task The_list_tells_who_added_and_who_changed_each_page_and_when()
    {
        using var temp = new TempDir();
        using var reader = new FakeStore().Reader(temp);

        var pages = await new MemoryBrowser(reader, Writers).PagesAsync(null, CancellationToken.None);

        // The last changed first; the page that went away meanwhile is left out.
        Assert.Equal(["facts/ports.md", $"sessions/{Session}.md", "imported/claude/release-steps.md", "_lint/report.md"],
            pages.Select(page => page.Path));
        var ports = pages[0];
        Assert.Equal(("default", "acme-site", "Порты стенда", "fact", 2),
            (ports.Workspace, ports.Project, ports.Title, ports.Kind, ports.Versions));
        Assert.Equal(DateTimeOffset.Parse("2026-12-20T10:00:00Z", CultureInfo.InvariantCulture), ports.Added);
        Assert.Equal(DateTimeOffset.Parse("2026-12-21T09:30:00Z", CultureInfo.InvariantCulture), ports.Changed);
        Assert.Equal(new MemoryWriter(MemoryWriterKind.Agent)
            { Agent = AgentKind.Claude, AccountId = "work", SessionId = "aaaa" }, ports.AddedBy);
        Assert.Equal(new MemoryWriter(MemoryWriterKind.Agent) { MachineId = "build" }, ports.ChangedBy);
        Assert.Equal(new MemoryWriter(MemoryWriterKind.Agent)
            { Agent = AgentKind.Codex, AccountId = "codex", SessionId = Session }, pages[1].AddedBy);
        Assert.Equal(new MemoryWriter(MemoryWriterKind.Import) { Agent = AgentKind.Claude }, pages[2].ChangedBy);
        Assert.Equal(new MemoryWriter(MemoryWriterKind.Store), pages[3].ChangedBy);
        Assert.All(pages, page => Assert.Null(page.Snippet));
    }

    [Fact]
    public async Task A_write_nobody_recorded_is_told_as_unknown()
    {
        using var temp = new TempDir();
        using var reader = new FakeStore().Reader(temp);
        var writers = new MemoryWriters(new Dictionary<string, MemoryWrite>(), new Dictionary<string, string>(), []);

        var pages = await new MemoryBrowser(reader, writers).PagesAsync("ports.md", CancellationToken.None);

        Assert.Equal(MemoryWriter.Unknown, Assert.Single(pages).AddedBy);
    }

    [Theory]
    [InlineData("8080", "facts/ports.md")]
    [InlineData("стенд ОТВЕЧ", "facts/ports.md")]
    [InlineData("release", "imported/claude/release-steps.md")]
    [InlineData("acme LINT", "_lint/report.md")]
    public async Task A_search_finds_every_word_in_the_title_the_text_the_project_or_the_path(string query, string path)
    {
        using var temp = new TempDir();
        using var reader = new FakeStore().Reader(temp);

        var pages = await new MemoryBrowser(reader, Writers).PagesAsync(query, CancellationToken.None);

        Assert.Equal(path, Assert.Single(pages).Path);
    }

    [Fact]
    public async Task A_search_shows_the_text_around_the_match()
    {
        using var temp = new TempDir();
        using var reader = new FakeStore().Reader(temp);
        var browser = new MemoryBrowser(reader, Writers);

        Assert.Equal("The site listens on 8080. Стенд отвечает на 9090.",
            Assert.Single(await browser.PagesAsync("listens", CancellationToken.None)).Snippet);
        // Found by its title alone: the text has nothing to show.
        Assert.Null(Assert.Single(await browser.PagesAsync("Порты", CancellationToken.None)).Snippet);
        Assert.Empty(await browser.PagesAsync("listens nowhere", CancellationToken.None));
    }

    [Fact]
    public async Task A_page_comes_with_its_versions_and_a_version_with_what_it_changed()
    {
        using var temp = new TempDir();
        using var reader = new FakeStore().Reader(temp);
        var browser = new MemoryBrowser(reader, Writers);

        var page = await browser.PageAsync(FakeStore.Ports, CancellationToken.None);
        var changed = await browser.DiffAsync(FakeStore.Ports, "v2", CancellationToken.None);

        Assert.StartsWith("The site listens", page!.Body, StringComparison.Ordinal);
        Assert.Equal([("v2", "build", 52), ("v1", null, 25)],
            page.Versions.Select(version => (version.Id, version.Writer.MachineId, version.Characters)));
        Assert.Equal(AgentKind.Claude, page.Versions[1].Writer.Agent);
        Assert.Equal([
            new MemoryDiffLine(MemoryDiffLineKind.Context, "The site"), new MemoryDiffLine(MemoryDiffLineKind.Removed, "old"),
            new MemoryDiffLine(MemoryDiffLineKind.Added, "new"), new MemoryDiffLine(MemoryDiffLineKind.Gap, ""),
            new MemoryDiffLine(MemoryDiffLineKind.Added, "last")
        ], changed);
        // The first version has nothing before it, and a page that is gone is none.
        Assert.Empty(await browser.DiffAsync(FakeStore.Ports, "v1", CancellationToken.None));
        Assert.Null(await browser.PageAsync(FakeStore.Ports with { Path = "gone.md" }, CancellationToken.None));
    }

    [Fact]
    public async Task A_store_that_refuses_or_answers_no_json_is_a_failure_with_its_reason()
    {
        using var temp = new TempDir();
        var store = new FakeStore();
        store.Answers["/api/v1/projects"] = "<html>";
        using var reader = store.Reader(temp);

        await Assert.ThrowsAsync<MemoryException>(() => reader.PathsAsync(CancellationToken.None));

        File.WriteAllText(temp.Combine("data", "auth-tokens", "default"), "another");
        using var refused = new MemoryStoreReader("http://127.0.0.1:49374", temp.Combine("data"), new FakeStore());
        var error = await Assert.ThrowsAsync<MemoryException>(() => refused.PathsAsync(CancellationToken.None));
        Assert.Contains("401", error.Message, StringComparison.Ordinal);

        Assert.Throws<MemoryException>(() => new MemoryStoreReader("http://127.0.0.1:1", temp.Combine("nowhere")));
    }
}
