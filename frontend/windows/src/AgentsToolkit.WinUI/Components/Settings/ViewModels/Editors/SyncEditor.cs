using System.Windows.Input;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;

/// <summary>
///     The sync with the master under the agents table: which way (the title), what it does (the help), the items to
///     tick (skills and rules at first) and the changes the ticked ones make, as the backend's preview listed them for
///     every item; then Sync, and what it did. A tick filters the listed changes: the preview is asked once.
/// </summary>
public sealed class SyncEditor : ObservableObject
{
    private IReadOnlyList<SyncChange> _all = [];
    private bool _busy;
    private IReadOnlyList<string> _changes = [];
    private IReadOnlyList<SeedChoice> _choices = [];
    private string _done = "";
    private string? _error;
    private string _help = "";
    private bool _loaded;
    private Texts _texts;
    private string _title = "";

    public SyncEditor(Texts texts, Func<Task> apply, Action cancel)
    {
        _texts = texts;
        ApplyCommand = new RelayCommand(() => _ = apply(), () => CanApply);
        CancelCommand = new RelayCommand(cancel);
    }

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

    /// <summary>The agent's items: what is ticked is compared and copied.</summary>
    public IReadOnlyList<SeedChoice> Choices
    {
        get => _choices;
        private set => SetList(ref _choices, value);
    }

    /// <summary>"replaced · rules/sql.md": the changes of the ticked items.</summary>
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

    /// <summary>The changes one to a line, as the form shows them.</summary>
    public string ChangesText => string.Join(Environment.NewLine, Changes);

    public bool HasChanges => Changes.Count > 0;

    /// <summary>The preview came, and the ticked items change nothing.</summary>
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

    /// <summary>What the sync did; empty before.</summary>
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

    /// <summary>The preview is there, something would change, and it was not synced yet.</summary>
    public bool CanApply => _loaded && HasChanges && !Busy && !HasDone;

    /// <summary>Cancel before the sync, Close after it.</summary>
    public string CloseText => HasDone ? _texts.Close : _texts.Cancel;

    /// <summary>The ticked items, in the agent's order.</summary>
    public IReadOnlyList<SeedItem> Chosen =>
        Choices.Where(choice => choice.IsChecked).Select(choice => choice.Item).ToList();

    public ICommand ApplyCommand { get; }

    public ICommand CancelCommand { get; }

    /// <summary>A new sync: its title and help, nothing listed yet.</summary>
    public void Open(Texts texts, string title, string help)
    {
        _texts = texts;
        _loaded = false;
        _all = [];
        Title = title;
        Help = help;
        Error = null;
        Done = "";
        Choices = [];
        Changes = [];
        Raise(nameof(CloseText));
    }

    /// <summary>The backend's preview: the agent's items to tick and every item's changes.</summary>
    public void Show(SyncReport preview)
    {
        _all = preview.Changes;
        _loaded = true;
        Choices = preview.Items.Select(item => new SeedChoice(item, _texts.SeedName(item), Filter)).ToList();
        Filter();
    }

    public void Fail(string error)
    {
        Error = error;
    }

    /// <summary>The sync is done: what it changed, and where the backup went.</summary>
    public void Finish(SyncReport report)
    {
        Error = null;
        Changes = report.Changes.Select(Line).ToList();
        Done = report.BackupFolder is { } backup
            ? Texts.Fill(_texts.SyncDone, report.Changes.Count, backup)
            : Texts.Fill(_texts.SyncDoneNoBackup, report.Changes.Count);
    }

    private void Filter()
    {
        var keys = Chosen.Select(item => item.Key).ToHashSet(StringComparer.Ordinal);
        Changes = _all.Where(change => keys.Contains(change.ItemKey)).Select(Line).ToList();
        Raise(nameof(ShowNothing));
    }

    private string Line(SyncChange change)
    {
        var kind = change.Kind switch
        {
            SyncChangeKind.Added => _texts.SyncAdded,
            SyncChangeKind.Replaced => _texts.SyncReplaced,
            _ => _texts.SyncRemoved
        };
        return $"{kind} · {change.Path}";
    }

    private void RaiseApply()
    {
        Raise(nameof(CanApply));
        ((RelayCommand)ApplyCommand).RaiseCanExecuteChanged();
    }
}
