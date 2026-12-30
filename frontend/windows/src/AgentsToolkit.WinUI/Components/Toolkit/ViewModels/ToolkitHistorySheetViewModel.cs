using System.Windows.Input;
using AgentsToolkit.Domain.Toolkit;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Components.Toolkit.Helpers;
using AgentsToolkit.WinUI.Components.Toolkit.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>
///     The toolkit's history in a sheet (docs/toolkit-history/PLAN.md): the changes, newest first, a page at a time, on
///     the left; the chosen change's entries and the chosen entry's diff on the right. Restore this version puts the
///     entry's value after the change back; the sheet's action undoes the whole change (what it leaves is said first).
///     Only this entry narrows the list to the chosen entry's changes.
/// </summary>
public sealed class ToolkitHistorySheetViewModel : SheetViewModel
{
    public override string Id => "toolkit-history";

    public override string Title => T.ToolkitHistoryTitle;

    public override string? PrimaryText => _change is null ? null : T.ToolkitHistoryUndo;

    public override string PrimaryId => "toolkit-undo";

    public override bool CanPrimary => _busy is null && _change?.CanUndo == true;

    public override string CloseText => T.Close;

    public override string? BusyText => _busy;

    /// <summary>The change to open first; the newest when null or not on the first page.</summary>
    public string? Initial { get; init; }

    public IReadOnlyList<ToolkitHistoryRow> Records { get; private set; } = [];

    public bool HasMore => _next is not null;

    /// <summary>"Changes of skill review" while the list is narrowed to one entry.</summary>
    public string FilterText => _key is null ? "" : Texts.Fill(T.ToolkitHistoryFilter, ToolkitHistoryWords.Key(T, _key));

    public bool HasFilter => _key is not null;

    public IReadOnlyList<ToolkitEntryRow> Entries { get; private set; } = [];

    public IReadOnlyList<ToolkitDiffRow> Lines => _entry?.Lines ?? [];

    public bool HasChange => _change is not null;

    public bool ShowSelectHint => _change is null && Records.Count > 0;

    public bool ShowEmpty => _loaded && Records.Count == 0;

    /// <summary>What an undo puts back and what it leaves, before it runs.</summary>
    public string UndoText { get; private set; } = "";

    public bool HasUndoText => UndoText.Length > 0;

    public bool CanRestore => _busy is null && _entry?.CanRestore == true;

    public bool CanNarrow => _entry is not null && _key is null;

    /// <summary>What the last restore or undo did.</summary>
    public string? Note
    {
        get => _note;
        private set
        {
            if (Set(ref _note, value)) Raise(nameof(HasNote));
        }
    }

    public bool HasNote => Note is not null;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    public ICommand MoreCommand { get; }

    public ICommand RestoreCommand { get; }

    public ICommand NarrowCommand { get; }

    public ICommand WidenCommand { get; }

    /// <summary>The changes a page asks for.</summary>
    public const int PageSize = 50;

    private readonly IToolkitActions _actions;
    private readonly Func<string, string> _folderName;
    private string? _busy;
    private ToolkitChangeInfo? _change;
    private ToolkitEntryRow? _entry;
    private string? _error;
    private string? _key;
    private bool _loaded;
    private string? _next;
    private string? _note;
    private int _opens;

    public ToolkitHistorySheetViewModel(IToolkitActions actions, Texts texts, Func<string, string> folderName) : base(texts)
    {
        _actions = actions;
        _folderName = folderName;
        MoreCommand = new RelayCommand(() =>
        {
            if (_next is not null) _ = LoadAsync(_next, keep: true);
        });
        RestoreCommand = new RelayCommand(() => _ = RestoreAsync());
        NarrowCommand = new RelayCommand(() => _ = NarrowAsync(_entry?.Key));
        WidenCommand = new RelayCommand(() => _ = NarrowAsync(null));
    }

    /// <summary>The sheet is shown: the first page, then the change to open.</summary>
    public void Start()
    {
        _ = StartAsync();
    }

    /// <summary>A page as the backend answered it (the screenshots' made-up history).</summary>
    public void ShowPage(ToolkitHistoryPageInfo page, bool keep = false)
    {
        var rows = page.Records.Select(record => new ToolkitHistoryRow(T, record, _folderName, row => _ = OpenAsync(row.Id)));
        Records = keep ? Records.Concat(rows).ToList() : rows.ToList();
        _next = page.Next;
        _loaded = true;
        Raise(nameof(Records));
        RaiseState();
    }

    /// <summary>A change as the backend answered it: its entries, and the diff of the entry chosen before, else the first.</summary>
    public void ShowChange(ToolkitChangeInfo change)
    {
        var chosen = _entry?.Key;
        _change = change;
        foreach (var row in Records) row.IsSelected = row.Id == change.Record.Id;
        Entries = change.Entries.Select(entry => new ToolkitEntryRow(T, entry, Select)).ToList();
        Raise(nameof(Entries));
        UndoText = Undo(change);
        Select(Entries.FirstOrDefault(entry => entry.Key == chosen) ?? Entries.FirstOrDefault());
    }

