using System.Windows.Input;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Protocol;
using AgentsToolkit.WinUI.Common;
using AgentsToolkit.WinUI.Common.Controls;
using AgentsToolkit.WinUI.Components.Card.Models;
using AgentsToolkit.WinUI.Components.Folders.ViewModels;
using AgentsToolkit.WinUI.Components.Machines.ViewModels;
using AgentsToolkit.WinUI.Components.Memory.ViewModels;
using AgentsToolkit.WinUI.Components.Toolkit.ViewModels;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Components.Settings.Models;
using AgentsToolkit.WinUI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels;

/// <summary>
///     The settings window, laid out like an IDE's: a search and the tree of sections and pages on the left
///     (SettingsTree: appearance and behavior with the language and the system settings, agents, launch with
///     the folder and the terminal (Windows), keyboard shortcuts (where the platform has them)), the selected
///     page on the right under its breadcrumbs and back / forward buttons, OK / Cancel / Apply at the bottom:
///     choices are drafted until OK or Apply (SettingsDraft). Shown in a window of its own (SettingsPage) or,
///     narrower, in place of the card's content.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public Texts T
    {
        get => _texts;
        private set => Set(ref _texts, value);
    }

    /// <summary>A folder is pinned ("Always this folder" checked), else "Last used" is.</summary>
    public bool FolderPinned
    {
        get => _folderPinned;
        private set
        {
            if (Set(ref _folderPinned, value)) Raise(nameof(FolderLastUsed));
        }
    }

    public bool FolderLastUsed => !FolderPinned;

    /// <summary>Where "Last used" starts agents now: the last folder, else home.</summary>
    public string LastFolderText
    {
        get => _lastFolderText;
        private set => Set(ref _lastFolderText, value);
    }

    /// <summary>The pinned folder, or the one "Always this folder" would pin (the current default).</summary>
    public string PinnedFolderText
    {
        get => _pinnedFolderText;
        private set => Set(ref _pinnedFolderText, value);
    }

    public string DataFolder
    {
        get => _dataFolder;
        private set => Set(ref _dataFolder, value);
    }

    /// <summary>The languages, each named in itself.</summary>
    public IReadOnlyList<SelectOption> LanguageOptions { get; } =
        LanguageCodes.All.Select(language => new SelectOption(language, Texts.For(language).LanguageName)).ToList();

    public object SelectedLanguage => _language;

    public bool TerminalNewWindow => _terminal == TerminalTarget.NewWindow;

    public bool TerminalNewTab => _terminal == TerminalTarget.NewTab;

    /// <summary>Linux: the terminal emulator as typed (drafted as typed); empty picks one automatically.</summary>
    public string TerminalAppText
    {
        get => _terminalAppText;
        set
        {
            if (Set(ref _terminalAppText, value ?? ""))
                Change(draft => draft with { TerminalApp = TerminalAppChoice.From(value) });
        }
    }

    /// <summary>
    ///     The empty terminal field's hint: the terminal an empty field picks now (asked once per opening; empty until the
    ///     backend answers).
    /// </summary>
    public string TerminalAppHint
    {
        get
        {
            if (!_hasTerminalApp) return "";

            if (_automaticTerminal is { } terminal) return T.AutomaticTerminal(terminal);

            if (!_findingTerminal) _ = FindAutomaticTerminalAsync();
            return "";
        }
    }

    public ICommand UseLastFolderCommand { get; }

    public ICommand PinFolderCommand { get; }

    public ICommand ChooseFolderCommand { get; }

    public ICommand ChooseLanguageCommand { get; }

    public ICommand OpenDataFolderCommand { get; }

    public ICommand NewWindowCommand { get; }

    public ICommand NewTabCommand { get; }

    /// <summary>Closes without saving the draft: Cancel, the card's ×, Esc, the window's close button.</summary>
    public ICommand CloseCommand { get; }

    private readonly ISettingsActions _actions;
    private readonly ICommand _choose;
    private AppConfig? _config;
    private IBackendState? _state;
    private string _dataFolder = "";
    private bool _folderPinned;
    private Language _language;
    private string _lastFolderText = "";
    private string _pinnedFolderText = "";
    private TerminalTarget _terminal;
    private string _terminalAppText = "";
    private string? _automaticTerminal;
    private bool _findingTerminal;
    private readonly bool _hasTerminalApp;
    private Texts _texts;

    /// <param name="terminal">The terminal page the platform has (Windows Terminal, a Linux emulator), if any.</param>
    /// <param name="showHotkeys">The keyboard shortcuts page (where the platform has global shortcuts).</param>
    /// <param name="close">Closes the settings (in the card or their window); <see cref="Closed" /> follows.</param>
    public SettingsViewModel(ISettingsActions actions, Texts texts, TerminalSetting terminal, bool showHotkeys,
        Action close)
    {
        _actions = actions;
        _texts = texts;
        _nodes = SettingsTree.For(terminal, showHotkeys);
        _hasTerminalApp = terminal == TerminalSetting.Emulator;
        _selectedPage = SettingsTree.FirstPage(_nodes);
        Machines = new MachinesViewModel(actions, texts, ShowPage, OpenSheet);
        FolderSync = new FolderSyncViewModel(actions, texts, () => SelectPage(SettingsPageId.Machines), OpenSheet);
        Mutagen = new MutagenViewModel(actions, texts);
        Memory = new MemoryViewModel(actions, texts, OpenSheet);
        Toolkit = new ToolkitViewModel(actions, texts, OpenSheet, ToolkitFolderName);
        Toolkit.PropertyChanged += (_, change) => OnToolkitChanged(change.PropertyName);
        _choose = new RelayCommand<string>(Choose);
        _edit = new RelayCommand<string>(OpenSubscription);
        _selectRow = new RelayCommand<string>(SelectRow);
        ChooseAgentTypeCommand = new RelayCommand<AgentKind>(ChooseAgentType);
        ChooseBrowserProfileCommand = new RelayCommand<string>(ChooseBrowserProfile);
        OpenBrowserCommand = new RelayCommand(OpenBrowser);
        NewBrowserProfileCommand = new RelayCommand(() => _ = NewBrowserProfileAsync());
        ChooseSubscriptionsMachineCommand = new RelayCommand<string>(ChooseSubscriptionsMachine);
        AddRowCommand = new RelayCommand(AddRow);
        RemoveRowCommand = new RelayCommand(RemoveRow);
        EditRowCommand = new RelayCommand(EditRow);
        Sync = new SyncEditor(texts, ConfirmSyncAsync, CancelSync);
        MakeMasterCommand = new RelayCommand(() => _ = MakeMasterAsync());
        TakeFromMasterCommand = new RelayCommand(() => StartSync(SyncDirection.FromMaster));
        GiveToMasterCommand = new RelayCommand(() => StartSync(SyncDirection.ToMaster));
        _record = new RelayCommand<HotkeyAction>(action => _ = RecordAsync(action));
        _toggleShortcutGroup = new RelayCommand<ShortcutGroup>(ToggleShortcutGroup);
        _selectShortcut = new RelayCommand<HotkeyAction>(SelectShortcut);
        ExpandAllShortcutsCommand = new RelayCommand(() => SetAllShortcutGroups(true));
        CollapseAllShortcutsCommand = new RelayCommand(() => SetAllShortcutGroups(false));
        EditShortcutCommand = new RelayCommand(() =>
        {
            if (_selectedShortcut is { } action) _ = RecordAsync(action);
        });
        RemoveShortcutCommand = new RelayCommand(RemoveShortcut);
        FindShortcutCommand = new RelayCommand(() => _ = FindShortcutAsync());
        _select = new RelayCommand<SettingsPageId>(SelectPage);
        _toggleSection = new RelayCommand<SettingsPageId>(ToggleSection);
        GoBackCommand = new RelayCommand(GoBack);
        GoForwardCommand = new RelayCommand(GoForward);
        UseLastFolderCommand = new RelayCommand(() => Change(draft => draft with { Folder = new FolderPin(null) }));
        PinFolderCommand = new RelayCommand(() => Change(draft => draft with { Folder = new FolderPin(PinnedFolderText) }));
        ChooseFolderCommand = new RelayCommand(() => _ = ChooseFolderAsync());
        ChooseLanguageCommand = new RelayCommand<Language>(language => Change(draft => draft with { Language = language }));
        OpenDataFolderCommand = new RelayCommand(_actions.OpenDataFolder);
        NewWindowCommand = new RelayCommand(() => Change(draft => draft with { Terminal = TerminalTarget.NewWindow }));
        NewTabCommand = new RelayCommand(() => Change(draft => draft with { Terminal = TerminalTarget.NewTab }));
        OkCommand = new RelayCommand(() =>
        {
            if (!CanSave) return;

            ApplyDraft();
            close();
        });
        ApplyCommand = new RelayCommand(ApplyDraft);
        CloseCommand = new RelayCommand(close);
        UpdateSearch();
    }

    /// <summary>Shows the current settings: called on every refresh and every settings change.</summary>
    /// <param name="tiles">
    ///     Every subscription of every machine (hidden tiles too): this computer's, then each server's; each page
    ///     takes the ones it lists.
    /// </param>
    /// <param name="scan">The card's last scan: the agents installed and signed in on each machine.</param>
    public void Apply(IBackendState state, IReadOnlyList<AccountRow> tiles, Domain.Sessions.SessionsSnapshot scan)
    {
        _state = state;
        _config = state.Config;
        _tiles = tiles;
        _scan = scan;
        _installed = scan.Installed;
        _signedIn = scan.SignedIn;
        if (!ReferenceEquals(T, state.Texts))
        {
            Machines.ShowTexts(state.Texts);
            FolderSync.ShowTexts(state.Texts);
            Mutagen.ShowTexts(state.Texts);
            Memory.ShowTexts(state.Texts);
            Toolkit.ShowTexts(state.Texts);
            Sheet?.ShowTexts(state.Texts);
        }

        T = state.Texts;
        DataFolder = state.Info.DataDir;
        Narrow(state.Config);
        ShowSettings();
        if (IsVersionsPage) RefreshVersions(false);
        if (IsMethodPage) RefreshLaunchApps(false);
    }

    /// <summary>
    ///     The settings closed: a recording in progress stops; the draft, edits, problems, the history and the
    ///     search are forgotten (the selected page stays for the next opening).
    /// </summary>
    public void Closed()
    {
        CloseSheet();
        StopRecording();
        _problems = new Dictionary<HotkeyAction, string>();
        _draft = SettingsDraft.None;
        _applying = SettingsDraft.None;
        _serverVersions = new Dictionary<string, VersionChoices>();
        _selectedRowKey = null;
        _selectedTileId = null;
        _selectedToken = null;
        TokenNote = "";
        _addedFolders = [];
        _selectedShortcut = null;
        _foundShortcut = null;
        _shortcutFilter = "";
        Raise(nameof(ShortcutFilter));
        CancelEditing();
        ForgetHistory();
        ForgetVersionPicks();
        ForgetMethods();
        _configScope = ConfigurationsPage.AllScope;
        ForgetBrowsers();
        _automaticTerminal = null;
        Query = "";
        ShowSettings();
    }

    /// <summary>Asks the backend which terminal an empty field picks, then shows it in the hint.</summary>
    private async Task FindAutomaticTerminalAsync()
    {
        _findingTerminal = true;
        try
        {
            _automaticTerminal = await _actions.AutomaticTerminalAsync();
        }
        finally
        {
            _findingTerminal = false;
        }

        Raise(nameof(TerminalAppHint));
    }

    /// <summary>What the pages show: the saved settings with the draft over them.</summary>
    private void ShowSettings()
    {
        if (_config is { } config)
        {
            var pinned = _draft.Folder is { } pin ? pin.Folder : config.PinnedFolder;
            FolderPinned = pinned is not null;
            LastFolderText = config.LastFolder ?? config.Home;
            PinnedFolderText = pinned ?? config.DefaultFolder;
            var language = _draft.Language ?? config.Language;
            if (_language != language)
            {
                _language = language;
                Raise(nameof(SelectedLanguage));
            }

            SetChoice(ref _terminal, _draft.Terminal ?? config.Terminal, nameof(TerminalNewWindow),
                nameof(TerminalNewTab));
            ShowTerminalApp(_draft.TerminalApp is { } app ? app.App : config.TerminalApp);
        }

        ShowMethods();
        ShowMcp();
        Raise(nameof(CanApply));
        Raise(nameof(CanSave));
        UpdateSearch();
    }

    /// <summary>
    ///     The terminal field follows the saved or drafted value, but not while it only differs from it in what typing
    ///     leaves (spaces around the name): rewriting it then would move the caret.
    /// </summary>
    private void ShowTerminalApp(string? app)
    {
        if (TerminalAppChoice.From(_terminalAppText).App != app)
        {
            _terminalAppText = app ?? "";
            Raise(nameof(TerminalAppText));
        }

        Raise(nameof(TerminalAppHint));
    }

    /// <summary>A two-way choice (the terminal): both of its "checked" properties change together.</summary>
    private void SetChoice<TValue>(ref TValue field, TValue value, string first, string second)
    {
        if (EqualityComparer<TValue>.Default.Equals(field, value)) return;

        field = value;
        Raise(first);
        Raise(second);
    }
}