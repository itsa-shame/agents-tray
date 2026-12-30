using System.Windows.Input;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Memory.Helpers;
using AgentsToolkit.WinUI.Components.Memory.Models;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     The memory browser's window (docs/memory-browser/PLAN.md): every page of the shared memory with who added and last
///     changed it and when; a search in the pages' titles and texts, filters by project, kind and writer, an order; the
///     chosen page's text and versions, and its edit (<see cref="Open" />). The list is read when the window opens or
///     gets the focus and on Refresh; the search is the backend's, the filters and the order work on what was read.
/// </summary>
public sealed class MemoryBrowserViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>The search's words; the list follows a moment after the last key.</summary>
    public string Query
    {
        get => _query;
        set
        {
            if (Set(ref _query, value ?? "")) _ = SearchAsync();
        }
    }

    public IReadOnlyList<MemoryPageRow> Rows { get; private set; } = [];

    public IReadOnlyList<SelectOption> Projects { get; private set; } = [];

    public IReadOnlyList<SelectOption> Kinds { get; private set; } = [];

    public IReadOnlyList<SelectOption> Writers { get; private set; } = [];

    public IReadOnlyList<SelectOption> Sorts { get; private set; } = [];

    // The boxes compare a value with an option's as objects.
    public object SelectedProject => _filter.Project;

    public object SelectedKind => _filter.Kind;

    public object SelectedWriter => _filter.Writer;

    public object SelectedSort => _sort;

    /// <summary>The store's own reports are listed too; off when the window opens, and they are not counted then.</summary>
    public bool ShowsUpkeep => _filter.Upkeep;

    /// <summary>The largest first: the newest, or Z to A.</summary>
    public bool IsDescending => _descending;

    /// <summary>What a click on the direction's button would do.</summary>
    public string DirectionTip => _descending ? T.MemoryBrowserAscending : T.MemoryBrowserDescending;

    /// <summary>"12 of 412 pages".</summary>
    public string CountText => _read ? Texts.Fill(T.MemoryBrowserCount, Rows.Count, ShowsUpkeep ? _total : _total - _upkeep) : "";

    public bool IsReading => _reading > 0;

    /// <summary>Read, and nothing to list: the memory is empty, or nothing matches.</summary>
    public string EmptyText => !_read || Rows.Count > 0 || HasError ? ""
        : _total == 0 && _query.Length == 0 ? T.MemoryBrowserEmpty
        : T.MemoryBrowserNoMatch;

    public bool IsEmpty => EmptyText.Length > 0;

    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>The chosen page.</summary>
    public MemoryPageViewModel Open { get; }

    public ICommand ChooseProjectCommand { get; }

    public ICommand ChooseKindCommand { get; }

    public ICommand ChooseWriterCommand { get; }

    public ICommand ChooseSortCommand { get; }

    public ICommand TurnCommand { get; }

    public ICommand ToggleUpkeepCommand { get; }

    public ICommand RefreshCommand { get; }

    /// <summary>How long after the last key the search starts.</summary>
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(250);

    private readonly IMemoryBrowserActions _actions;
    private readonly Func<Task> _pause;
    private bool _descending = MemoryPageList.StartsDescending(MemorySort.Changed);
    private string? _error;
    private MemoryFilter _filter = new();
    private IReadOnlyList<MemoryPageInfo> _pages = [];
    private string _query = "";
    private bool _read;
    private int _reading;
    private MemorySort _sort = MemorySort.Changed;
    private Texts _texts;
    private int _ticket;
    private int _total;
    private int _upkeep;

    /// <param name="pause">The wait after a key before the search starts; null: a moment. Tests give none.</param>
    public MemoryBrowserViewModel(IMemoryBrowserActions actions, Texts texts, Func<Task>? pause = null)
    {
        _actions = actions;
        _texts = texts;
        _pause = pause ?? (() => Task.Delay(TypingPause));
        Open = new MemoryPageViewModel(actions, texts);
        Open.Saved += (_, _) => _ = ShowSavedAsync();
        ChooseProjectCommand = new RelayCommand<string>(project => Narrow(_filter with { Project = project }));
        ChooseKindCommand = new RelayCommand<string>(kind => Narrow(_filter with { Kind = kind }));
        ChooseWriterCommand = new RelayCommand<string>(writer => Narrow(_filter with { Writer = writer }));
        ChooseSortCommand = new RelayCommand<MemorySort>(sort => Order(sort, MemoryPageList.StartsDescending(sort)));
        TurnCommand = new RelayCommand(() => Order(_sort, !_descending));
        ToggleUpkeepCommand = new RelayCommand(() =>
        {
            _filter = _filter with { Upkeep = !_filter.Upkeep };
            ShowOptions();
            ShowRows();
        });
        RefreshCommand = new RelayCommand(() => _ = ReadAsync());
        ShowOptions();
    }

    /// <summary>The pages for the present query read again; of several readings under way the last one's answer shows.</summary>
    public async Task ReadAsync()
    {
        var ticket = ++_ticket;
        var query = _query.Trim();
        _reading++;
        Raise(nameof(IsReading));
        try
        {
            var pages = await _actions.MemoryPagesAsync(query);
            if (ticket == _ticket) Show(pages, query.Length > 0);
        }
        catch (BackendException error)
        {
            if (ticket == _ticket) Error = $"{T.ActionError}: {error.Message}";
        }
        finally
        {
            _reading--;
            Raise(nameof(IsReading));
            RaiseCounts();
        }
    }

    /// <summary>The pages as <c>memory.pages</c> gave them.</summary>
    /// <param name="searched">They are a search's: how many there are in all stays as it was.</param>
    public void Show(IReadOnlyList<MemoryPageInfo> pages, bool searched = false)
    {
        Error = null;
        if (!searched)
        {
            _total = pages.Count;
            _upkeep = pages.Count(MemoryPageList.IsUpkeep);
        }

        // The same again (the window got the focus back): the rows stay, with the place the list is scrolled to.
        if (_read && pages.SequenceEqual(_pages)) return;

        _read = true;
        _pages = pages;
        ShowOptions();
        ShowRows();
        // The open page was changed meanwhile: its new text and version are read, unless it is being edited.
        if (!Open.IsEditing && Open.Page is { } open && Rows.FirstOrDefault(row => row.IsOf(open)) is { } row &&
            row.Page.Changed != open.Changed)
            _ = Open.ShowAsync(row.Page);
    }

    /// <summary>The language, a subscription's or a server's name changed.</summary>
    public void ShowTexts(Texts texts)
    {
        T = texts;
        Open.ShowTexts(texts);
        ShowOptions();
        ShowRows();
        Raise(nameof(DirectionTip));
    }

    private async Task SearchAsync()
    {
        var typed = _query;
        await _pause();
        if (typed == _query) await ReadAsync();
    }

    private void Narrow(MemoryFilter filter)
    {
        _filter = filter;
        RaiseChoices();
        ShowRows();
    }

    private void Order(MemorySort sort, bool descending)
    {
        _sort = sort;
        _descending = descending;
        RaiseChoices();
        ShowRows();
    }

    private void ShowRows()
    {
        var names = new Dictionary<MemoryWriter, string>();
        Rows = MemoryPageList.View(_pages, _filter, _sort, _descending, Name)
            .Select(page => new MemoryPageRow(T, page, Name, chosen => _ = SelectAsync(chosen))).ToList();
        foreach (var row in Rows) row.IsSelected = row.IsOf(Open.Page);
        Raise(nameof(Rows));
        RaiseCounts();
        return;

        string Name(MemoryWriter writer)
        {
            return names.TryGetValue(writer, out var known) ? known : names[writer] = _actions.MemoryWriterName(writer);
        }
    }

    /// <summary>Whether the open page may be left: nothing is being edited, or the user lets the edit go.</summary>
    public async Task<bool> MayLeaveAsync()
    {
        return !Open.HasChanges || await _actions.DropMemoryEditAsync();
    }

    private async Task SelectAsync(MemoryPageRow chosen)
    {
        if (!await MayLeaveAsync()) return;

        foreach (var row in Rows) row.IsSelected = ReferenceEquals(row, chosen);
        await Open.ShowAsync(chosen.Page);
    }

    /// <summary>After a save: the list again, and the page with its new version, also when the search leaves it out now.</summary>
    private async Task ShowSavedAsync()
    {
        await ReadAsync();
        if (Open.Page is not { } saved || Rows.Any(row => row.IsOf(saved))) return;

        try
        {
            var pages = await _actions.MemoryPagesAsync("");
            if (Open.Page == saved && pages.FirstOrDefault(page => page.IsSamePage(saved)) is { } now)
                await Open.ShowAsync(now);
        }
        catch (BackendException error)
        {
            Error = $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>The boxes' options from the pages read; a chosen value nothing has now stays listed, so it can be seen.</summary>
    private void ShowOptions()
    {
        var pages = _pages.Where(page => _filter.Upkeep || !MemoryPageList.IsUpkeep(page)).ToList();
        Projects = Options(T.MemoryBrowserAllProjects, pages.Select(page => page.Project), _filter.Project,
            project => MemoryWords.Project(T, project));
        Kinds = Options(T.MemoryBrowserAllKinds, pages.Select(page => page.Kind), _filter.Kind,
            kind => MemoryWords.Kind(T, kind));
        Writers = Options(T.MemoryBrowserAllWriters,
            pages.SelectMany(page => new[] { page.AddedBy, page.ChangedBy }).Distinct().Select(_actions.MemoryWriterName),
            _filter.Writer, name => name);
        Sorts =
        [
            new SelectOption(MemorySort.Changed, T.MemorySortChanged), new SelectOption(MemorySort.Added, T.MemorySortAdded),
            new SelectOption(MemorySort.Title, T.MemorySortTitle), new SelectOption(MemorySort.Project, T.MemorySortProject),
            new SelectOption(MemorySort.Writer, T.MemorySortWriter)
        ];
        Raise(nameof(Projects));
        Raise(nameof(Kinds));
        Raise(nameof(Writers));
        Raise(nameof(Sorts));
        RaiseChoices();
    }

    private static List<SelectOption> Options(string all, IEnumerable<string> values, string chosen,
        Func<string, string> text)
    {
        return
        [
            new SelectOption("", all),
            .. values.Append(chosen).Where(value => value.Length > 0).Distinct(StringComparer.Ordinal)
                .Select(value => new SelectOption(value, text(value)))
                .OrderBy(option => option.Text, StringComparer.CurrentCultureIgnoreCase)
        ];
    }

    private void RaiseChoices()
    {
        Raise(nameof(SelectedProject));
        Raise(nameof(SelectedKind));
        Raise(nameof(SelectedWriter));
        Raise(nameof(SelectedSort));
        Raise(nameof(ShowsUpkeep));
        Raise(nameof(IsDescending));
        Raise(nameof(DirectionTip));
    }

    private void RaiseCounts()
    {
        Raise(nameof(CountText));
        Raise(nameof(EmptyText));
        Raise(nameof(IsEmpty));
    }
}
