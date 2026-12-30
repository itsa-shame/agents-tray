using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The import of the agents' own memories as a sheet over the settings (docs/settings-sheets/PLAN.md): Find reads
///     the agents' folders as soon as the sheet opens (nothing found ends there), Choose ticks the groups in a list that
///     fills the card, Import writes them and says what it did; Back from Import goes to Choose with the new counts.
///     The work is <see cref="MemoryImportViewModel" />'s, as it was on the page.
/// </summary>
public sealed class MemoryImportSheetViewModel : SheetViewModel
{
    public MemoryImportViewModel Import { get; }

    public bool IsFindStep => _step == FindAt;

    public bool IsChooseStep => _step == ChooseAt;

    public bool IsImportStep => _step == ImportAt;

    public override string Id => "memory-import";

    public override string Title => T.MemoryImportTitle;

    public override IReadOnlyList<SheetStep> Steps => Path(
    [
        ("Find", T.MemoryImportStepFind),
        ("Choose", T.MemoryImportStepChoose),
        ("Import", T.MemoryImportStepImport)
    ], _step);

    public override bool CanGoBack => IsImportStep && !Import.IsWorking;

    public override string? PrimaryText => IsChooseStep ? T.MemoryImportRun : null;

    public override string PrimaryId => "memory-import-run";

    public override bool CanPrimary => Import.CanImport;

    /// <summary>Close once something was imported or nothing was found; Cancel before.</summary>
    public override string CloseText => (IsImportStep && !Import.IsWorking) || Import.ShowNone ? T.Close : T.Cancel;

    private const int FindAt = 0;
    private const int ChooseAt = 1;
    private const int ImportAt = 2;
    private int _step = FindAt;

    public MemoryImportSheetViewModel(MemoryImportViewModel import, Texts texts) : base(texts)
    {
        Import = import;
        import.PropertyChanged += OnImportChanged;
    }

    /// <summary>The sheet opened: the filter is cleared and the folders are read; groups found go to Choose.</summary>
    public async Task StartAsync()
    {
        Import.Filter = "";
        await Import.FindAsync();
        if (Import.HasRows && IsFindStep) GoTo(ChooseAt);
    }

    protected override void Primary()
    {
        GoTo(ImportAt);
        _ = Import.ImportAsync();
    }

    protected override void Back()
    {
        GoTo(ChooseAt);
    }

    protected override void OnClosing()
    {
        Import.PropertyChanged -= OnImportChanged;
    }

    private void GoTo(int step)
    {
        _step = step;
        Raise(nameof(IsFindStep));
        Raise(nameof(IsChooseStep));
        Raise(nameof(IsImportStep));
        RaiseFrame();
    }

    private void OnImportChanged(object? sender, PropertyChangedEventArgs e)
    {
        RaiseFrame();
    }
}
