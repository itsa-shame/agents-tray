using System.Windows.Input;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Text;

namespace AgentsTray.UI.Card;

/// <summary>What the settings change; implemented by the shell's AgentActions.</summary>
public interface ISettingsActions
{
    /// <summary>Makes the subscription or login the default (its agent, and for Claude the subscription).</summary>
    void UseAccount(AccountRow row);

    /// <summary>Renames a Claude subscription; returns the error text, or null when it was renamed.</summary>
    string? RenameAccount(string id, string name);

    /// <summary>Removes a Claude subscription after asking.</summary>
    Task RemoveAccountAsync(AccountRow row);

    /// <summary>Adds a Claude subscription; returns the error text, or null when it was added.</summary>
    Task<string?> AddAccountAsync(string name, string token);

    /// <summary>Opens a terminal running <c>claude setup-token</c>.</summary>
    void OpenSetupToken();

    /// <summary>Signs Codex or Antigravity in, in a terminal.</summary>
    void SignIn(AgentKind agent);

    /// <summary>New agents always start in <paramref name="folder"/>; null = in the last folder.</summary>
    void PinFolder(string? folder);

    /// <summary>Picks a folder and pins it.</summary>
    Task ChoosePinnedFolderAsync();

    void SetLanguage(Language language);

    void OpenDataFolder();

    /// <summary>Windows Terminal: new agents in a new window or a tab of the last one.</summary>
    void SetTerminal(TerminalTarget terminal);

    /// <summary>Saves an action's shortcut (null clears it).</summary>
    void SetHotkey(HotkeyAction action, Hotkey? hotkey);

    /// <summary>The next key combination, or null when cancelled.</summary>
    Task<KeyChord?> RecordHotkeyAsync();

    void CancelHotkeyRecording();
}

/// <summary>An action's shortcut as the settings show it: its keys, "Not set" or "Press keys…", and a problem when there is one.</summary>
public sealed record HotkeyItem(
    HotkeyAction Action, string Name, string Text, bool IsSet, bool IsRecording, string? Problem, bool IsMatch, string ClearTip,
    ICommand Record, ICommand Clear)
{
    public bool HasProblem => Problem is not null;
}

