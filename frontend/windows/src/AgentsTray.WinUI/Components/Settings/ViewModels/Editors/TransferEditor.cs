using System.Windows.Input;
using AgentsTray.Domain.Transfer;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Common.Controls;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     The copy to another agent under the agents table (docs/shared-memory/PLAN.md, T1 and T2): the subscription
///     written to (one of another agent on the same machine), the kinds to tick, and what the ticked ones change there
///     with what its agent will not honour, as the backend's preview listed them; then Copy, and what it did. A tick
///     filters the listed changes: the preview is asked once per target.
/// </summary>
public sealed class TransferEditor : ObservableObject
{
    public string Title
    {
        get => _title;
        private set => Set(ref _title, value);
    }

    public string Help
    {
        get => _help;
        private set => Set(ref _help, value);
    }

    /// <summary>The subscriptions of the other agents on the same machine, by key: "Work (Codex)".</summary>
    public IReadOnlyList<SelectOption> Targets
    {
        get => _targets;
        private set => SetList(ref _targets, value);
    }

    /// <summary>The chosen target's key; empty before one is chosen.</summary>
    public object SelectedTarget => _target ?? "";

    /// <summary>A target was chosen: its kinds can be ticked.</summary>
    public bool HasTarget => _target is not null;

    public IReadOnlyList<TransferKindChoice> Kinds
    {
        get => _kinds;
        private set => SetList(ref _kinds, value);
    }

    /// <summary>The changes of the ticked kinds, each with its notes on the lines under it.</summary>
    public IReadOnlyList<string> Changes
    {
        get => _changes;
        private set
        {
            if (!SetList(ref _changes, value)) return;

            Raise(nameof(HasChanges));
            Raise(nameof(ChangesText));
            Raise(nameof(ShowNothing));
            RaiseApply();
        }
    }

    public string ChangesText => string.Join(Environment.NewLine, Changes);

    public bool HasChanges => Changes.Count > 0;

    /// <summary>The preview came, and the ticked kinds change nothing.</summary>
    public bool ShowNothing => _loaded && !HasChanges && Done.Length == 0;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>What the copy did; empty before.</summary>
    public string Done
    {
        get => _done;
        private set
        {
            if (!Set(ref _done, value)) return;

            Raise(nameof(HasDone));
            Raise(nameof(ShowNothing));
            Raise(nameof(CloseText));
            RaiseApply();
        }
    }

    public bool HasDone => Done.Length > 0;

    public bool Busy
    {
        get => _busy;
        set
        {
            if (Set(ref _busy, value)) RaiseApply();
        }
    }

    /// <summary>The preview is there, something would be written, and it was not copied yet.</summary>
    public bool CanApply => _loaded && _written > 0 && !Busy && !HasDone;

    /// <summary>Cancel before the copy, Close after it.</summary>
    public string CloseText => HasDone ? _texts.Close : _texts.Cancel;

    /// <summary>The ticked kinds.</summary>
    public IReadOnlyList<TransferKind> Chosen =>
        Kinds.Where(choice => choice.IsChecked).Select(choice => choice.Kind).ToList();

    public ICommand ApplyCommand { get; }

    public ICommand CancelCommand { get; }

    public ICommand ChooseTargetCommand { get; }

    private IReadOnlyList<TransferChange> _all = [];
    private bool _busy;
    /// <summary>The kinds the copy offers, in their order; subagents are the shared toolkit's.</summary>
    public static readonly IReadOnlyList<TransferKind> Offered =
        [TransferKind.Skills, TransferKind.Rules, TransferKind.Servers, TransferKind.Instructions];

    private IReadOnlyList<string> _changes = [];
    private string _done = "";
    private string? _error;
    private string _help = "";
    private IReadOnlyList<TransferKindChoice> _kinds = [];
    private Func<TransferChange, IReadOnlyList<string>> _lines = _ => [];
    private bool _loaded;
    private string? _target;
    private IReadOnlyList<SelectOption> _targets = [];
    private Texts _texts;
    private string _title = "";
    private int _written;

    /// <param name="choose">The target chosen in the select, by its subscription's key.</param>
    public TransferEditor(Texts texts, Func<Task> apply, Action cancel, Action<string> choose)
    {
        _texts = texts;
        ApplyCommand = new RelayCommand(() => _ = apply(), () => CanApply);
        CancelCommand = new RelayCommand(cancel);
        ChooseTargetCommand = new RelayCommand<string>(choose);
    }

    /// <summary>A new copy: its title and the targets to choose from; nothing listed yet.</summary>
    public void Open(Texts texts, string title, IReadOnlyList<SelectOption> targets)
    {
        _texts = texts;
        _target = null;
        Title = title;
        Help = "";
        Targets = targets;
        Kinds = [];
        Clear();
        Raise(nameof(SelectedTarget));
        Raise(nameof(HasTarget));
    }

    /// <summary>A target was chosen: its help and the kinds' check boxes, the changes on their way.</summary>
    /// <param name="kindName">A kind's check box text for this pair of agents.</param>
    public void Aim(string target, string help, Func<TransferKind, string> kindName)
    {
        _target = target;
        Help = help;
        Kinds = Offered.Select(kind => new TransferKindChoice(kind, kindName(kind), Filter)).ToList();
        Clear();
        Raise(nameof(SelectedTarget));
        Raise(nameof(HasTarget));
    }

    /// <summary>The backend's preview of every kind.</summary>
    /// <param name="lines">Words a change: its line, then its notes.</param>
    public void Show(TransferReport preview, Func<TransferChange, IReadOnlyList<string>> lines)
    {
        _all = preview.Changes;
        _lines = lines;
        _loaded = true;
        Filter();
    }

    public void Fail(string error)
    {
        Error = error;
    }

    /// <summary>The copy is done: what it wrote, and where the backup went.</summary>
    public void Finish(TransferReport report)
    {
        Error = null;
        Changes = report.Changes.SelectMany(_lines).ToList();
        var written = report.Changes.Count(change => !change.Skipped);
        Done = report.BackupFolder is { } backup
            ? Texts.Fill(_texts.TransferDone, written, backup)
            : Texts.Fill(_texts.TransferDoneNoBackup, written);
    }

    private void Clear()
    {
        _all = [];
        _loaded = false;
        _written = 0;
        Error = null;
        Done = "";
        Changes = [];
        Raise(nameof(ShowNothing));
        Raise(nameof(CloseText));
        RaiseApply();
    }

    private void Filter()
    {
        var kinds = Chosen.ToHashSet();
        var shown = _all.Where(change => kinds.Contains(change.Kind)).ToList();
        _written = shown.Count(change => !change.Skipped);
        Changes = shown.SelectMany(_lines).ToList();
        Raise(nameof(ShowNothing));
        RaiseApply();
    }

    private void RaiseApply()
    {
        Raise(nameof(CanApply));
        ((RelayCommand)ApplyCommand).RaiseCanExecuteChanged();
    }
}
