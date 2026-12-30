using System.Collections;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.WinUI.Common.Text;

namespace AgentsToolkit.WinUI.Resources;

/// <summary>
///     Every text the app shows. English is the default; Russian is the alternative. The texts live in the
///     resources Strings.resx (English) and Strings.ru.resx (Russian), each under its property's name; both are
///     embedded in this assembly under fixed names (no satellite assemblies and no cultures: the language is the
///     app's own setting, not the thread's culture).
/// </summary>
public sealed partial class Texts
{
    private const string ResourcesName = "AgentsToolkit.WinUI.Resources.Strings";

    private static readonly Texts English = new(Language.En, ResourcesName);
    private static readonly Texts Russian = new(Language.Ru, ResourcesName + ".ru");

    private readonly ResourceManager _resources;

    private Texts(Language language, string resourcesName)
    {
        Language = language;
        _resources = new ResourceManager(resourcesName, typeof(Texts).Assembly);
    }

    public Language Language { get; }

    /// <summary>The language's name in itself ("English", "Русский"), as language menus show it.</summary>
    public string LanguageName => Get();

    // Card and tray.
    public string AppTitle => Get();
    public string NewAgent => Get();
    public string NewAgentIn => Get();
    public string NewAgentOpening => Get();
    public string CancelLaunch => Get();
    public string ChooseFolder => Get();
    public string DefaultFolderMenu => Get();
    public string LastUsedFolder => Get();
    public string AlwaysFolder => Get();

    // Settings.
    public string Settings => Get();
    public string SettingsMenu => Get();
    public string SettingsSearch => Get();
    public string SettingsNothingFound => Get();
    public string SettingsAppearance => Get();
    public string SettingsSystem => Get();
    public string SettingsLaunch => Get();

    /// <summary>The language select's label (with the colon an IDE's form puts after it).</summary>
    public string LanguageField => Get();

    // The settings window's footer (OK / Cancel / Apply) and its back / forward buttons (Back is shared).
    public string OkButton => Get();
    public string ApplyButton => Get();
    public string Forward => Get();

    // The agents page: the agent type select and the subscriptions table.
    public string AgentField => Get();
    public string SubscriptionsField => Get();
    public string ColumnDefault => Get();
    public string ColumnName => Get();
    public string ColumnPlan => Get();
    public string NothingToShow => Get();

    // The keymap page: its folders, the toolbar's tips and the filter.
    public string ShortcutGroupCard => Get();
    public string ShortcutGroupAgents => Get();
    public string ExpandAll => Get();
    public string CollapseAll => Get();
    public string EditShortcut => Get();
    public string RemoveShortcut => Get();
    public string FindByShortcut => Get();
    public string ShortcutFilter => Get();
    public string SettingsAgents => Get();
    public string SettingsFolders => Get();
    public string SettingsTerminal => Get();
    public string DataFolder => Get();
    public string DataFolderHelp => Get();
    public string OpenButton => Get();
    public string WindowsTerminal => Get();
    public string TerminalHelp => Get();
    public string TerminalNewWindow => Get();
    public string TerminalNewTab => Get();

    // Linux: the terminal emulator agents start in (empty = picked automatically).
    public string TerminalAppField => Get();
    public string TerminalAppHelp => Get();
    public string TerminalAppAutomatic => Get();
    public string SubscriptionsHelp => Get();
    public string AddClaudeSubscription => Get();

    // A Claude subscription in a folder of its own: its form (name, what to copy from the master).
    public string ClaudeAddTitle => Get();
    public string ClaudeAddHelp => Get();
    public string ClaudeCopyField => Get();
    public string ClaudeSeedSettings => Get();
    public string ClaudeSeedInstructions => Get();
    public string ClaudeSeedRules => Get();
    public string ClaudeSeedSkills => Get();
    public string ClaudeSeedAgents => Get();
    public string ClaudeSeedCommands => Get();
    public string ClaudeSeedOutputStyles => Get();
    public string ClaudeSeedMcp => Get();
    public string ClaudeSeedNothing => Get();