/// <summary>
/// The settings window, laid out like an IDE's: a search and the pages on the left (general: language and
/// data folder; agents: the default one; folders: the default one; terminal (Windows); keyboard shortcuts
/// (where the platform has them)), the selected page on the right. Shown in a window of its own
/// (SettingsPage) or, narrower, in place of the card's content.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsActions _actions;
    private readonly ICommand _choose;
    private Texts _texts;
    private AppConfig? _config;
    private bool _folderPinned;
    private string _lastFolderText = "";
    private string _pinnedFolderText = "";
    private string _dataFolder = "";
    private Language _language;
    private TerminalTarget _terminal;

    /// <param name="windowsTerminal">The terminal page (Windows Terminal: new window or tab).</param>
    /// <param name="showHotkeys">The keyboard shortcuts page (where the platform has global shortcuts).</param>
    public SettingsViewModel(ISettingsActions actions, Texts texts, bool windowsTerminal, bool showHotkeys, Action close)
    {
        _actions = actions;
        _texts = texts;
        _pages = SettingsSearch.PagesFor(windowsTerminal, showHotkeys);
        _choose = new Command<string>(Choose);
        _rename = new Command<string>(StartRename);
        _remove = new Command<string>(id => _ = RemoveAsync(id));
        _toggle = new Command<AgentKind>(Toggle);
        _startAdd = new Command(StartAdd);
        _signIn = new Command<AgentKind>(_actions.SignIn);
        _renameEditor = new RenameEditor(SaveRename, CancelRename);
        _addEditor = new AddSubscriptionEditor(ConfirmAddAsync, CancelAdd, _actions.OpenSetupToken);
        _record = new Command<HotkeyAction>(action => _ = RecordAsync(action));
        _clear = new Command<HotkeyAction>(Clear);
        _select = new Command<SettingsPageId>(page => SelectedPage = page);
        UseLastFolderCommand = new Command(() => _actions.PinFolder(null));
        PinFolderCommand = new Command(() => _actions.PinFolder(_config?.PinnedFolder ?? _config?.DefaultFolder));
        ChooseFolderCommand = new Command(() => _ = _actions.ChoosePinnedFolderAsync());
        EnglishCommand = new Command(() => _actions.SetLanguage(Language.En));
        RussianCommand = new Command(() => _actions.SetLanguage(Language.Ru));
        OpenDataFolderCommand = new Command(_actions.OpenDataFolder);
        NewWindowCommand = new Command(() => _actions.SetTerminal(TerminalTarget.NewWindow));
        NewTabCommand = new Command(() => _actions.SetTerminal(TerminalTarget.NewTab));
        CloseCommand = new Command(close);
        UpdateSearch();
    }

    public Texts T { get => _texts; private set => Set(ref _texts, value); }

    /// <summary>A folder is pinned ("Always this folder" checked), else "Last used" is.</summary>
    public bool FolderPinned
    {
        get => _folderPinned;
        private set
        {
            if (Set(ref _folderPinned, value))
            {
                Raise(nameof(FolderLastUsed));
            }
        }
    }

    public bool FolderLastUsed => !FolderPinned;

    /// <summary>Where "Last used" starts agents now: the last folder, else home.</summary>
    public string LastFolderText { get => _lastFolderText; private set => Set(ref _lastFolderText, value); }

    /// <summary>The pinned folder, or the one "Always this folder" would pin (the current default).</summary>
    public string PinnedFolderText { get => _pinnedFolderText; private set => Set(ref _pinnedFolderText, value); }

    public string DataFolder { get => _dataFolder; private set => Set(ref _dataFolder, value); }

    public bool IsEnglish => _language == Language.En;

    public bool IsRussian => _language == Language.Ru;

    public bool TerminalNewWindow => _terminal == TerminalTarget.NewWindow;

    public bool TerminalNewTab => _terminal == TerminalTarget.NewTab;

    public ICommand UseLastFolderCommand { get; }
    public ICommand PinFolderCommand { get; }
    public ICommand ChooseFolderCommand { get; }
    public ICommand EnglishCommand { get; }
    public ICommand RussianCommand { get; }
    public ICommand OpenDataFolderCommand { get; }
    public ICommand NewWindowCommand { get; }
    public ICommand NewTabCommand { get; }
    public ICommand CloseCommand { get; }

    /// <summary>Shows the current settings: called on every refresh and every settings change.</summary>
    /// <param name="tiles">The card's tiles: Claude subscriptions, then the signed-in Codex and Antigravity logins.</param>
    /// <param name="installed">The agents found on this machine; <paramref name="signedIn"/> the ones signed in.</param>
    public void Apply(AppState state, IReadOnlyList<AccountRow> tiles, IReadOnlyList<AgentKind> installed, IReadOnlyList<AgentKind> signedIn)
    {
        var config = state.Config;
        _config = config;
        _tiles = tiles;
        _installed = installed;
        _signedIn = signedIn;
        T = state.Texts;
        FolderPinned = config.PinnedFolder is not null;
        LastFolderText = config.LastFolder ?? config.Home;
        PinnedFolderText = config.PinnedFolder ?? config.DefaultFolder;
        DataFolder = state.Paths.DataDir;
        SetChoice(ref _language, config.Language, nameof(IsEnglish), nameof(IsRussian));
        SetChoice(ref _terminal, config.Terminal, nameof(TerminalNewWindow), nameof(TerminalNewTab));
        UpdateSearch();
    }

    /// <summary>The settings closed: a recording in progress stops; edits, problems and the search are forgotten.</summary>
    public void Closed()
    {
        if (_recording is not null)
        {
            _actions.CancelHotkeyRecording();
        }

        _problems = new Dictionary<HotkeyAction, string>();
        CancelEditing();
        Query = "";
        UpdateHotkeys();
    }

    /// <summary>A two-way choice (language, terminal): both of its "checked" properties change together.</summary>
    private void SetChoice<TValue>(ref TValue field, TValue value, string first, string second)
    {
        if (EqualityComparer<TValue>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        Raise(first);
        Raise(second);
    }
}
