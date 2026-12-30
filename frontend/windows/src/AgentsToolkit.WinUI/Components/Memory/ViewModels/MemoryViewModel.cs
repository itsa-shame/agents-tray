using System.Windows.Input;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Common.Sheets;
using AgentsToolkit.WinUI.Common.Text;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Memory.ViewModels;

/// <summary>
///     Settings › Agents › Memory (docs/shared-memory/PLAN.md, decision 4): the switch of the shared memory and what its
///     store is on this computer, as <c>memory.info</c> and <c>memory.changed</c> tell it. Its state (off, downloading
///     with how far, starting, running, failed with the reason), its version, program, data folder with its size, and
///     its address while it runs. The switch saves at once: it is no part of the settings' draft.
/// </summary>
public sealed class MemoryViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>The facts were read at least once: the page shows them (before that, nothing but the help).</summary>
    public bool HasInfo => _info is not null;

    public bool IsEnabled => _info?.Enabled == true;

    /// <summary>The switch answers: the facts are here and no change of it is on its way.</summary>
    public bool CanToggle => HasInfo && !_busy;

    public string StateText => _info switch
    {
        null => "",
        { State: MemoryState.Downloading, DownloadedBytes: { } done, DownloadBytes: { } total and > 0 } =>
            Texts.Fill(T.MemoryStateDownloadingOf, Formatting.Size(done, T.Language), Formatting.Size(total, T.Language)),
        { State: MemoryState.Downloading } => T.MemoryStateDownloading,
        { State: MemoryState.Starting } => T.MemoryStateStarting,
        { State: MemoryState.Running } => T.MemoryStateRunning,
        { State: MemoryState.Failed } => T.MemoryStateFailed,
        _ => T.MemoryStateOff
    };

    public StateLevel StateLevel => _info?.State switch
    {
        MemoryState.Downloading or MemoryState.Starting => StateLevel.Busy,
        MemoryState.Failed => StateLevel.Critical,
        _ => StateLevel.Normal
    };

    public bool IsDownloading => _info?.State == MemoryState.Downloading;

    /// <summary>The download so far, 0 to 100.</summary>
    public double Percent => _info is { DownloadedBytes: { } done, DownloadBytes: { } total and > 0 }
        ? Math.Clamp(done * 100.0 / total, 0, 100)
        : 0;

    public string VersionText => _info is not { } info ? ""
        : info.Installed ? info.Version
        : Texts.Fill(T.MemoryNotDownloaded, info.Version);

    public string ProgramText => _info?.Executable ?? "";

    public string DataFolderText => _info?.DataFolder ?? "";

    /// <summary>The data folder's size as last measured (a change carries none).</summary>
    public string SizeText => _dataBytes is { } bytes ? Formatting.Size(bytes, T.Language) : "";

    public string AddressText => _info?.Url ?? "";

    public bool HasAddress => AddressText.Length > 0;

    /// <summary>Why the store is not running, or why the last call failed; null otherwise.</summary>
    public string? Error
    {
        get => _error;
        private set
        {
            if (Set(ref _error, value)) Raise(nameof(HasError));
        }
    }

    public bool HasError => Error is not null;

    /// <summary>The store failed and nothing is on its way: Try again starts it once more.</summary>
    public bool CanRetry => _info?.State == MemoryState.Failed && !_busy;

    /// <summary>The store runs: its pages can be browsed.</summary>
    public bool ShowBrowse => _info?.State == MemoryState.Running;

    /// <summary>"Browse the memory…": the browser in a window of its own.</summary>
    public ICommand BrowseCommand { get; }

    /// <summary>The store runs: the agents' own notes can be looked for and imported.</summary>
    public bool ShowImport => _info?.State == MemoryState.Running;

    /// <summary>The import of the agents' own notes, worked in its sheet.</summary>
    public MemoryImportViewModel Import { get; }

    /// <summary>"Scan for built-in memories…": the import's sheet over the settings, which reads the folders at once.</summary>
    public ICommand OpenImportCommand { get; }

    public ICommand ToggleCommand { get; }

    public ICommand RetryCommand { get; }

    /// <summary>Clean all is offered where the store is installed: there is something to empty.</summary>
    public bool ShowClean => _info?.Installed == true;

    public bool CanClean => ShowClean && !_busy;

    /// <summary>The line after a clean; null before one and once the store is switched.</summary>
    public string? Cleaned => _cleaned ? T.MemoryCleaned : null;

    public bool HasCleaned => _cleaned;

    public ICommand CleanCommand { get; }

    private readonly IMemoryActions _actions;
    private readonly Action<SheetViewModel> _openSheet;
    private bool _busy;
    private bool _cleaned;
    private long? _dataBytes;
    private string? _error;
    private MemoryImportSheetViewModel? _importSheet;
    private MemoryInfo? _info;
    private int _reads;
    private Texts _texts;

    /// <param name="openSheet">Opens a sheet over the settings window.</param>
    public MemoryViewModel(IMemoryActions actions, Texts texts, Action<SheetViewModel> openSheet)
    {
        _actions = actions;
        _texts = texts;
        _openSheet = openSheet;
        Import = new MemoryImportViewModel(actions, texts);
        BrowseCommand = new RelayCommand(actions.OpenMemoryBrowser);
        OpenImportCommand = new RelayCommand(OpenImport);
        ToggleCommand = new RelayCommand(() => _ = SetEnabledAsync(!IsEnabled));
        RetryCommand = new RelayCommand(() => _ = SetEnabledAsync(true));
        CleanCommand = new RelayCommand(() => _ = CleanAsync());
    }

    public void ShowTexts(Texts texts)
    {
        T = texts;
        Import.ShowTexts(texts);
        if (_info is { } info) Show(info);
    }

    /// <summary>The page shows: the facts are read again, with the data folder's size.</summary>
    public void Refresh()
    {
        _ = ReadAsync();
    }

    /// <summary>The facts as <c>memory.info</c> or <c>memory.changed</c> gave them.</summary>
    public void Show(MemoryInfo info)
    {
        // What was found in the agents' folders belongs to a running store; so does the import's sheet.
        if (_info?.State == MemoryState.Running && info.State != MemoryState.Running)
        {
            _importSheet?.Close();
            Import.Reset();
        }
        _info = info;
        if (info.DataBytes is { } bytes) _dataBytes = bytes;
        Error = info.State == MemoryState.Failed
            ? string.Join(' ', new[] { T.MemoryProblemText(info.Problem), info.Error?.Trim() }
                .Where(part => part is { Length: > 0 }))
            : null;
        RaiseFacts();
    }

    /// <summary>Reads the facts; of two reads under way the later one's answer shows.</summary>
    public async Task ReadAsync()
    {
        var read = ++_reads;
        try
        {
            var info = await _actions.MemoryInfoAsync();
            if (read == _reads) Show(info);
        }
        catch (BackendException error)
        {
            if (read == _reads) Error = $"{T.ActionError}: {error.Message}";
        }
    }

    /// <summary>The switch, or Try again: the backend saves the setting and answers with the store's new state.</summary>
    public async Task SetEnabledAsync(bool enabled)
    {
        if (_busy) return;

        _busy = true;
        _cleaned = false;
        Error = null;
        RaiseFacts();
        try
        {
            _reads++;
            var info = await _actions.SetMemoryEnabledAsync(enabled);
            _busy = false;
            Show(info);
        }
        catch (BackendException error)
        {
            _busy = false;
            Error = $"{T.ActionError}: {error.Message}";
            RaiseFacts();
        }
    }

    /// <summary>
    ///     Clean all: after a yes to the question, everything the store holds is removed; what was found for an
    ///     import is forgotten with it.
    /// </summary>
    public async Task CleanAsync()
    {
        if (!CanClean) return;

        _busy = true;
        _cleaned = false;
        Error = null;
        RaiseFacts();
        try
        {
            _reads++;
            var info = await _actions.CleanMemoryAsync();
            _busy = false;
            if (info is null)
            {
                RaiseFacts();
                return;
            }

            Import.Reset();
            _cleaned = true;
            Show(info);
        }
        catch (BackendException error)
        {
            _busy = false;
            Error = $"{T.ActionError}: {error.Message}";
            RaiseFacts();
        }
    }

    /// <summary>The import's sheet, reading the folders as it opens; only while the store runs.</summary>
    private void OpenImport()
    {
        if (!ShowImport) return;

        var sheet = new MemoryImportSheetViewModel(Import, T);
        sheet.Closed += (_, _) =>
        {
            if (ReferenceEquals(_importSheet, sheet)) _importSheet = null;
        };
        _importSheet = sheet;
        _openSheet(sheet);
        _ = sheet.StartAsync();
    }

    private void RaiseFacts()
    {
        Raise(nameof(ShowClean));
        Raise(nameof(CanClean));
        Raise(nameof(Cleaned));
        Raise(nameof(HasCleaned));
        Raise(nameof(HasInfo));
        Raise(nameof(IsEnabled));
        Raise(nameof(CanToggle));
        Raise(nameof(StateText));
        Raise(nameof(StateLevel));
        Raise(nameof(IsDownloading));
        Raise(nameof(Percent));
        Raise(nameof(VersionText));
        Raise(nameof(ProgramText));
        Raise(nameof(DataFolderText));
        Raise(nameof(SizeText));
        Raise(nameof(AddressText));
        Raise(nameof(HasAddress));
        Raise(nameof(CanRetry));
        Raise(nameof(ShowBrowse));
        Raise(nameof(ShowImport));
    }
}