    // The master subscription of each agent and a sync with it (Settings › Subscriptions).
    public string MasterBadge => Get();
    public string MakeMaster => Get();
    public string BrowserProfileField => Get();
    public string BrowserProfileNone => Get();
    public string OpenBrowser => Get();
    public string NewBrowserProfile => Get();
    public string BrowserProfileHelpClaude => Get();
    public string BrowserProfileHelpCodex => Get();
    public string BrowserProfileHelpAntigravity => Get();
    public string NoBrowsers => Get();
    public string BrowserProfileMissing => Get();
    public string BrowserStepIntro => Get();
    public string BrowserStepDone => Get();
    public string TakeFromMaster => Get();
    public string GiveToMaster => Get();
    public string SyncTitleFrom => Get();
    public string SyncTitleTo => Get();
    public string SyncHelp => Get();
    public string SyncItemsField => Get();
    public string SyncChangesField => Get();
    public string SyncNothing => Get();
    public string SyncApply => Get();
    public string SyncAdded => Get();
    public string SyncReplaced => Get();
    public string SyncRemoved => Get();
    public string SyncDone => Get();
    public string SyncDoneNoBackup => Get();

    // A Codex subscription: its form (name, what to copy from the master Codex subscription) and its removal.
    public string AddCodexSubscription => Get();
    public string CodexAddTitle => Get();
    public string CodexAddHelp => Get();
    public string CodexCopyField => Get();
    public string CodexSeedConfig => Get();
    public string CodexSeedInstructions => Get();
    public string CodexSeedSkills => Get();
    public string CodexSeedPrompts => Get();
    public string CodexSeedRules => Get();
    public string CodexSeedNothing => Get();
    public string CodexAddButton => Get();

    // An Antigravity subscription's form: name, the risk, what to copy from the main folder.
    public string AddAntigravitySubscription => Get();
    public string AgyAddTitle => Get();
    public string AgyAddHelp => Get();
    public string AgyAddWarning => Get();
    public string AgyCopyField => Get();
    public string AgySeedSettings => Get();
    public string AgySeedMcp => Get();
    public string AgySeedNothing => Get();

    // Removing a subscription that has a folder (Codex, Antigravity): keep the folder or delete it.
    public string FolderRemoveTitle => Get();
    public string FolderKeep => Get();
    public string FolderDelete => Get();
    public string FolderNotDeleted => Get();

    public string RenameAccount => Get();
    public string SaveButton => Get();
    public string SignIn => Get();
    public string SignedIn => Get();
    public string NotSignedIn => Get();
    public string HotkeysTitle => Get();
    public string HotkeysHelp => Get();
    public string HotkeyToggleCard => Get();
    public string HotkeyHistory => Get();
    public string HotkeyNotSet => Get();
    public string HotkeyRecording => Get();
    public string HotkeyClear => Get();
    public string HotkeyTaken => Get();
    public string HotkeyNeedsModifier => Get();

    /// <summary>"Already used for “{0}”": {0} is the other action.</summary>
    public string HotkeyUsedFor => Get();

    public string Subscriptions => Get();
    public string AddSubscription => Get();
    public string MainAccountName => Get();
    public string DefaultBadge => Get();
    public string RemoveAccount => Get();
    public string FiveHourLimit => Get();
    public string WeeklyLimit => Get();
    public string MonthlyLimit => Get();
    public string ResetsIn => Get();
    public string WindowReset => Get();
    public string NoUsageYet => Get();
    public string NoAgyDataYet => Get();
    public string UpdatedAgo => Get();
    public string ActiveSessions => Get();
    public string NoSessions => Get();
    public string NoSessionsShort => Get();
    public string Working => Get();
    public string TrayWaitingOne => Get();
    public string TrayWaitingFew => Get();
    public string TrayWaitingMany => Get();
    public string TrayFinishedOne => Get();
    public string TrayFinishedFew => Get();
    public string TrayFinishedMany => Get();
    public string Idle => Get();
    public string Waiting => Get();

    /// <summary>A server's session no terminal here shows (a row's mark).</summary>
    public string Detached => Get();

    /// <summary>An agent another one runs without a terminal (a row's mark).</summary>
    public string Headless => Get();

