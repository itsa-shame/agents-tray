using System.Windows.Input;
using AgentsToolkit.Protocol;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.UI.Common;
using AgentsToolkit.UI.Common.Controls;
using AgentsToolkit.UI.Components.Card.Models;
using AgentsToolkit.UI.Components.Settings.Helpers;
using AgentsToolkit.UI.Components.Settings.Models;
using AgentsToolkit.UI.Components.Settings.ViewModels.Editors;
using AgentsToolkit.UI.Resources;

namespace AgentsToolkit.UI.Components.Settings.ViewModels;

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
        _choose = new Command<string>(Choose);
        _rename = new Command<string>(StartRename);
        _selectRow = new Command<string>(SelectRow);
        ChooseAgentTypeCommand = new Command<AgentKind>(ChooseAgentType);
        AddRowCommand = new Command(AddRow);
        RemoveRowCommand = new Command(RemoveRow);
        RenameRowCommand = new Command(RenameRow);
        _renameEditor = new RenameEditor(SaveRename, CancelRename);
        Add = new AddSubscriptionEditor(ConfirmAddAsync, CancelAdd);
        AddFolder = new AddFolderEditor(ConfirmAddFolderAsync, CancelAddFolder);
        _record = new Command<HotkeyAction>(action => _ = RecordAsync(action));
        _toggleShortcutGroup = new Command<ShortcutGroup>(ToggleShortcutGroup);
        _selectShortcut = new Command<HotkeyAction>(SelectShortcut);
        ExpandAllShortcutsCommand = new Command(() => SetAllShortcutGroups(true));
        CollapseAllShortcutsCommand = new Command(() => SetAllShortcutGroups(false));
        EditShortcutCommand = new Command(() =>
        {
            if (_selectedShortcut is { } action) _ = RecordAsync(action);
        });
        RemoveShortcutCommand = new Command(RemoveShortcut);
        FindShortcutCommand = new Command(() => _ = FindShortcutAsync());
        _select = new Command<SettingsPageId>(SelectPage);
        _toggleSection = new Command<SettingsPageId>(ToggleSection);
        GoBackCommand = new Command(GoBack);
        GoForwardCommand = new Command(GoForward);
        UseLastFolderCommand = new Command(() => Change(draft => draft with { Folder = new FolderPin(null) }));
        PinFolderCommand = new Command(() => Change(draft => draft with { Folder = new FolderPin(PinnedFolderText) }));
        ChooseFolderCommand = new Command(() => _ = ChooseFolderAsync());
        ChooseLanguageCommand = new Command<Language>(language => Change(draft => draft with { Language = language }));
        OpenDataFolderCommand = new Command(_actions.OpenDataFolder);
        NewWindowCommand = new Command(() => Change(draft => draft with { Terminal = TerminalTarget.NewWindow }));
        NewTabCommand = new Command(() => Change(draft => draft with { Terminal = TerminalTarget.NewTab }));
        OkCommand = new Command(() =>
        {
            ApplyDraft();
            close();
        });
        ApplyCommand = new Command(ApplyDraft);
        CloseCommand = new Command(close);
        UpdateSearch();
    }

    /// <summary>Shows the current settings: called on every refresh and every settings change.</summary>
    /// <param name="tiles">The card's tiles: Claude subscriptions, then the signed-in Codex and Antigravity logins.</param>
    /// <param name="installed">The agents found on this machine; <paramref name="signedIn" /> the ones signed in.</param>
    public void Apply(IBackendState state, IReadOnlyList<AccountRow> tiles, IReadOnlyList<AgentKind> installed,
        IReadOnlyList<AgentKind> signedIn)
    {
        _config = state.Config;
        _tiles = tiles;
        _installed = installed;
        _signedIn = signedIn;
        T = state.Texts;
        DataFolder = state.Info.DataDir;
        _draft = _draft.Against(state.Config, SavedDefaultId);
        ShowSettings();
        if (IsVersionsPage) RefreshVersions(false);
    }

    /// <summary>
    ///     The settings closed: a recording in progress stops; the draft, edits, problems, the history and the
    ///     search are forgotten (the selected page stays for the next opening).
    /// </summary>
    public void Closed()
    {
        StopRecording();
        _problems = new Dictionary<HotkeyAction, string>();
        _draft = SettingsDraft.None;
        _selectedRowId = null;
        _selectedTileId = null;
        _addedFolders = [];
        _selectedShortcut = null;
        _foundShortcut = null;
        _shortcutFilter = "";
        Raise(nameof(ShortcutFilter));
        CancelEditing();
        ForgetHistory();
        ForgetVersionPicks();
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

        Raise(nameof(CanApply));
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