using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

/// <summary>Editing the open page: what is saved and over which version, a page changed meanwhile, an edit not lost unasked.</summary>
public sealed class MemoryPageEditTests
{
    private static readonly Texts En = Texts.For(Language.En);
    private static readonly DateTimeOffset Day = new(2026, 12, 20, 12, 0, 0, TimeSpan.Zero);
    private static readonly MemoryPageInfo Ports = Page("facts/ports.md");
    private static readonly MemoryPageInfo Zone = Page("facts/zone.md");

    private readonly FakeMemoryBrowserActions _actions = new(En);
    private string _version = "v1";

    private static MemoryPageInfo Page(string path)
    {
        return new MemoryPageInfo("default", "site", path, path, "fact", Day, MemoryWriter.Unknown, Day, MemoryWriter.Unknown);
    }

    private async Task<MemoryBrowserViewModel> OpenedAsync(bool canEdit = true)
    {
        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([Ports, Zone]);
        _actions.Text = _ => Task.FromResult(new MemoryPageText("# Ports\n\n8080", []) { VersionId = _version, CanEdit = canEdit });
        var browser = new MemoryBrowserViewModel(_actions, En, () => Task.CompletedTask);
        await browser.ReadAsync();
        browser.Rows[0].SelectCommand.Execute(null);
        return browser;
    }

    [Fact]
    public async Task A_page_shows_as_markdown_first_and_the_choice_stays_for_the_next_page()
    {
        var browser = await OpenedAsync();
        Assert.True(browser.Open.ShowsMarkdown);
        Assert.Equal(En.MemoryShowSource, browser.Open.ModeText);

        browser.Open.ToggleModeCommand.Execute(null);
        browser.Rows[1].SelectCommand.Execute(null);

        Assert.True(browser.Open.ShowsSource);
        Assert.False(browser.Open.ShowsMarkdown);
    }

    [Fact]
    public async Task A_session_s_summary_is_edited_with_a_note_on_what_becomes_of_the_edit()
    {
        var browser = await OpenedAsync();
        var summary = Page("sessions/s1.md") with { Kind = "session" };
        await browser.Open.ShowAsync(summary);
        Assert.True(browser.Open.CanEdit);
        Assert.False(browser.Open.ShowsSessionNote);

        browser.Open.EditCommand.Execute(null);
        Assert.True(browser.Open.ShowsSessionNote);

        await browser.Open.ShowAsync(Ports);
        browser.Open.EditCommand.Execute(null);
        Assert.False(browser.Open.ShowsSessionNote);
    }

    [Fact]
    public async Task A_save_sends_the_text_with_line_feeds_over_the_version_it_was_made_from()
    {
        var browser = await OpenedAsync();
        var open = browser.Open;
        open.EditCommand.Execute(null);
        Assert.True(open.IsEditing);
        Assert.False(open.ShowsMarkdown);
        // The box gives the same text back with its own line ends: no change yet.
        open.Draft = "# Ports\r\r8080";
        Assert.False(open.CanSave);

        open.Draft = "# Ports\r\r9090";
        Assert.True(open.CanSave);
        open.SaveCommand.Execute(null);

        Assert.Equal([("v1", "# Ports\n\n9090")], _actions.Saves);
        Assert.False(open.IsEditing);
        Assert.Equal("# Ports\n\n9090", open.Body);
        // The list was read again after it.
        Assert.Equal(2, _actions.Queries.Count);
    }

    [Fact]
    public async Task A_page_changed_meanwhile_keeps_the_edit_and_may_be_saved_over()
    {
        var browser = await OpenedAsync();
        var open = browser.Open;
        open.EditCommand.Execute(null);
        open.Draft = "mine";
        _version = "v2";
        _actions.Outcome = version => version == "v2" ? MemorySaveOutcome.Saved : MemorySaveOutcome.Conflict;

        open.SaveCommand.Execute(null);
        Assert.True(open.IsConflict);
        Assert.Equal(En.MemoryEditConflict, open.Error);
        Assert.Equal("mine", open.Draft);

        open.SaveOverCommand.Execute(null);
        Assert.Equal(["v1", "v2"], _actions.Saves.Select(save => save.VersionId));
        Assert.False(open.IsConflict);
        Assert.False(open.IsEditing);
    }

    [Fact]
    public async Task Another_page_opens_over_an_edit_only_when_the_user_lets_it_go()
    {
        var browser = await OpenedAsync();
        browser.Open.EditCommand.Execute(null);
        browser.Open.Draft = "mine";

        browser.Rows[1].SelectCommand.Execute(null);
        Assert.Equal((1, Ports), (_actions.Asked, browser.Open.Page));
        Assert.Equal("mine", browser.Open.Draft);

        _actions.Drops = true;
        browser.Rows[1].SelectCommand.Execute(null);
        Assert.Equal(Zone, browser.Open.Page);
        Assert.False(browser.Open.IsEditing);
    }

    [Fact]
    public async Task A_list_read_again_does_not_touch_the_edit()
    {
        var browser = await OpenedAsync();
        browser.Open.EditCommand.Execute(null);
        browser.Open.Draft = "mine";
        _actions.Pages = _ => Task.FromResult<IReadOnlyList<MemoryPageInfo>>([Ports with { Changed = Day.AddDays(1) }, Zone]);

        await browser.ReadAsync();

        Assert.True(browser.Open.IsEditing);
        Assert.Equal("mine", browser.Open.Draft);
    }

    [Fact]
    public async Task A_page_the_store_writes_itself_offers_no_edit()
    {
        var browser = await OpenedAsync(false);

        Assert.False(browser.Open.CanEdit);
        Assert.True(browser.Open.IsReadOnly);
        browser.Open.EditCommand.Execute(null);
        Assert.False(browser.Open.IsEditing);
    }
}
