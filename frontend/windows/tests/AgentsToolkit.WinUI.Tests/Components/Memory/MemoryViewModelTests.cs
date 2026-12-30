using AgentsToolkit.Protocol;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

public class MemoryViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly MemoryInfo Running = new("3.7.5")
    {
        Enabled = true,
        State = MemoryState.Running,
        Installed = true,
        Executable = @"C:\Users\user\AppData\Local\AgentsToolkit\memory\3.7.5\ai-memory.exe",
        DataFolder = @"C:\Users\user\AppData\Local\AgentsToolkit\memory\data",
        Url = "http://127.0.0.1:49374",
        DataBytes = 1_200_000
    };

    private readonly FakeMemoryActions _actions = new();

    /// <summary>The sheets the page opened, in order.</summary>
    private readonly List<SheetViewModel> _sheets = [];

    private MemoryViewModel Page()
    {
        return new MemoryViewModel(_actions, En, _sheets.Add);
    }

    [Fact]
    public void Nothing_shows_before_the_facts_are_read_and_off_reads_as_off()
    {
        var page = Page();
        Assert.False(page.HasInfo);
        Assert.False(page.CanToggle);

        page.Show(new MemoryInfo("3.7.5") { Executable = @"C:\memory\3.7.5\ai-memory.exe" });

        Assert.True(page.HasInfo);
        Assert.True(page.CanToggle);
        Assert.False(page.IsEnabled);
        Assert.Equal(En.MemoryStateOff, page.StateText);
        Assert.Equal(StateLevel.Normal, page.StateLevel);
        Assert.Equal(Texts.Fill(En.MemoryNotDownloaded, "3.7.5"), page.VersionText);
        Assert.False(page.HasAddress);
        Assert.False(page.HasError);
        Assert.False(page.IsDownloading);
        Assert.False(page.CanRetry);
    }

    [Fact]
    public void A_running_store_shows_its_facts_and_keeps_its_size_when_a_change_brings_none()
    {
        var page = Page();

        page.Show(Running);

        Assert.True(page.IsEnabled);
        Assert.Equal(En.MemoryStateRunning, page.StateText);
        Assert.Equal("3.7.5", page.VersionText);
        Assert.Equal(Running.Executable, page.ProgramText);
        Assert.Equal(Running.DataFolder, page.DataFolderText);
        Assert.Equal("http://127.0.0.1:49374", page.AddressText);
        Assert.True(page.HasAddress);
        Assert.Equal("1.2 MB", page.SizeText);

        page.Show(Running with { DataBytes = null });

        Assert.Equal("1.2 MB", page.SizeText);
    }

    [Fact]
    public void A_download_shows_how_far_it_is()
    {
        var page = Page();

        page.Show(new MemoryInfo("3.7.5") { Enabled = true, State = MemoryState.Downloading });
        Assert.True(page.IsDownloading);
        Assert.Equal(En.MemoryStateDownloading, page.StateText);
        Assert.Equal(0, page.Percent);
        Assert.Equal(StateLevel.Busy, page.StateLevel);

        page.Show(new MemoryInfo("3.7.5")
        {
            Enabled = true, State = MemoryState.Downloading, DownloadedBytes = 15_000_000, DownloadBytes = 30_000_000
        });

        Assert.Equal(Texts.Fill(En.MemoryStateDownloadingOf, "15 MB", "30 MB"), page.StateText);
        Assert.Equal(50, page.Percent);
    }

    [Fact]
    public void A_failure_is_worded_by_its_problem_with_the_stores_words_and_can_be_tried_again()
    {
        var page = Page();

        page.Show(new MemoryInfo("3.7.5")
        {
            Enabled = true, State = MemoryState.Failed, Problem = MemoryProblem.HashMismatch,
            Error = "the archive is not the pinned one\n"
        });

        Assert.Equal(En.MemoryStateFailed, page.StateText);
        Assert.Equal(StateLevel.Critical, page.StateLevel);
        Assert.Equal($"{En.MemoryProblemHashMismatch} the archive is not the pinned one", page.Error);
        Assert.True(page.CanRetry);

        page.RetryCommand.Execute(null);

        Assert.Equal([true], _actions.Asked);
        Assert.False(page.HasError);
    }

    [Fact]
    public async Task The_switch_asks_the_backend_and_shows_its_answer()
    {
        var page = Page();
        await page.ReadAsync();

        await page.SetEnabledAsync(true);

        Assert.Equal([true], _actions.Asked);
        Assert.True(page.IsEnabled);
        Assert.True(page.IsDownloading);

        page.ToggleCommand.Execute(null);

        Assert.Equal([true, false], _actions.Asked);
        Assert.False(page.IsEnabled);
    }

    [Fact]
    public async Task A_refused_switch_or_read_is_told_on_the_page_and_the_switch_stays()
    {
        var page = Page();
        await page.ReadAsync();
        _actions.Answer = _ => null;

        await page.SetEnabledAsync(true);

        Assert.False(page.IsEnabled);
        Assert.Equal($"{En.ActionError}: the disk is full", page.Error);
        Assert.True(page.CanToggle);

        _actions.Info = null;
        await page.ReadAsync();
        Assert.Equal($"{En.ActionError}: no answer", page.Error);
    }

    [Fact]
    public async Task Clean_all_is_offered_for_an_installed_store_empties_it_and_forgets_what_was_found()
    {
        var page = Page();
        page.Show(new MemoryInfo("3.7.5"));
        Assert.False(page.ShowClean);
        page.Show(Running);
        Assert.True(page.ShowClean);
        Assert.True(page.CanClean);
        _actions.Groups = [new MemoryImportGroup(AgentKind.Claude, "acme-site", "feedback", 3, 2)];
        await page.Import.FindAsync();
        Assert.True(page.Import.HasRows);

        await page.CleanAsync();

        Assert.Equal(1, _actions.Cleans);
        Assert.Equal(En.MemoryCleaned, page.Cleaned);
        Assert.False(page.Import.HasRows);
        Assert.Equal("0 B", page.SizeText);
        Assert.True(page.CanClean);
    }

    [Fact]
    public async Task A_no_to_the_question_changes_nothing_and_a_refusal_is_told()
    {
        var page = Page();
        page.Show(Running);
        _actions.Cleaned = () => null;

        await page.CleanAsync();

        Assert.False(page.HasCleaned);
        Assert.Null(page.Error);
        Assert.True(page.CanClean);

        _actions.Cleaned = () => throw new BackendException(BackendErrorCode.Failed, "The store's data was not removed: in use");

        await page.CleanAsync();

        Assert.False(page.HasCleaned);
        Assert.Equal($"{En.ActionError}: The store's data was not removed: in use", page.Error);
        Assert.True(page.CanClean);
    }

    [Fact]
    public void The_texts_follow_the_language()
    {
        var page = Page();
        page.Show(Running);

        page.ShowTexts(Texts.For(Language.Ru));

        Assert.Equal(Texts.For(Language.Ru).MemoryStateRunning, page.StateText);
        Assert.Equal("1,2 МБ", page.SizeText);
    }
}
