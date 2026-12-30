using AgentsToolkit.WinUI.Common.Sheets;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The sheet over the settings window (docs/settings-sheets/PLAN.md): one at a time; a page, or a page's own view
///     model (Memory, Machines, Folder sync), opens it, and it goes when it closes itself or the settings close.
/// </summary>
public sealed partial class SettingsViewModel
{
    /// <summary>The open sheet; null while none is.</summary>
    public SheetViewModel? Sheet
    {
        get => _sheet;
        private set
        {
            if (Set(ref _sheet, value)) Raise(nameof(HasSheet));
        }
    }

    public bool HasSheet => Sheet is not null;

    private SheetViewModel? _sheet;

    /// <summary>Opens a sheet over the window; one already open closes first, as Cancel would close it.</summary>
    private void OpenSheet(SheetViewModel sheet)
    {
        Sheet?.Close();
        sheet.Closed += OnSheetClosed;
        Sheet = sheet;
    }

    /// <summary>The settings closed under an open sheet: it goes as Cancel would close it.</summary>
    private void CloseSheet()
    {
        Sheet?.Close();
    }

    private void OnSheetClosed(object? sender, EventArgs e)
    {
        if (sender is SheetViewModel closed) closed.Closed -= OnSheetClosed;
        if (ReferenceEquals(Sheet, sender)) Sheet = null;
    }
}
