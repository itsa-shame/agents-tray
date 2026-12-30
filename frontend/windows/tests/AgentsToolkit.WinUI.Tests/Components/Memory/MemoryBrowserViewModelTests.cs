using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Components.Memory.Models;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

/// <summary>The memory browser: the list with who and when, the search, the filters, the order, the open page.</summary>
public sealed class MemoryBrowserViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly DateTimeOffset Day = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);

    private static readonly MemoryWriter Claude = new(MemoryWriterKind.Agent)
        { Agent = AgentKind.Claude, AccountId = "work", SessionId = "s1" };

    private static readonly MemoryWriter Codex = new(MemoryWriterKind.Agent) { Agent = AgentKind.Codex, MachineId = "build" };
    private static readonly MemoryWriter Import = new(MemoryWriterKind.Import) { Agent = AgentKind.Claude };

    private static readonly MemoryPageInfo Ports = new("default", "site", "facts/ports.md", "Ports", "fact", Day, Claude,
        Day.AddDays(3), Codex) { Versions = 2 };

    private static readonly MemoryPageInfo Style = new("default", MemoryImportGroup.AllProjects, "imported/claude/a.md",
        "a style", "rule", Day.AddDays(1), Import, Day.AddDays(1), Import);

    private static readonly MemoryPageInfo Zone = new("default", "api", "facts/zone.md", "Zone", "fact", Day.AddDays(2),
        MemoryWriter.Unknown, Day.AddDays(2), MemoryWriter.Unknown);

    private readonly FakeMemoryBrowserActions _actions = new(En);

    private MemoryBrowserViewModel Browser(params MemoryPageInfo[] pages)
    {
        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>(pages);
        return new MemoryBrowserViewModel(_actions, En, () => Task.CompletedTask);
    }

    private static string[] Titles(MemoryBrowserViewModel browser)
    {
        return browser.Rows.Select(row => row.Title).ToArray();
    }

    [Fact]
    public async Task The_list_shows_who_wrote_each_page_last_and_when_the_newest_first()
    {
        var browser = Browser(Style, Ports, Zone);

        await browser.ReadAsync();

        Assert.Equal(["Ports", "Zone", "a style"], Titles(browser));
        Assert.Equal($"changed {MemoryWords.When(Ports.Changed)} · Codex · server build-box", browser.Rows[0].Written);
        Assert.Equal($"added {MemoryWords.When(Zone.Added)} · author not recorded", browser.Rows[1].Written);
        Assert.Equal($"added {MemoryWords.When(Style.Added)} · import of Claude's notes", browser.Rows[2].Written);
        Assert.Equal("all projects · rule", browser.Rows[2].Place);
        Assert.Equal("3 of 3 pages", browser.CountText);
        Assert.False(browser.IsEmpty);
        Assert.False(browser.IsReading);
    }

    [Fact]
    public async Task The_store_s_own_reports_are_listed_and_counted_only_when_asked_for()
    {
        var store = new MemoryWriter(MemoryWriterKind.Store);
        var report = new MemoryPageInfo("default", "lab", "_lint/report.md", "Lint report", "lint-report", Day, store,
            Day.AddDays(5), store) { Versions = 5 };
        var browser = Browser(Style, report, Ports);

        await browser.ReadAsync();
        Assert.False(browser.ShowsUpkeep);
        Assert.Equal(["Ports", "a style"], Titles(browser));
        Assert.Equal("2 of 2 pages", browser.CountText);
        Assert.DoesNotContain("lab", browser.Projects.Select(option => option.Value));

        browser.ToggleUpkeepCommand.Execute(null);
        Assert.True(browser.ShowsUpkeep);
        Assert.Equal(["Lint report", "Ports", "a style"], Titles(browser));
        Assert.Equal("3 of 3 pages", browser.CountText);
        Assert.Contains("lab", browser.Projects.Select(option => option.Value));

        browser.ToggleUpkeepCommand.Execute(null);
        Assert.Equal(["Ports", "a style"], Titles(browser));
    }

    [Fact]
    public async Task The_order_follows_the_choice_and_its_direction()
    {
        var browser = Browser(Style, Ports, Zone);
        await browser.ReadAsync();

        browser.ChooseSortCommand.Execute(MemorySort.Title);
        Assert.Equal(["a style", "Ports", "Zone"], Titles(browser));
        browser.TurnCommand.Execute(null);
        Assert.Equal(["Zone", "Ports", "a style"], Titles(browser));
        browser.ChooseSortCommand.Execute(MemorySort.Added);
        Assert.True(browser.IsDescending);
        Assert.Equal(["Zone", "a style", "Ports"], Titles(browser));
        browser.ChooseSortCommand.Execute(MemorySort.Project);
        Assert.Equal(["a style", "Zone", "Ports"], Titles(browser));
        browser.ChooseSortCommand.Execute(MemorySort.Writer);
        Assert.Equal(["Zone", "Ports", "a style"], Titles(browser));
    }

    [Fact]
    public async Task The_filters_narrow_by_project_type_and_anyone_who_wrote_the_page()
    {
        var browser = Browser(Style, Ports, Zone);
        await browser.ReadAsync();

        // Added by Claude, changed by Codex since: found under both.
        Assert.Contains("Claude · WORK", browser.Writers.Select(option => option.Text));
        browser.ChooseWriterCommand.Execute("Claude · WORK");
        Assert.Equal(["Ports"], Titles(browser));
        Assert.Equal("1 of 3 pages", browser.CountText);

        browser.ChooseProjectCommand.Execute("api");
        Assert.Equal(En.MemoryBrowserNoMatch, browser.EmptyText);

        browser.ChooseWriterCommand.Execute("");
        Assert.Equal(["Zone"], Titles(browser));
        browser.ChooseProjectCommand.Execute("");
        browser.ChooseKindCommand.Execute("fact");
        Assert.Equal(["Ports", "Zone"], Titles(browser));
    }

    [Fact]
    public async Task Typing_searches_once_for_the_last_words_and_keeps_how_many_pages_there_are()
    {
        var typing = new TaskCompletionSource();
        _actions.Pages = query => Task.FromResult<IReadOnlyList<MemoryPageInfo>>(
            query.Length == 0 ? [Ports, Style, Zone] : [Zone with { Snippet = "the zone" }]);
        var browser = new MemoryBrowserViewModel(_actions, En, () => typing.Task);
        await browser.ReadAsync();

        browser.Query = "zo";
        browser.Query = "zone ";
        typing.SetResult();
        await Task.Yield();

        Assert.Equal(["", "zone"], _actions.Queries);
        Assert.Equal("the zone", Assert.Single(browser.Rows).Snippet);
        Assert.Equal("1 of 3 pages", browser.CountText);
    }

    [Fact]
    public async Task An_answer_that_comes_after_a_later_reading_s_is_dropped()
    {
        var first = new TaskCompletionSource<IReadOnlyList<MemoryPageInfo>>();
        var browser = Browser();
        _actions.Pages = _ => first.Task;
        var slow = browser.ReadAsync();
        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([Zone]);
        await browser.ReadAsync();

        first.SetResult([Ports]);
        await slow;

        Assert.Equal(["Zone"], Titles(browser));
    }

    [Fact]
    public async Task A_refusal_is_told_the_rows_stay_and_the_next_reading_clears_it()
    {
        var browser = Browser(Zone);
        await browser.ReadAsync();
        _actions.Pages = _ => Task.FromException<IReadOnlyList<MemoryPageInfo>>(FakeMemoryBrowserActions.Refusal);

        await browser.ReadAsync();
        Assert.Contains("the store is off", browser.Error, StringComparison.Ordinal);
        Assert.Single(browser.Rows);

        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([]);
        await browser.ReadAsync();
        Assert.False(browser.HasError);
        Assert.Equal(En.MemoryBrowserEmpty, browser.EmptyText);
    }

    [Fact]
    public async Task The_same_pages_read_again_keep_their_rows_and_a_changed_open_page_is_read_anew()
    {
        var browser = Browser(Zone);
        await browser.ReadAsync();
        var row = browser.Rows[0];
        row.SelectCommand.Execute(null);

        await browser.ReadAsync();
        Assert.Same(row, browser.Rows[0]);

        var changed = Zone with { Changed = Zone.Changed.AddHours(1), ChangedBy = Claude, Versions = 2 };
        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([changed]);
        await browser.ReadAsync();
        Assert.True(browser.Rows[0].IsSelected);
        Assert.Equal(changed, browser.Open.Page);
    }

    [Fact]
    public async Task A_page_opens_with_its_facts_text_and_versions_and_a_version_shows_what_it_changed()
    {
        _actions.Text = page => Task.FromResult(page == Ports
            ? new MemoryPageText("The text",
                [new MemoryPageVersion("v2", Ports.Changed, Codex, 8), new MemoryPageVersion("v1", Ports.Added, Claude, 4)])
            : new MemoryPageText("text of " + page.Path, [new MemoryPageVersion("z1", page.Added, page.AddedBy, 4)]));
        _actions.Diff = [new MemoryDiffLine(MemoryDiffLineKind.Removed, "old"), new MemoryDiffLine(MemoryDiffLineKind.Added, "new")];
        var browser = Browser(Ports, Zone);
        await browser.ReadAsync();
        Assert.True(browser.Open.IsNone);

        browser.Rows[0].SelectCommand.Execute(null);

        var open = browser.Open;
        Assert.Equal(("Ports", "site", "fact", "facts/ports.md", "s1"),
            (open.Title, open.ProjectText, open.KindText, open.PathText, open.SessionText));
        Assert.Equal($"{MemoryWords.When(Ports.Added)} · Claude · WORK", open.AddedText);
        Assert.Equal($"{MemoryWords.When(Ports.Changed)} · Codex · server build-box", open.ChangedText);
        Assert.Equal("The text", open.Body);
        Assert.Equal(["memory-version:now", "memory-version:v2", "memory-version:v1"],
            open.Versions.Select(version => version.AutomationId));

        open.Versions[1].SelectCommand.Execute(null);
        Assert.True(open.ShowsDiff);
        Assert.False(open.ShowsBody);
        Assert.Equal(["− old", "+ new"], open.Diff.Select(line => line.Text));
        Assert.Equal(["v2"], _actions.Versions);

        _actions.Diff = [];
        open.Versions[2].SelectCommand.Execute(null);
        Assert.True(open.IsDiffEmpty);
        open.Versions[0].SelectCommand.Execute(null);
        Assert.True(open.ShowsBody);

        // A page written once: no list of versions and no second line of facts.
        browser.Rows[1].SelectCommand.Execute(null);
        Assert.False(open.HasVersions);
        Assert.False(open.IsChanged);
        Assert.Equal("text of facts/zone.md", open.Body);
    }

    [Fact]
    public void A_writer_is_worded_by_what_is_known_of_it()
    {
        Assert.Equal("Claude · gone", _actions.MemoryWriterName(Claude with { AccountId = "gone" }));
        Assert.Equal("Agent · server build-box", _actions.MemoryWriterName(Codex with { Agent = null }));
        Assert.Equal("Codex", _actions.MemoryWriterName(Codex with { MachineId = null }));
        Assert.Equal("the store's upkeep", _actions.MemoryWriterName(new MemoryWriter(MemoryWriterKind.Store)));
    }
}