    protected override void Primary()
    {
        _ = UndoAsync();
    }

    protected override void OnTexts()
    {
        RaiseState();
    }

    /// <summary>The first page, then the change to open; nothing is opened when the page was refused.</summary>
    private async Task StartAsync()
    {
        if (!await LoadAsync(null, keep: false)) return;

        var first = Initial is { } id && Records.Any(row => row.Id == id) ? id : Records.FirstOrDefault()?.Id;
        if (first is not null) await OpenAsync(first);
    }

    private Task<bool> LoadAsync(string? before, bool keep)
    {
        return Run(T.ToolkitHistoryReading, async () => ShowPage(await _actions.ToolkitHistoryAsync(before, PageSize, _key), keep));
    }

    /// <summary>The change opened; an answer that comes after another change was asked for is dropped.</summary>
    private Task<bool> OpenAsync(string id)
    {
        var ticket = ++_opens;
        return Run(T.ToolkitHistoryReading, async () =>
        {
            var change = await _actions.ToolkitChangeAsync(id);
            if (ticket == _opens) ShowChange(change);
        });
    }

    private async Task NarrowAsync(string? key)
    {
        var open = _change?.Record.Id;
        _key = key;
        if (await LoadAsync(null, keep: false) && open is not null && Records.Any(row => row.Id == open))
            await OpenAsync(open);
    }

    private async Task RestoreAsync()
    {
        if (_change is not { } change || _entry is not { CanRestore: true } entry) return;

        Note = null;
        var done = await Run(T.ToolkitHistoryWriting, async () =>
        {
            await _actions.RestoreToolkitAsync(change.Record.Id, entry.Key);
            Note = T.ToolkitHistoryRestored;
        });
        if (done) await ReloadAsync(change.Record.Id);
    }

    private async Task UndoAsync()
    {
        if (_change is not { CanUndo: true } change) return;

        Note = null;
        var done = await Run(T.ToolkitHistoryWriting, async () =>
        {
            var result = await _actions.UndoToolkitAsync(change.Record.Id);
            Note = result.Left.Count == 0
                ? T.ToolkitHistoryUndone
                : Texts.Fill(T.ToolkitHistoryUndoneLeft, string.Join(", ", result.Left.Select(key => ToolkitHistoryWords.Key(T, key))));
        });
        if (done) await ReloadAsync(change.Record.Id);
    }

    /// <summary>After a restore or an undo: the first page again (with the new change), the same change open.</summary>
    private async Task ReloadAsync(string open)
    {
        if (await LoadAsync(null, keep: false)) await OpenAsync(open);
    }

    private void Select(ToolkitEntryRow? entry)
    {
        _entry = entry;
        foreach (var row in Entries) row.IsSelected = ReferenceEquals(row, entry);
        Raise(nameof(Lines));
        RaiseState();
    }

    private string Undo(ToolkitChangeInfo change)
    {
        if (!change.CanUndo) return "";

        string Names(bool inUndo) => string.Join(", ", change.Entries.Where(entry => entry.InUndo == inUndo)
            .Select(entry => ToolkitWords.Entry(T, entry.Kind, entry.Name)));

        var leaves = Names(false);
        var takes = Texts.Fill(T.ToolkitHistoryUndoTakes, Names(true));
        return leaves.Length == 0 ? takes : takes + Environment.NewLine + Texts.Fill(T.ToolkitHistoryUndoLeaves, leaves);
    }

    /// <summary>A call with its busy words; a refusal shows under the sheet.</summary>
    /// <returns>Whether the call went through.</returns>
    private async Task<bool> Run(string busy, Func<Task> call)
    {
        _busy = busy;
        Error = null;
        RaiseState();
        try
        {
            await call();
            return true;
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
            return false;
        }
        finally
        {
            _busy = null;
            RaiseState();
        }
    }

    /// <summary>
    ///     Everything but the lists: a list raised again is built again (its rows flash), so <see cref="Records" />,
    ///     <see cref="Entries" /> and <see cref="Lines" /> are raised only when they are replaced; a row's selection is
    ///     its own.
    /// </summary>
    private void RaiseState()
    {
        Raise(nameof(HasMore));
        Raise(nameof(FilterText));
        Raise(nameof(HasFilter));
        Raise(nameof(HasChange));
        Raise(nameof(ShowSelectHint));
        Raise(nameof(ShowEmpty));
        Raise(nameof(UndoText));
        Raise(nameof(HasUndoText));
        Raise(nameof(CanRestore));
        Raise(nameof(CanNarrow));
        RaiseFrame();
    }
}