    /// <summary>The mark of a server's session whose folder's synchronization is not in step (docs/protocol/types.md, FolderState).</summary>
    public string FilesPaused => Get();
    public string FilesProblem => Get();
    public string FilesConflicts => Get();
    public string FilesPreparing => Get();
    public string FilesFirstPass => Get();
    public string FilesStopped => Get();

    /// <summary>A launch's folder could not be mapped to the server: {0} is the refusal's detail.</summary>
    public string FolderMapRefused => Get();
    public string Running => Get();
    public string TokensOf => Get();
    public string NoContext => Get();
    public string RecentSessions => Get();
    public string Resume => Get();
    public string Ago => Get();
    public string GoToWindow => Get();
    public string OpenFolder => Get();
    public string StopSession => Get();
    public string StopTitle => Get();
    public string StopText => Get();
    public string Cancel => Get();
    public string ReadError => Get();
    public string LaunchError => Get();
    public string ActionError => Get();
    public string WindowNotFound => Get();
    public string AgentNotFound => Get();

    // macOS: osascript could not open Terminal (the Automation permission was refused, or its question timed out).
    public string TerminalNotAllowed => Get();
    public string TerminalNotAllowedText => Get();
    public string TerminalNoAnswer => Get();
    public string TerminalNoAnswerText => Get();
    public string Back => Get();
    public string SearchSessions => Get();

    /// <summary>The Recent section's header button: the session history.</summary>
    public string HistoryButton => Get();

    // The history's pages, pinned and hidden project folders (its tab menu, the settings page), pinned sessions.
    public string SettingsHistory => Get();
    public string HistoryFoldersTitle => Get();
    public string HistoryFoldersHelp => Get();
    public string ColumnPinned => Get();
    public string ColumnFolder => Get();
    public string AddHistoryFolder => Get();
    public string SearchWordsHistory => Get();
    public string PinTab => Get();
    public string UnpinTab => Get();
    public string HideFolder => Get();
    public string SearchFolders => Get();
    public string NoFolderMatches => Get();
    public string LaunchFoldersTitle => Get();
    public string LaunchFoldersHelp => Get();
    public string ColumnLastUsed => Get();
    public string HistorySettingsMenu => Get();
    public string PinSession => Get();
    public string UnpinSession => Get();
    public string SearchRange => Get();

    // Session rows' tooltips.
    public string TooltipContext => Get();
    public string TooltipModel => Get();
    public string TooltipStarted => Get();
    public string TooltipLastActive => Get();
    public string TooltipPrompts => Get();
    public string PreviousPage => Get();
    public string NextPage => Get();

    /// <summary>The placeholder of the search over the subscription list (more than sixteen subscriptions, or chosen).</summary>
    public string SearchSubscriptions => Get();

    // The view menu under "+": the subscriptions as tiles, icons or a list.
    public string SubscriptionViewMenu => Get();
    public string ViewTiles => Get();
    public string ViewIcons => Get();
    public string ViewList => Get();

    // Tiles: hidden ones, backgrounds; the tile's menu, the view menu's extras and the settings' tiles page.
    public string HideTile => Get();
    public string TileBackgroundMenu => Get();
    public string TileSettingsMenu => Get();
    public string ShowHiddenTiles => Get();
    public string AllTilesHidden => Get();
    public string SettingsTiles => Get();
    public string TileViewField => Get();
    public string TileViewTitle => Get();
    public string ViewAuto => Get();
    public string ViewAutoDetail => Get();
    public string TilesTitle => Get();
    public string TilesHelp => Get();
    public string ColumnShown => Get();
    public string ColumnAgent => Get();
    public string ColumnBackground => Get();
    public string ShowAllTiles => Get();
    public string TileBackgroundField => Get();
    public string SearchWordsTileView => Get();
    public string SearchWordsTiles => Get();
    public string TileColorNone => Get();
    public string TileColorRed => Get();
    public string TileColorOrange => Get();
    public string TileColorYellow => Get();
    public string TileColorGreen => Get();
    public string TileColorTeal => Get();
    public string TileColorBlue => Get();
    public string TileColorPurple => Get();
    public string TileColorPink => Get();
    public string TileColorGray => Get();

    public string SearchPlaceholder => Get();
    public string SearchAll => Get();
    public string SearchLoading => Get();
    public string SearchNoMatches => Get();
    public string LanguageMenu => Get();
    public string OpenDataFolder => Get();

