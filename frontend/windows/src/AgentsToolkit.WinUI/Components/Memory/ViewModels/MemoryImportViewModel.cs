using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The Memory page's import of the agents' own notes (docs/shared-memory/PLAN.md, decision 11 and stage M7): Scan for
///     built-in memories reads what the agents' folders of this computer hold, by agent, project and type with how many are
///     new (notes about no project are worded as for all projects); the ticked groups
///     are imported, and the line under them says what was written. Shown while the store runs.
/// </summary>
public sealed class MemoryImportViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    public IReadOnlyList<MemoryImportRow> Rows
    {
        get => _rows;
        private set
        {
            if (!SetList(ref _rows, value)) return;

            Raise(nameof(HasRows));
            Raise(nameof(ShowNone));
            ShowVisible();
        }
    }

    /// <summary>The rows the filter leaves, in their order: what the list shows.</summary>
    public IReadOnlyList<MemoryImportRow> VisibleRows
    {
        get => _visible;
        private set => SetList(ref _visible, value);
    }

    /// <summary>
    ///     Words a row must hold to be shown, in any order and letter case (an agent, a project, a type); empty shows
    ///     every row. A ticked row the filter hides stays ticked.
    /// </summary>
    public string Filter
    {
        get => _filter;
        set
        {
            if (Set(ref _filter, value ?? "")) ShowVisible();
        }
    }

    public bool HasRows => Rows.Count > 0;

    /// <summary>There are rows, and the filter leaves none.</summary>
    public bool ShowNoMatch => HasRows && VisibleRows.Count == 0;

    public bool CanSelectAll => !_busy && VisibleRows.Count > 0;

    /// <summary>Select all, or Clear selection once every shown row is ticked.</summary>
    public string SelectAllText => AllShownTicked ? T.MemoryImportClear : T.MemoryImportSelectAll;

    /// <summary>"Ticked: 2 of 9": the filter may hide ticked rows, and Import takes them all.</summary>
    public string Ticked => Texts.Fill(T.MemoryImportTicked, Rows.Count(row => row.IsChecked), Rows.Count);

    /// <summary>The folders were read and hold no note.</summary>
    public bool ShowNone => _found && !HasRows;

    public bool CanFind => !_busy;

    /// <summary>Something is ticked and nothing is on its way.</summary>
    public bool CanImport => !_busy && Rows.Any(row => row.IsChecked);

    /// <summary>What the last import did; null before one.</summary>
    public string? Done
    {
        get => _done;
        private set
        {
            if (Set(ref _done, value)) Raise(nameof(HasDone));
        }
    }

    public bool HasDone => Done is not null;

    /// <summary>Why the notes could not be read or written; null otherwise.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>What is on its way, in words (the folders being read, the notes being written); null at rest.</summary>
    public string? Working => !_busy ? null : _importing ? T.MemoryImportWorking : T.MemoryImportScanning;

    public bool IsWorking => _busy;

    public ICommand FindCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand SelectAllCommand { get; }

    private bool AllShownTicked => VisibleRows.Count > 0 && VisibleRows.All(row => row.IsChecked);

    private readonly IMemoryActions _actions;
    private bool _busy;
    private string? _done;
    private string? _error;
    private string _filter = "";
    private bool _found;
    private IReadOnlyList<MemoryImportGroup> _groups = [];
    private bool _importing;
    private MemoryImportResult? _result;
    private IReadOnlyList<MemoryImportRow> _rows = [];
    private Texts _texts;
    private IReadOnlyList<MemoryImportRow> _visible = [];

    public MemoryImportViewModel(IMemoryActions actions, Texts texts)
    {
        _actions = actions;
        _texts = texts;
        FindCommand = new RelayCommand(() => _ = FindAsync());
        ImportCommand = new RelayCommand(() => _ = ImportAsync());
        SelectAllCommand = new RelayCommand(SelectAll);
    }

    /// <summary>The language changed: the rows in it, their ticks kept.</summary>
    public void ShowTexts(Texts texts)
    {
        T = texts;
        var ticked = Rows.Where(row => row.IsChecked).Select(row => row.Id).ToHashSet(StringComparer.Ordinal);
        Rows = _groups.Select(Row).ToList();
        foreach (var row in Rows.Where(row => ticked.Contains(row.Id))) row.ToggleCommand.Execute(null);
        if (HasDone) ShowResult();
    }

    /// <summary>The store stopped: what was found is forgotten.</summary>
    public void Reset()
    {
        _found = false;
        _groups = [];
        _result = null;
        Filter = "";
        Rows = [];
        Done = null;
        Error = null;
        Raise(nameof(ShowNone));
    }

    /// <summary>Reads what the agents' folders hold.</summary>
    public async Task FindAsync()
    {
        if (_busy) return;

        SetBusy(true);
        Error = null;
        Done = null;
        _result = null;
        try
        {
            _groups = await _actions.MemoryImportPreviewAsync();
            _found = true;
            Rows = _groups.Select(Row).ToList();
            Raise(nameof(ShowNone));
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Imports the ticked groups, then reads the folders again: what was new is not any more.</summary>
    public async Task ImportAsync()
    {
        if (!CanImport) return;

        var chosen = Rows.Where(row => row.IsChecked)
            .Select(row => new MemoryImportChoice(row.Group.Agent, row.Group.Project, row.Group.Type))
            .ToList();
        SetBusy(true, true);
        Error = null;
        Done = null;
        _result = null;
        try
        {
            _result = await _actions.ImportMemoryAsync(chosen);
            _groups = await _actions.MemoryImportPreviewAsync();
            Rows = _groups.Select(Row).ToList();
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            // After the rows: the line shows beside the counts it changed. An import whose second read failed is still told.
            ShowResult();
            SetBusy(false);
        }
    }

    /// <summary>The last import in words: what was written, and what the store did not take.</summary>
    private void ShowResult()
    {
        if (_result is not { } result) return;

        Done = Texts.Fill(T.MemoryImportDone, result.Written, result.Unchanged);
        if (result.Failed > 0) Error = Texts.Fill(T.MemoryImportFailed, result.Failed, result.Error ?? "");
    }

    private MemoryImportRow Row(MemoryImportGroup group)
    {
        var project = group.Project == MemoryImportGroup.AllProjects ? T.MemoryImportAllProjects : group.Project;
        return new MemoryImportRow(group, Texts.Fill(T.MemoryImportGroup, AgentKinds.DisplayName(group.Agent), project,
            group.Type, group.Notes, group.New), RaiseButtons);
    }

    /// <param name="importing">The notes are being written, not only looked for.</param>
    private void SetBusy(bool busy, bool importing = false)
    {
        _busy = busy;
        _importing = busy && importing;
        Raise(nameof(Working));
        Raise(nameof(IsWorking));
        RaiseButtons();
    }

    /// <summary>Ticks every shown row; with all of them ticked already, unticks them.</summary>
    private void SelectAll()
    {
        if (!CanSelectAll) return;

        var tick = !AllShownTicked;
        foreach (var row in VisibleRows) row.Tick(tick);
        RaiseButtons();
    }

    /// <summary>The rows brought to the filter.</summary>
    private void ShowVisible()
    {
        var words = Filter.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        VisibleRows = words.Length == 0
            ? Rows
            : Rows.Where(row => words.All(word => row.Text.Contains(word, StringComparison.OrdinalIgnoreCase))).ToList();
        Raise(nameof(ShowNoMatch));
        RaiseButtons();
    }

    private void RaiseButtons()
    {
        Raise(nameof(CanFind));
        Raise(nameof(CanImport));
        Raise(nameof(CanSelectAll));
        Raise(nameof(SelectAllText));
        Raise(nameof(Ticked));
    }
}
