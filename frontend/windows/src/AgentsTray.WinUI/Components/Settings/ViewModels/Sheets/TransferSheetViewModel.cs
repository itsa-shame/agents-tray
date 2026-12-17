using System.ComponentModel;
using AgentsTray.WinUI.Common.Sheets;
using AgentsTray.WinUI.Components.Settings.ViewModels.Editors;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Sheets;

/// <summary>
///     The copy to another agent as a sheet (docs/settings-sheets/PLAN.md): Target picks the subscription written to
///     (the only one is picked already), Choose ticks the kinds, Review lists what they change there with what its agent
///     will not honour, Copy writes them and Done says what it did. The work is <see cref="TransferEditor" />'s; closing
///     the sheet ends the copy as Cancel did on the page.
/// </summary>
public sealed class TransferSheetViewModel : SheetViewModel
{
    public TransferEditor Transfer { get; }

    public bool IsTargetStep => _step == TargetAt;

    public bool IsChooseStep => _step == ChooseAt;

    public bool IsReviewStep => _step == ReviewAt;

    public bool IsDoneStep => _step == DoneAt;

    /// <summary>Review or Done: the changes listed, or what the copy did.</summary>
    public bool IsResultStep => _step >= ReviewAt;

    public override string Id => "transfer";

    public override string Title => Transfer.Title;

    public override IReadOnlyList<SheetStep> Steps => Path(
    [
        ("Target", T.SheetStepTarget),
        ("Choose", T.SheetStepChoose),
        ("Review", T.SheetStepReview),
        ("Done", T.SheetStepDone)
    ], _step);

    /// <summary>Back from Choose and Review, and from Done after a refusal (the copy can be tried again).</summary>
    public override bool CanGoBack => !Transfer.Busy &&
                                      (IsChooseStep || IsReviewStep || (IsDoneStep && !Transfer.HasDone));

    public override string? PrimaryText => _step switch
    {
        TargetAt or ChooseAt => T.Next,
        ReviewAt => T.TransferApply,
        _ => null
    };

    public override string PrimaryId => IsReviewStep ? "transfer-form-apply" : "sheet-next";

    public override bool CanPrimary => _step switch
    {
        TargetAt => Transfer.HasTarget,
        ChooseAt => !Transfer.Busy && Transfer.Chosen.Count > 0,
        _ => Transfer.CanApply
    };

    public override string CloseText => Transfer.CloseText;

    public override string? BusyText => !Transfer.Busy ? null : IsDoneStep ? T.SheetWorking : T.SheetReading;

    private const int TargetAt = 0;
    private const int ChooseAt = 1;
    private const int ReviewAt = 2;
    private const int DoneAt = 3;
    private int _step = TargetAt;

    public TransferSheetViewModel(TransferEditor transfer, Texts texts) : base(texts)
    {
        Transfer = transfer;
        transfer.PropertyChanged += OnTransferChanged;
        Watch(transfer.Kinds);
    }

    protected override void Primary()
    {
        if (IsReviewStep)
        {
            GoTo(DoneAt);
            Transfer.ApplyCommand.Execute(null);
            return;
        }

        GoTo(_step + 1);
    }

    protected override void Back()
    {
        GoTo(IsDoneStep ? ReviewAt : _step - 1);
    }

    protected override void OnClosing()
    {
        Transfer.PropertyChanged -= OnTransferChanged;
        Transfer.CancelCommand.Execute(null);
    }

    private void GoTo(int step)
    {
        _step = step;
        Raise(nameof(IsTargetStep));
        Raise(nameof(IsChooseStep));
        Raise(nameof(IsReviewStep));
        Raise(nameof(IsDoneStep));
        Raise(nameof(IsResultStep));
        RaiseFrame();
    }

    private void Watch(IEnumerable<TransferKindChoice> kinds)
    {
        foreach (var kind in kinds) kind.PropertyChanged += OnTransferChanged;
    }

    /// <summary>A target was picked, the preview came, a tick changed, the copy ran: the buttons follow.</summary>
    private void OnTransferChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TransferEditor.Kinds)) Watch(Transfer.Kinds);
        RaiseFrame();
    }
}