    /// <summary>The tray menu's first entry where a click on the icon opens the menu (GNOME).</summary>
    public string OpenCard => Get();

    public string Exit => Get();

    // A new subscription's form and a removal.
    public string AddName => Get();
    public string RemoveTitle => Get();
    public string RemoveText => Get();

    // Validation.
    public string ErrNameRequired => Get();
    public string ErrNameTooLong => Get();
    public string ErrNameTaken => Get();
    public string ErrNotFound => Get();
    public string ErrMainImmutable => Get();

    // Plural forms: one / few / many (Russian; English uses one and many).
    public string SessionsOne => Get();
    public string SessionsFew => Get();
    public string SessionsMany => Get();
    public string WorkingOne => Get();
    public string WorkingFew => Get();
    public string WorkingMany => Get();
    public string IdleOne => Get();
    public string IdleFew => Get();
    public string IdleMany => Get();

    // Durations: {0} is the number.
    public string DurationDays => Get();
    public string DurationHours => Get();
    public string DurationMinutes => Get();
    public string DurationUnderMinute => Get();

    // Words that find a settings page in the search besides its labels (SettingsSearch).
    public string SearchWordsAppearance => Get();
    public string SearchWordsSystem => Get();
    public string SearchWordsLanguage => Get();
    public string SearchWordsDataFolder => Get();
    public string SearchWordsAgents => Get();
    public string SearchWordsLaunch => Get();
    public string SearchWordsFolders => Get();
    public string SearchWordsTerminal => Get();
    public string SearchWordsTerminalApp => Get();
    public string SearchWordsShortcuts => Get();

    public static Texts For(Language language)
    {
        return language == Language.Ru ? Russian : English;
    }

    /// <summary>"31–60 of 245": the results of the page shown, 1-based, and every match.</summary>
    public string SearchRangeText(int first, int last, int total)
    {
        return string.Format(CultureInfo.InvariantCulture, SearchRange, first, last, total);
    }

    public string ViewName(TileMode view)
    {
        return view switch
        {
            TileMode.TwoRows => ViewIcons,
            TileMode.List => ViewList,
            _ => ViewTiles
        };
    }

    /// <summary>"Show hidden tiles (2)": the view menu under "+", while some are hidden.</summary>
    public string ShowHiddenTilesCount(int count)
    {
        return string.Format(CultureInfo.InvariantCulture, ShowHiddenTiles, count);
    }

    /// <summary>The empty terminal field's hint on Linux: "Automatic: kitty".</summary>
    public string AutomaticTerminal(string terminal)
    {
        return string.Format(CultureInfo.InvariantCulture, TerminalAppAutomatic, terminal);
    }

    /// <summary>The label over the colours of the selected row on the tiles page: "Background of “Work”:".</summary>
    public string TileBackgroundFor(string name)
    {
        return string.Format(CultureInfo.InvariantCulture, TileBackgroundField, name);
    }

    public string TileColorName(TileColor color)
    {
        return color switch
        {
            TileColor.Red => TileColorRed,
            TileColor.Orange => TileColorOrange,
            TileColor.Yellow => TileColorYellow,
            TileColor.Green => TileColorGreen,
            TileColor.Teal => TileColorTeal,
            TileColor.Blue => TileColorBlue,
            TileColor.Purple => TileColorPurple,
            TileColor.Pink => TileColorPink,
            TileColor.Gray => TileColorGray,
            _ => TileColorNone
        };
    }

    public string SessionCount(long n)
    {
        return $"{n} {Plural.Pick(Language, n, SessionsOne, SessionsFew, SessionsMany)}";
    }

    /// <summary>The tray icon's tooltip: "Agents · 3 sessions · 1 working · 1 waiting for you · 1 finished".</summary>
    public string Tooltip(int sessions, int working, int waiting = 0, int finished = 0)
    {
        if (sessions == 0) return $"{AppTitle} · {NoSessionsShort}";

        var parts = new List<string>(5) { AppTitle, SessionCount(sessions) };
        if (working > 0) parts.Add($"{working} {Working}");

        if (waiting > 0)
            parts.Add($"{waiting} {Plural.Pick(Language, waiting, TrayWaitingOne, TrayWaitingFew, TrayWaitingMany)}");

        if (finished > 0)
            parts.Add($"{finished} {Plural.Pick(Language, finished, TrayFinishedOne, TrayFinishedFew, TrayFinishedMany)}");

        return string.Join(" · ", parts);
    }

