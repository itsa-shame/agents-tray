using System.ComponentModel;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     The sync with the master as a sheet (docs/settings-sheets/PLAN.md): Choose ticks the items once the backend's
///     preview came, Review lists what the ticked ones change (or that nothing would), Sync writes them and Done says
///     what it did. The work is <see cref="SyncEditor" />'s; closing the sheet ends the sync as Cancel did on the page.
/// </summary>
public sealed class SyncSheetViewModel : SheetViewModel
{
    public SyncEditor Sync { get; }

    public bool IsChooseStep => _step == ChooseAt;

    public bool IsReviewStep => _step == ReviewAt;

    public bool IsDoneStep => _step == DoneAt;

    public override string Id => "sync";

    public override string Title => Sync.Title;

    public override IReadOnlyList<SheetStep> Steps => Path(
    [
        ("Choose", T.SheetStepChoose),
        ("Review", T.SheetStepReview),
        ("Done", T.SheetStepDone)
    ], _step);

    /// <summary>Back from Review, and from Done after a refusal (the sync can be tried again).</summary>
    public override bool CanGoBack => !Sync.Busy && (IsReviewStep || (IsDoneStep && !Sync.HasDone));

    public override string? PrimaryText => _step switch
    {
        ChooseAt => T.Next,
        ReviewAt => T.SyncApply,
        _ => null
    };

    public override string PrimaryId => IsReviewStep ? "sync-form-apply" : "sheet-next";

    public override bool CanPrimary => IsReviewStep ? Sync.CanApply : !Sync.Busy && Sync.Chosen.Count > 0;

    public override string CloseText => Sync.CloseText;

    public override string? BusyText => !Sync.Busy ? null : IsDoneStep ? T.SheetWorking : T.SheetReading;

    private const int ChooseAt = 0;
    private const int ReviewAt = 1;
    private const int DoneAt = 2;
    private int _step = ChooseAt;

    public SyncSheetViewModel(SyncEditor sync, Texts texts) : base(texts)
    {
        Sync = sync;
        sync.PropertyChanged += OnSyncChanged;
        foreach (var choice in sync.Choices) choice.PropertyChanged += OnSyncChanged;
    }

    protected override void Primary()
    {
        if (IsChooseStep)
        {
            GoTo(ReviewAt);
            return;
        }

        GoTo(DoneAt);
        Sync.ApplyCommand.Execute(null);
    }

    protected override void Back()
    {
        GoTo(IsDoneStep ? ReviewAt : ChooseAt);
    }

    protected override void OnClosing()
    {
        Sync.PropertyChanged -= OnSyncChanged;
        Sync.CancelCommand.Execute(null);
    }

    private void GoTo(int step)
    {
        _step = step;
        Raise(nameof(IsChooseStep));
        Raise(nameof(IsReviewStep));
        Raise(nameof(IsDoneStep));
        RaiseFrame();
    }

    /// <summary>The preview came, a tick changed, the sync ran: the buttons follow.</summary>
    private void OnSyncChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SyncEditor.Choices))
            foreach (var choice in Sync.Choices) choice.PropertyChanged += OnSyncChanged;
        RaiseFrame();
    }
}
