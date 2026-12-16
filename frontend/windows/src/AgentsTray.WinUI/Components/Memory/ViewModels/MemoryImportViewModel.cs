using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using AgentsTray.WinUI.Common;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The Memory page's import of the agents' own notes (docs/shared-memory/PLAN.md, decision 11 and stage M7): Look
///     for notes reads what the agents' folders of this computer hold, by agent, project and type with how many are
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
            RaiseButtons();
        }
    }

    public bool HasRows => Rows.Count > 0;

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

    public ICommand FindCommand { get; }

    public ICommand ImportCommand { get; }

    private readonly IMemoryActions _actions;
    private bool _busy;
    private string? _done;
    private string? _error;
    private bool _found;
    private IReadOnlyList<MemoryImportGroup> _groups = [];
    private MemoryImportResult? _result;
    private IReadOnlyList<MemoryImportRow> _rows = [];
    private Texts _texts;

    public MemoryImportViewModel(IMemoryActions actions, Texts texts)
    {
        _actions = actions;
        _texts = texts;
        FindCommand = new RelayCommand(() => _ = FindAsync());
        ImportCommand = new RelayCommand(() => _ = ImportAsync());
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
        Rows = [];
        Done = null;
        Error = null;
        Raise(nameof(ShowNone));
    }

    /// <summary>Reads what Claude Code's folders hold.</summary>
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
        SetBusy(true);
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

    private void SetBusy(bool busy)
    {
        _busy = busy;
        RaiseButtons();
    }

    private void RaiseButtons()
    {
        Raise(nameof(CanFind));
        Raise(nameof(CanImport));
    }
}