    /// <summary>The card's title strip: "2 working · 1 idle", each part only when there are such sessions.</summary>
    public string SessionSummary(int working, int idle)
    {
        var parts = new List<string>(2);
        if (working > 0) parts.Add($"{working} {Plural.Pick(Language, working, WorkingOne, WorkingFew, WorkingMany)}");

        if (idle > 0) parts.Add($"{idle} {Plural.Pick(Language, idle, IdleOne, IdleFew, IdleMany)}");

        return string.Join(" · ", parts);
    }

    public string HotkeyActionName(HotkeyAction action)
    {
        return action switch
        {
            HotkeyAction.ToggleCard => HotkeyToggleCard,
            HotkeyAction.NewAgent => NewAgent,
            _ => HotkeyHistory
        };
    }

    public string ErrorText(AccountError error)
    {
        return error switch
        {
            AccountError.NameRequired => ErrNameRequired,
            AccountError.NameTooLong => ErrNameTooLong,
            AccountError.NameTaken => ErrNameTaken,
            AccountError.NotFound => ErrNotFound,
            AccountError.MainImmutable => ErrMainImmutable,
            _ => ActionError
        };
    }

    public string AccountName(Account account)
    {
        return account.IsMain && account.Name == Account.DefaultMainName ? MainAccountName : account.Name;
    }

    /// <summary>A check box of a new subscription's form: what is copied from the agent's main folder.</summary>
    public string SeedName(SeedItem item)
    {
        return item.Key switch
        {
            "claude-settings" => ClaudeSeedSettings,
            "claude-instructions" => ClaudeSeedInstructions,
            "claude-rules" => ClaudeSeedRules,
            "claude-skills" => ClaudeSeedSkills,
            "claude-agents" => ClaudeSeedAgents,
            "claude-commands" => ClaudeSeedCommands,
            "claude-output-styles" => ClaudeSeedOutputStyles,
            "claude-mcp" => ClaudeSeedMcp,
            "codex-config" => CodexSeedConfig,
            "codex-instructions" => CodexSeedInstructions,
            "codex-skills" => CodexSeedSkills,
            "codex-prompts" => CodexSeedPrompts,
            "codex-rules" => CodexSeedRules,
            "agy-settings" => AgySeedSettings,
            "agy-mcp" => AgySeedMcp,
            _ => item.RelativePath
        };
    }

    /// <summary>
    ///     The texts of the form for a new subscription with a folder: title, help, the risk (empty for none), the copy
    ///     label (naming the master: <c>{0}</c>) and "nothing to copy".
    /// </summary>
    public (string Title, string Help, string Warning, string CopyField, string Nothing) FolderForm(AgentKind agent)
    {
        return agent switch
        {
            AgentKind.Claude => (ClaudeAddTitle, ClaudeAddHelp, "", ClaudeCopyField, ClaudeSeedNothing),
            AgentKind.Antigravity => (AgyAddTitle, AgyAddHelp, AgyAddWarning, AgyCopyField, AgySeedNothing),
            _ => (CodexAddTitle, CodexAddHelp, "", CodexCopyField, CodexSeedNothing)
        };
    }

    /// <summary>Every key in a language's resources (the tests compare them with the properties).</summary>
    internal static IReadOnlyList<string> ResourceKeys(Language language)
    {
        return For(language)._resources
            .GetResourceSet(CultureInfo.InvariantCulture, true, false)?
            .Cast<DictionaryEntry>()
            .Select(entry => (string)entry.Key)
            .ToList() ?? [];
    }

    /// <summary>The text named like the calling property. A missing one is a mistake in the resources, not data, so it throws.</summary>
    private string Get([CallerMemberName] string name = "")
    {
        return _resources.GetString(name, CultureInfo.InvariantCulture)
               ?? throw new MissingManifestResourceException(
                   $"The text '{name}' is missing from the {LanguageCodes.Code(Language)} resources.");
    }
}