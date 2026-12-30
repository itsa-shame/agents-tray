using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Memory;

/// <summary>The import's sheet: Find as it opens, Choose with the list, Import and back to Choose (docs/settings-sheets/PLAN.md).</summary>
public class MemoryImportSheetViewModelTests
{
    private static readonly Texts En = Texts.For(Language.En);

    private static readonly MemoryInfo Running = new("3.7.5")
    {
        Enabled = true, State = MemoryState.Running, Installed = true
    };

    private static readonly MemoryImportGroup Feedback = new(AgentKind.Claude, "acme-site", "feedback", 3, 2);

    private readonly FakeMemoryActions _actions = new();
    private readonly List<SheetViewModel> _sheets = [];

    [Fact]
    public async Task The_sheet_reads_the_folders_as_it_opens_and_goes_to_Choose_with_what_it_found()
    {
        _actions.Groups = [Feedback];
        var page = Page();

        page.OpenImportCommand.Execute(null);
        var sheet = Assert.IsType<MemoryImportSheetViewModel>(Assert.Single(_sheets));
        await WaitFor(() => sheet.IsChooseStep);

        Assert.Equal(["Find", "Choose", "Import"], sheet.Steps.Select(step => step.Key));
        Assert.True(sheet.Steps[1].IsCurrent);
        Assert.True(sheet.Steps[0].IsDone);
        Assert.Equal("memory-import-run", sheet.PrimaryId);
        Assert.False(sheet.CanPrimary);
        Assert.Equal(En.Cancel, sheet.CloseText);

        sheet.Import.Rows[0].ToggleCommand.Execute(null);
        Assert.True(sheet.CanPrimary);
    }

    [Fact]
    public async Task Nothing_found_ends_on_Find_with_Close()
    {
        _actions.Groups = [];
        var page = Page();

        page.OpenImportCommand.Execute(null);
        var sheet = (MemoryImportSheetViewModel)_sheets.Single();
        await WaitFor(() => sheet.Import.ShowNone);

        Assert.True(sheet.IsFindStep);
        Assert.Null(sheet.PrimaryText);
        Assert.Equal(En.Close, sheet.CloseText);
    }

    [Fact]
    public async Task Import_writes_the_ticked_groups_and_Back_goes_to_Choose_with_the_new_counts()
    {
        _actions.Groups = [Feedback];
        var page = Page();
        page.OpenImportCommand.Execute(null);
        var sheet = (MemoryImportSheetViewModel)_sheets.Single();
        await WaitFor(() => sheet.IsChooseStep);
        sheet.Import.Rows[0].ToggleCommand.Execute(null);
        _actions.Imported = new MemoryImportResult(2, 1, 0);

        sheet.PrimaryCommand.Execute(null);
        await WaitFor(() => sheet.Import.HasDone);

        Assert.True(sheet.IsImportStep);
        Assert.Null(sheet.PrimaryText);
        Assert.True(sheet.CanGoBack);
        Assert.Equal(En.Close, sheet.CloseText);
        sheet.BackCommand.Execute(null);
        Assert.True(sheet.IsChooseStep);
    }

    [Fact]
    public async Task The_store_stopping_closes_the_sheet()
    {
        _actions.Groups = [Feedback];
        var page = Page();
        page.OpenImportCommand.Execute(null);
        var sheet = (MemoryImportSheetViewModel)_sheets.Single();
        var closed = false;
        sheet.Closed += (_, _) => closed = true;
        await WaitFor(() => sheet.IsChooseStep);

        page.Show(Running with { State = MemoryState.Off, Enabled = false });

        Assert.True(closed);
        Assert.False(page.Import.HasRows);
    }

    private MemoryViewModel Page()
    {
        var page = new MemoryViewModel(_actions, En, _sheets.Add);
        page.Show(Running);
        return page;
    }

    /// <summary>The fake answers at once; the awaits in the view model still return through the scheduler.</summary>
    private static async Task WaitFor(Func<bool> condition)
    {
        for (var tries = 0; tries < 100 && !condition(); tries++) await Task.Delay(10);
        Assert.True(condition());
    }
}
