// The app's texts: the same keys and wording in every client, the reference list being
// frontend/maui/src/AgentsToolkit.UI/Resources/Strings*.resx; kept in step by hand.

import AgentsToolkitProtocol

/// Every text the app shows, from frontend/maui/src/AgentsToolkit.UI/Resources/Strings*.resx: English, and Russian where
/// the app's language setting asks for it.
public struct Texts: Sendable {
    /// Every English text: the app's, then remote agents' (RemoteTexts.swift).
    private static let englishTable = englishTexts.merging(remoteEnglishTexts) { own, _ in own }
        .merging(memoryEnglishTexts) { own, _ in own }
        .merging(memoryBrowserEnglishTexts) { own, _ in own }
        .merging(sheetEnglishTexts) { own, _ in own }
        .merging(toolkitEnglishTexts) { own, _ in own }
        .merging(toolkitHistoryEnglishTexts) { own, _ in own }
    private static let russianTable = russianTexts.merging(remoteRussianTexts) { own, _ in own }
        .merging(memoryRussianTexts) { own, _ in own }
        .merging(memoryBrowserRussianTexts) { own, _ in own }
        .merging(sheetRussianTexts) { own, _ in own }
        .merging(toolkitRussianTexts) { own, _ in own }
        .merging(toolkitHistoryRussianTexts) { own, _ in own }

    public static let english = Texts(language: .en, table: englishTable)
    public static let russian = Texts(language: .ru, table: russianTable)

    public let language: Language
    private let table: [String: String]

    private init(language: Language, table: [String: String]) {
        self.language = language
        self.table = table
    }

    public static func `for`(_ language: Language) -> Texts {
        language == .ru ? russian : english
    }

    /// A text by its resource name; the English one where this language has none.
    public func text(_ name: String) -> String {
        table[name] ?? Self.englishTable[name] ?? name
    }

    public var appTitle: String { text("AppTitle") }

    public var newAgent: String { text("NewAgent") }

    public var newAgentIn: String { text("NewAgentIn") }

    /// "New agent"'s tooltip while a launch waits for its agent to open.
    public var openingAgent: String { text("OpeningAgent") }

    public var chooseFolder: String { text("ChooseFolder") }

    public var defaultFolderMenu: String { text("DefaultFolderMenu") }

    public var lastUsedFolder: String { text("LastUsedFolder") }

    public var alwaysFolder: String { text("AlwaysFolder") }

    public var settings: String { text("Settings") }

    public var settingsMenu: String { text("SettingsMenu") }

    public var settingsSearch: String { text("SettingsSearch") }

    public var settingsNothingFound: String { text("SettingsNothingFound") }

    public var settingsAppearance: String { text("SettingsAppearance") }

    public var settingsSystem: String { text("SettingsSystem") }

    public var settingsLaunch: String { text("SettingsLaunch") }

    public var languageField: String { text("LanguageField") }

    public var okButton: String { text("OkButton") }

    public var applyButton: String { text("ApplyButton") }

    public var forward: String { text("Forward") }

    public var agentField: String { text("AgentField") }

    public var subscriptionsField: String { text("SubscriptionsField") }

    public var columnDefault: String { text("ColumnDefault") }

    public var columnName: String { text("ColumnName") }

    public var columnPlan: String { text("ColumnPlan") }

    public var nothingToShow: String { text("NothingToShow") }

    public var shortcutGroupCard: String { text("ShortcutGroupCard") }

    public var shortcutGroupAgents: String { text("ShortcutGroupAgents") }

    public var expandAll: String { text("ExpandAll") }

    public var collapseAll: String { text("CollapseAll") }

    public var editShortcut: String { text("EditShortcut") }

    public var removeShortcut: String { text("RemoveShortcut") }

    public var findByShortcut: String { text("FindByShortcut") }

    public var shortcutFilter: String { text("ShortcutFilter") }

    public var settingsAgents: String { text("SettingsAgents") }

    public var settingsFolders: String { text("SettingsFolders") }

    public var settingsTerminal: String { text("SettingsTerminal") }

    public var dataFolder: String { text("DataFolder") }

    public var dataFolderHelp: String { text("DataFolderHelp") }

    public var openButton: String { text("OpenButton") }

    public var windowsTerminal: String { text("WindowsTerminal") }

    public var terminalHelp: String { text("TerminalHelp") }

    public var terminalNewWindow: String { text("TerminalNewWindow") }

    public var terminalNewTab: String { text("TerminalNewTab") }

    public var terminalAppField: String { text("TerminalAppField") }

    public var terminalAppHelp: String { text("TerminalAppHelp") }

    public var terminalAppAutomatic: String { text("TerminalAppAutomatic") }

    public var subscriptionsHelp: String { text("SubscriptionsHelp") }

    public var addClaudeSubscription: String { text("AddClaudeSubscription") }

    public var renameAccount: String { text("RenameAccount") }

    public var saveButton: String { text("SaveButton") }

    public var signIn: String { text("SignIn") }

    public var signedIn: String { text("SignedIn") }

    public var notSignedIn: String { text("NotSignedIn") }

    public var hotkeysTitle: String { text("HotkeysTitle") }

    public var hotkeysHelp: String { text("HotkeysHelp") }

    public var hotkeyToggleCard: String { text("HotkeyToggleCard") }

    public var hotkeyHistory: String { text("HotkeyHistory") }

    public var hotkeyNotSet: String { text("HotkeyNotSet") }

    public var hotkeyRecording: String { text("HotkeyRecording") }

    public var hotkeyClear: String { text("HotkeyClear") }

    public var hotkeyTaken: String { text("HotkeyTaken") }

    public var hotkeyNeedsModifier: String { text("HotkeyNeedsModifier") }

    public var hotkeyUsedFor: String { text("HotkeyUsedFor") }

    public var subscriptions: String { text("Subscriptions") }

    public var addSubscription: String { text("AddSubscription") }

    public var mainAccountName: String { text("MainAccountName") }


    public var defaultBadge: String { text("DefaultBadge") }

    public var removeAccount: String { text("RemoveAccount") }

    public var fiveHourLimit: String { text("FiveHourLimit") }

    public var weeklyLimit: String { text("WeeklyLimit") }

    public var monthlyLimit: String { text("MonthlyLimit") }

    public var resetsIn: String { text("ResetsIn") }

    public var windowReset: String { text("WindowReset") }

    public var noUsageYet: String { text("NoUsageYet") }

    public var noAgyDataYet: String { text("NoAgyDataYet") }

    public var updatedAgo: String { text("UpdatedAgo") }

    public var activeSessions: String { text("ActiveSessions") }

    public var noSessions: String { text("NoSessions") }

    public var noSessionsShort: String { text("NoSessionsShort") }

    public var working: String { text("Working") }

    public var idle: String { text("Idle") }

    public var waiting: String { text("Waiting") }
    public var trayWaitingOne: String { text("TrayWaitingOne") }
    public var trayWaitingFew: String { text("TrayWaitingFew") }
    public var trayWaitingMany: String { text("TrayWaitingMany") }
    public var trayFinishedOne: String { text("TrayFinishedOne") }
    public var trayFinishedFew: String { text("TrayFinishedFew") }
    public var trayFinishedMany: String { text("TrayFinishedMany") }

    public var running: String { text("Running") }

    public var tokensOf: String { text("TokensOf") }

    public var noContext: String { text("NoContext") }

    public var recentSessions: String { text("RecentSessions") }

    public var resume: String { text("Resume") }

    public var ago: String { text("Ago") }

    public var goToWindow: String { text("GoToWindow") }

    public var openFolder: String { text("OpenFolder") }

    /// A server's session line: no terminal here shows it now.
    public var detached: String { text("Detached") }
    public var headless: String { text("Headless") }

    public var stopSession: String { text("StopSession") }

    public var stopTitle: String { text("StopTitle") }

    public var stopText: String { text("StopText") }

    public var cancel: String { text("Cancel") }

    public var readError: String { text("ReadError") }

    public var launchError: String { text("LaunchError") }

    public var actionError: String { text("ActionError") }

    public var windowNotFound: String { text("WindowNotFound") }


    public var agentNotFound: String { text("AgentNotFound") }

    public var terminalNotAllowed: String { text("TerminalNotAllowed") }

    public var terminalNotAllowedText: String { text("TerminalNotAllowedText") }

    public var terminalNoAnswer: String { text("TerminalNoAnswer") }

    public var terminalNoAnswerText: String { text("TerminalNoAnswerText") }

    public var back: String { text("Back") }

    public var searchSessions: String { text("SearchSessions") }

    public var searchPlaceholder: String { text("SearchPlaceholder") }

    public var searchAll: String { text("SearchAll") }

    public var searchLoading: String { text("SearchLoading") }

    public var searchNoMatches: String { text("SearchNoMatches") }

    public var languageMenu: String { text("LanguageMenu") }

    public var openDataFolder: String { text("OpenDataFolder") }

    public var openCard: String { text("OpenCard") }

    public var exit: String { text("Exit") }


    public var addName: String { text("AddName") }





    public var removeTitle: String { text("RemoveTitle") }

    public var removeText: String { text("RemoveText") }

    public var errNameRequired: String { text("ErrNameRequired") }

    public var errNameTooLong: String { text("ErrNameTooLong") }

    public var errNameTaken: String { text("ErrNameTaken") }


    public var errNotFound: String { text("ErrNotFound") }

    public var errMainImmutable: String { text("ErrMainImmutable") }

    public var languageName: String { text("LanguageName") }

    public var sessionsOne: String { text("SessionsOne") }

    public var sessionsFew: String { text("SessionsFew") }

    public var sessionsMany: String { text("SessionsMany") }

    public var workingOne: String { text("WorkingOne") }

    public var workingFew: String { text("WorkingFew") }

    public var workingMany: String { text("WorkingMany") }

    public var idleOne: String { text("IdleOne") }

    public var idleFew: String { text("IdleFew") }

    public var idleMany: String { text("IdleMany") }

    public var durationDays: String { text("DurationDays") }

    public var durationHours: String { text("DurationHours") }

    public var durationMinutes: String { text("DurationMinutes") }

    public var durationUnderMinute: String { text("DurationUnderMinute") }

    public var searchWordsAppearance: String { text("SearchWordsAppearance") }

    public var searchWordsSystem: String { text("SearchWordsSystem") }

    public var searchWordsLanguage: String { text("SearchWordsLanguage") }

    public var searchWordsDataFolder: String { text("SearchWordsDataFolder") }

    public var searchWordsAgents: String { text("SearchWordsAgents") }

    public var searchWordsLaunch: String { text("SearchWordsLaunch") }

    public var searchWordsFolders: String { text("SearchWordsFolders") }

    public var searchWordsTerminal: String { text("SearchWordsTerminal") }

    public var searchWordsTerminalApp: String { text("SearchWordsTerminalApp") }

    public var searchWordsShortcuts: String { text("SearchWordsShortcuts") }

    public var addCodexSubscription: String { text("AddCodexSubscription") }

    public var codexAddTitle: String { text("CodexAddTitle") }

    public var codexAddHelp: String { text("CodexAddHelp") }

    public var codexCopyField: String { text("CodexCopyField") }

    public var codexSeedConfig: String { text("CodexSeedConfig") }

    public var codexSeedInstructions: String { text("CodexSeedInstructions") }

    public var codexSeedSkills: String { text("CodexSeedSkills") }

    public var codexSeedPrompts: String { text("CodexSeedPrompts") }

    public var codexSeedRules: String { text("CodexSeedRules") }

    public var codexSeedNothing: String { text("CodexSeedNothing") }

    public var codexAddButton: String { text("CodexAddButton") }

    public var folderRemoveTitle: String { text("FolderRemoveTitle") }

    public var folderKeep: String { text("FolderKeep") }

    public var folderDelete: String { text("FolderDelete") }

    public var folderNotDeleted: String { text("FolderNotDeleted") }

    public var addAntigravitySubscription: String { text("AddAntigravitySubscription") }

    public var agyAddTitle: String { text("AgyAddTitle") }

    public var agyAddHelp: String { text("AgyAddHelp") }

    public var agyAddWarning: String { text("AgyAddWarning") }

    public var agyCopyField: String { text("AgyCopyField") }

    public var agySeedSettings: String { text("AgySeedSettings") }

    public var agySeedMcp: String { text("AgySeedMcp") }

    public var agySeedNothing: String { text("AgySeedNothing") }

    public var searchSubscriptions: String { text("SearchSubscriptions") }

    public var subscriptionViewMenu: String { text("SubscriptionViewMenu") }

    public var viewTiles: String { text("ViewTiles") }

    public var viewIcons: String { text("ViewIcons") }

    public var viewList: String { text("ViewList") }

    public var hideTile: String { text("HideTile") }

    public var tileBackgroundMenu: String { text("TileBackgroundMenu") }

    public var tileSettingsMenu: String { text("TileSettingsMenu") }

    public var showHiddenTiles: String { text("ShowHiddenTiles") }

    public var allTilesHidden: String { text("AllTilesHidden") }

    public var settingsTiles: String { text("SettingsTiles") }

    public var tileViewField: String { text("TileViewField") }
    public var tileViewTitle: String { text("TileViewTitle") }

    public var viewAuto: String { text("ViewAuto") }

    public var viewAutoDetail: String { text("ViewAutoDetail") }

    public var tilesTitle: String { text("TilesTitle") }

    public var tilesHelp: String { text("TilesHelp") }

    public var columnShown: String { text("ColumnShown") }

    public var columnAgent: String { text("ColumnAgent") }

    public var columnBackground: String { text("ColumnBackground") }

    public var showAllTiles: String { text("ShowAllTiles") }

    public var tileBackgroundField: String { text("TileBackgroundField") }

    public var searchWordsTileView: String { text("SearchWordsTileView") }

    public var searchWordsTiles: String { text("SearchWordsTiles") }

    public var tileColorNone: String { text("TileColorNone") }

    public var tileColorRed: String { text("TileColorRed") }

    public var tileColorOrange: String { text("TileColorOrange") }

    public var tileColorYellow: String { text("TileColorYellow") }

    public var tileColorGreen: String { text("TileColorGreen") }

    public var tileColorTeal: String { text("TileColorTeal") }

    public var tileColorBlue: String { text("TileColorBlue") }

    public var tileColorPurple: String { text("TileColorPurple") }

    public var tileColorPink: String { text("TileColorPink") }

    public var tileColorGray: String { text("TileColorGray") }

    public var historyButton: String { text("HistoryButton") }

    public var settingsHistory: String { text("SettingsHistory") }

    public var historyFoldersTitle: String { text("HistoryFoldersTitle") }

    public var historyFoldersHelp: String { text("HistoryFoldersHelp") }

    public var columnPinned: String { text("ColumnPinned") }

    public var columnFolder: String { text("ColumnFolder") }

    public var addHistoryFolder: String { text("AddHistoryFolder") }

    public var searchWordsHistory: String { text("SearchWordsHistory") }

    public var pinTab: String { text("PinTab") }

    public var unpinTab: String { text("UnpinTab") }

    public var hideFolder: String { text("HideFolder") }

    public var historySettingsMenu: String { text("HistorySettingsMenu") }

    public var pinSession: String { text("PinSession") }

    public var unpinSession: String { text("UnpinSession") }

    public var searchRange: String { text("SearchRange") }

    public var previousPage: String { text("PreviousPage") }

    public var nextPage: String { text("NextPage") }

    public var tooltipContext: String { text("TooltipContext") }

    public var tooltipModel: String { text("TooltipModel") }

    public var tooltipStarted: String { text("TooltipStarted") }

    public var tooltipLastActive: String { text("TooltipLastActive") }

    public var tooltipPrompts: String { text("TooltipPrompts") }

    public var settingsVersions: String { text("SettingsVersions") }

    public var installsField: String { text("InstallsField") }

    public var columnTray: String { text("ColumnTray") }

    public var columnMethod: String { text("ColumnMethod") }

    public var columnVersion: String { text("ColumnVersion") }

    public var columnPath: String { text("ColumnPath") }

    public var onPathMark: String { text("OnPathMark") }

    public var installsHelp: String { text("InstallsHelp") }

    public var rescanTip: String { text("RescanTip") }

    public var agentNotInstalled: String { text("AgentNotInstalled") }

    public var versionTitle: String { text("VersionTitle") }

    public var switchField: String { text("SwitchField") }

    public var switchButton: String { text("SwitchButton") }

    public var switchCommandHelp: String { text("SwitchCommandHelp") }

    public var installTitle: String { text("InstallTitle") }

    public var installField: String { text("InstallField") }

    public var installButton: String { text("InstallButton") }

    public var installRecommended: String { text("InstallRecommended") }

    public var installCommandHelp: String { text("InstallCommandHelp") }

    public var notInstalledMark: String { text("NotInstalledMark") }

    public var uninstallButton: String { text("UninstallButton") }

    public var uninstallCommandHelp: String { text("UninstallCommandHelp") }

    public var uninstallRemovesHelp: String { text("UninstallRemovesHelp") }

    public var uninstallSystemPackage: String { text("UninstallSystemPackage") }

    public var uninstallUnknown: String { text("UninstallUnknown") }

    public var uninstallTitle: String { text("UninstallTitle") }

    public var uninstallText: String { text("UninstallText") }

    public var uninstallConfirm: String { text("UninstallConfirm") }

    public var noAgentsTitle: String { text("NoAgentsTitle") }

    public var noAgentsText: String { text("NoAgentsText") }

    public var openInstallations: String { text("OpenInstallations") }

    public var switchAgyHelp: String { text("SwitchAgyHelp") }

    public var switchSameVersion: String { text("SwitchSameVersion") }

    public var feedLatest: String { text("FeedLatest") }

    public var feedStable: String { text("FeedStable") }

    public var feedChecked: String { text("FeedChecked") }

    public var feedLoading: String { text("FeedLoading") }

    public var feedError: String { text("FeedError") }

    public var versionOnDisk: String { text("VersionOnDisk") }

    public var versionInstalled: String { text("VersionInstalled") }

    public var switchHomebrew: String { text("SwitchHomebrew") }

    public var switchSystemPackage: String { text("SwitchSystemPackage") }

    public var switchUnknown: String { text("SwitchUnknown") }

    public var switchToolMissing: String { text("SwitchToolMissing") }

    public var switchStillUpdating: String { text("SwitchStillUpdating") }

    public var updatesTitle: String { text("UpdatesTitle") }

    public var freezeUpdates: String { text("FreezeUpdates") }

    public var freezeClaudeHelp: String { text("FreezeClaudeHelp") }

    public var freezeCodexHelp: String { text("FreezeCodexHelp") }

    public var freezeAgyHelp: String { text("FreezeAgyHelp") }

    public var freezeNothing: String { text("FreezeNothing") }

    public var updatedByPackageManager: String { text("UpdatedByPackageManager") }

    public var updatedByUser: String { text("UpdatedByUser") }

    public var frozenDrift: String { text("FrozenDrift") }

    public var switchBack: String { text("SwitchBack") }

    public var keepVersion: String { text("KeepVersion") }

    public var codexDaemon: String { text("CodexDaemon") }

    public var methodNative: String { text("MethodNative") }

    public var methodNpm: String { text("MethodNpm") }

    public var methodBun: String { text("MethodBun") }

    public var methodLegacyLocal: String { text("MethodLegacyLocal") }

    public var methodHomebrew: String { text("MethodHomebrew") }

    public var methodWinGet: String { text("MethodWinGet") }

    public var methodSystemPackage: String { text("MethodSystemPackage") }

    public var methodStandalone: String { text("MethodStandalone") }

    public var methodScript: String { text("MethodScript") }

    public var methodOther: String { text("MethodOther") }

    public var searchWordsVersions: String { text("SearchWordsVersions") }

    public var settingsConfigurations: String { text("SettingsConfigurations") }

    public var configurationsField: String { text("ConfigurationsField") }

    public var noConfiguration: String { text("NoConfiguration") }

    public var addConfiguration: String { text("AddConfiguration") }

    public var removeConfiguration: String { text("RemoveConfiguration") }

    public var copyConfiguration: String { text("CopyConfiguration") }

    public var newConfigurationName: String { text("NewConfigurationName") }

    public var configNameField: String { text("ConfigNameField") }

    public var argumentsField: String { text("ArgumentsField") }

    public var addFlag: String { text("AddFlag") }

    public var otherFlag: String { text("OtherFlag") }

    public var removeRow: String { text("RemoveRow") }

    public var moveUp: String { text("MoveUp") }

    public var moveDown: String { text("MoveDown") }

    public var environmentField: String { text("EnvironmentField") }

    public var addVariable: String { text("AddVariable") }

    public var otherVariable: String { text("OtherVariable") }

    public var configPreview: String { text("ConfigPreview") }

    public var configurationsHelp: String { text("ConfigurationsHelp") }

    public var dangerousFlag: String { text("DangerousFlag") }

    public var problemNameEmpty: String { text("ProblemNameEmpty") }

    public var problemNameTaken: String { text("ProblemNameTaken") }

    public var problemFlagInvalid: String { text("ProblemFlagInvalid") }

    public var problemFlagReserved: String { text("ProblemFlagReserved") }

    public var problemValueMissing: String { text("ProblemValueMissing") }

    public var problemValueNotTaken: String { text("ProblemValueNotTaken") }

    public var problemValueNotAChoice: String { text("ProblemValueNotAChoice") }

    public var problemValueUnsafe: String { text("ProblemValueUnsafe") }

    public var problemVariableInvalid: String { text("ProblemVariableInvalid") }

    public var problemVariableReserved: String { text("ProblemVariableReserved") }

    public var problemVariableUnsafe: String { text("ProblemVariableUnsafe") }

    public var configurationMenu: String { text("ConfigurationMenu") }

    public var editConfigurations: String { text("EditConfigurations") }

    public var searchWordsConfigurations: String { text("SearchWordsConfigurations") }

    public var flagClaudeModel: String { text("FlagClaudeModel") }

    public var flagClaudePermissionMode: String { text("FlagClaudePermissionMode") }

    public var flagClaudeEffort: String { text("FlagClaudeEffort") }

    public var flagClaudeFallbackModel: String { text("FlagClaudeFallbackModel") }

    public var flagClaudeAgent: String { text("FlagClaudeAgent") }

    public var flagClaudeAddDir: String { text("FlagClaudeAddDir") }

    public var flagClaudeAllowedTools: String { text("FlagClaudeAllowedTools") }

    public var flagClaudeDisallowedTools: String { text("FlagClaudeDisallowedTools") }

    public var flagClaudeAppendSystemPrompt: String { text("FlagClaudeAppendSystemPrompt") }

    public var flagClaudeMcpConfig: String { text("FlagClaudeMcpConfig") }

    public var flagClaudeStrictMcpConfig: String { text("FlagClaudeStrictMcpConfig") }

    public var flagClaudeSettings: String { text("FlagClaudeSettings") }

    public var flagClaudeIde: String { text("FlagClaudeIde") }

    public var flagClaudeChrome: String { text("FlagClaudeChrome") }

    public var flagClaudeVerbose: String { text("FlagClaudeVerbose") }

    public var flagClaudeDebug: String { text("FlagClaudeDebug") }

    public var flagClaudeSafeMode: String { text("FlagClaudeSafeMode") }

    public var flagClaudeAllowDangerouslySkipPermissions: String { text("FlagClaudeAllowDangerouslySkipPermissions") }

    public var flagClaudeDangerouslySkipPermissions: String { text("FlagClaudeDangerouslySkipPermissions") }

    public var flagCodexModel: String { text("FlagCodexModel") }

    public var flagCodexProfile: String { text("FlagCodexProfile") }

    public var flagCodexSandbox: String { text("FlagCodexSandbox") }

    public var flagCodexAskForApproval: String { text("FlagCodexAskForApproval") }

    public var flagCodexApproveForMe: String { text("FlagCodexApproveForMe") }

    public var flagCodexSearch: String { text("FlagCodexSearch") }

    public var flagCodexAddDir: String { text("FlagCodexAddDir") }

    public var flagCodexConfig: String { text("FlagCodexConfig") }

    public var flagCodexEnable: String { text("FlagCodexEnable") }

    public var flagCodexDisable: String { text("FlagCodexDisable") }

    public var flagCodexOss: String { text("FlagCodexOss") }

    public var flagCodexLocalProvider: String { text("FlagCodexLocalProvider") }

    public var flagCodexNoAltScreen: String { text("FlagCodexNoAltScreen") }

    public var flagCodexNoDaemon: String { text("FlagCodexNoDaemon") }

    public var flagCodexDangerouslyBypassApprovalsAndSandbox: String { text("FlagCodexDangerouslyBypassApprovalsAndSandbox") }

    public var flagAntigravityModel: String { text("FlagAntigravityModel") }

    public var flagAntigravityMode: String { text("FlagAntigravityMode") }

    public var flagAntigravityEffort: String { text("FlagAntigravityEffort") }

    public var flagAntigravityAgent: String { text("FlagAntigravityAgent") }

    public var flagAntigravityAddDir: String { text("FlagAntigravityAddDir") }

    public var flagAntigravityProject: String { text("FlagAntigravityProject") }

    public var flagAntigravityNewProject: String { text("FlagAntigravityNewProject") }

    public var flagAntigravitySandbox: String { text("FlagAntigravitySandbox") }

    public var flagAntigravityRemoteControl: String { text("FlagAntigravityRemoteControl") }

    public var flagAntigravitySettings: String { text("FlagAntigravitySettings") }

    public var flagAntigravityLogFile: String { text("FlagAntigravityLogFile") }

    public var flagAntigravityDangerouslySkipPermissions: String { text("FlagAntigravityDangerouslySkipPermissions") }

    public var envAnthropicModel: String { text("EnvAnthropicModel") }

    public var envClaudeCodeSubagentModel: String { text("EnvClaudeCodeSubagentModel") }

    public var envClaudeCodeMaxOutputTokens: String { text("EnvClaudeCodeMaxOutputTokens") }

    public var envMaxThinkingTokens: String { text("EnvMaxThinkingTokens") }

    public var envMaxMcpOutputTokens: String { text("EnvMaxMcpOutputTokens") }

    public var envBashDefaultTimeoutMs: String { text("EnvBashDefaultTimeoutMs") }

    public var envBashMaxTimeoutMs: String { text("EnvBashMaxTimeoutMs") }

    public var envMcpTimeout: String { text("EnvMcpTimeout") }

    public var envDisableTelemetry: String { text("EnvDisableTelemetry") }

    public var envHttpsProxy: String { text("EnvHttpsProxy") }

    public var columnArguments: String { text("ColumnArguments") }

    public var flagClaudeRemoteControl: String { text("FlagClaudeRemoteControl") }

    public var flagClaudeRemoteControlSessionNamePrefix: String { text("FlagClaudeRemoteControlSessionNamePrefix") }

    public var flagClaudeName: String { text("FlagClaudeName") }

    public var flagClaudeWorktree: String { text("FlagClaudeWorktree") }

    public var agentDefaultChoice: String { text("AgentDefaultChoice") }

    public var newConfiguration: String { text("NewConfiguration") }

    public var emptyConfiguration: String { text("EmptyConfiguration") }

    public var subscriptionsConfigHelp: String { text("SubscriptionsConfigHelp") }

    public var trayVariablesField: String { text("TrayVariablesField") }

    public var sessionOnlyTag: String { text("SessionOnlyTag") }

    public var trayVariablesHelp: String { text("TrayVariablesHelp") }
    public var agentsRightsField: String { text("AgentsRightsField") }
    public var agentsSudo: String { text("AgentsSudo") }
    public var agentsSudoHelp: String { text("AgentsSudoHelp") }
    public var cancelLaunch: String { text("CancelLaunch") }
    public var columnLastUsed: String { text("ColumnLastUsed") }
    public var copyError: String { text("CopyError") }
    public var copyOutput: String { text("CopyOutput") }
    public var launchFoldersHelp: String { text("LaunchFoldersHelp") }
    public var launchFoldersTitle: String { text("LaunchFoldersTitle") }
    public var noFolderMatches: String { text("NoFolderMatches") }
    public var searchFolders: String { text("SearchFolders") }
    public var configColumnChosen: String { text("ConfigColumnChosen") }
    public var settingsTelemetry: String { text("SettingsTelemetry") }
    public var searchWordsTelemetry: String { text("SearchWordsTelemetry") }
    public var telemetryField: String { text("TelemetryField") }
    public var telemetryHelp: String { text("TelemetryHelp") }
    public var telemetryAntigravityNote: String { text("TelemetryAntigravityNote") }

    public var trayVariableWhenOtherSubscription: String { text("TrayVariableWhenOtherSubscription") }

    public var trayVariableWhenAlways: String { text("TrayVariableWhenAlways") }

    public var trayVariableWhenFrozen: String { text("TrayVariableWhenFrozen") }


    public var trayVariableAgentsToolkitAccount: String { text("TrayVariableAgentsToolkitAccount") }

    public var trayVariableCodexHome: String { text("TrayVariableCodexHome") }

    public var trayVariableSshConnection: String { text("TrayVariableSshConnection") }

    public var trayVariableAgyCliDisableAutoUpdate: String { text("TrayVariableAgyCliDisableAutoUpdate") }

    public var configurationTip: String { text("ConfigurationTip") }

    public var agentDefaultNone: String { text("AgentDefaultNone") }

    public var claudeAddTitle: String { text("ClaudeAddTitle") }

    public var claudeAddHelp: String { text("ClaudeAddHelp") }

    public var claudeCopyField: String { text("ClaudeCopyField") }

    public var claudeSeedSettings: String { text("ClaudeSeedSettings") }

    public var claudeSeedInstructions: String { text("ClaudeSeedInstructions") }

    public var claudeSeedRules: String { text("ClaudeSeedRules") }

    public var claudeSeedSkills: String { text("ClaudeSeedSkills") }

    public var claudeSeedAgents: String { text("ClaudeSeedAgents") }

    public var claudeSeedCommands: String { text("ClaudeSeedCommands") }

    public var claudeSeedOutputStyles: String { text("ClaudeSeedOutputStyles") }

    public var claudeSeedMcp: String { text("ClaudeSeedMcp") }

    public var claudeSeedNothing: String { text("ClaudeSeedNothing") }



    public var masterBadge: String { text("MasterBadge") }

    public var makeMaster: String { text("MakeMaster") }

    public var takeFromMaster: String { text("TakeFromMaster") }

    public var giveToMaster: String { text("GiveToMaster") }

    public var syncTitleFrom: String { text("SyncTitleFrom") }

    public var syncTitleTo: String { text("SyncTitleTo") }

    public var syncHelp: String { text("SyncHelp") }

    public var syncItemsField: String { text("SyncItemsField") }

    public var syncChangesField: String { text("SyncChangesField") }

    public var syncNothing: String { text("SyncNothing") }

    public var syncApply: String { text("SyncApply") }

    public var syncAdded: String { text("SyncAdded") }

    public var syncReplaced: String { text("SyncReplaced") }

    public var syncRemoved: String { text("SyncRemoved") }

    public var syncDone: String { text("SyncDone") }

    public var syncDoneNoBackup: String { text("SyncDoneNoBackup") }

    public var trayVariableClaudeConfigDir: String { text("TrayVariableClaudeConfigDir") }

}

private let englishTexts: [String: String] = [
    "AppTitle": "Agents",
    "NewAgent": "New agent",
    "NewAgentIn": "New agent in",
    "OpeningAgent": "Opening the agent…",
    "ChooseFolder": "Choose folder…",
    "DefaultFolderMenu": "Default folder",
    "LastUsedFolder": "Last used",
    "AlwaysFolder": "Always this folder",
    "Settings": "Settings",
    "SettingsMenu": "Settings…",
    "SettingsSearch": "Search settings",
    "SettingsNothingFound": "Nothing found",
    "SettingsAppearance": "Appearance & Behavior",
    "SettingsSystem": "System Settings",
    "SettingsLaunch": "Launch",
    "LanguageField": "Language:",
    "OkButton": "OK",
    "ApplyButton": "Apply",
    "Forward": "Forward",
    "AgentField": "Agent:",
    "SubscriptionsField": "Subscriptions:",
    "ColumnDefault": "Default",
    "ColumnName": "Name",
    "ColumnPlan": "Plan",
    "NothingToShow": "Nothing to show",
    "ShortcutGroupCard": "Card",
    "ShortcutGroupAgents": "Agents",
    "ExpandAll": "Expand all",
    "CollapseAll": "Collapse all",
    "EditShortcut": "Record a shortcut",
    "RemoveShortcut": "Remove the shortcut",
    "FindByShortcut": "Find by shortcut",
    "ShortcutFilter": "Filter actions",
    "SettingsAgents": "Agents",
    "SettingsFolders": "Folders",
    "SettingsTerminal": "Terminal",
    "DataFolder": "Data folder",
    "DataFolderHelp": "Settings, subscriptions, status-line records and logs.",
    "OpenButton": "Open",
    "WindowsTerminal": "Windows Terminal",
    "TerminalHelp": "Where new agents and resumed sessions open.",
    "TerminalNewWindow": "New window",
    "TerminalNewTab": "New tab in the last window",
    "TerminalAppField": "Terminal emulator",
    "TerminalAppHelp": "The program new agents and resumed sessions open in: a name on PATH (kitty, foot, gnome-terminal) or a full path. Empty: xdg-terminal-exec, then $TERMINAL, then the first common terminal found.",
    "TerminalAppAutomatic": "Automatic: {0}",
    "SubscriptionsHelp": "The marked one is the default: the tray menu, Resume and the tile selected when the card opens use it.",
    "AddClaudeSubscription": "Add Claude subscription",
    "RenameAccount": "Rename",
    "SaveButton": "Save",
    "SignIn": "Sign in",
    "SignedIn": "Signed in",
    "NotSignedIn": "Not signed in",
    "HotkeysTitle": "Keyboard shortcuts",
    "HotkeysHelp": "Double-click an action, or select it and press ✎, then press the keys. Esc cancels.",
    "HotkeyToggleCard": "Open or close the card",
    "HotkeyHistory": "Session history",
    "HotkeyNotSet": "Not set",
    "HotkeyRecording": "Press keys…",
    "HotkeyClear": "Clear",
    "HotkeyTaken": "Another app uses this shortcut",
    "HotkeyNeedsModifier": "Use Ctrl, Alt or Win with a letter, digit, F-key or arrow",
    "HotkeyUsedFor": "Already used for “{0}”",
    "Subscriptions": "Subscriptions",
    "AddSubscription": "Add subscription",
    "MainAccountName": "Main",
    "DefaultBadge": "Default",
    "RemoveAccount": "Remove",
    "FiveHourLimit": "5-hour",
    "WeeklyLimit": "Weekly",
    "MonthlyLimit": "Monthly",
    "ResetsIn": "resets in {0}",
    "WindowReset": "reset",
    "NoUsageYet": "No limit data yet. It arrives with the first reply in a session.",
    "NoAgyDataYet": "No limit data yet. It arrives once agy runs with the Agents Toolkit status line (the installer sets it up).",
    "UpdatedAgo": "updated {0} ago",
    "ActiveSessions": "Active sessions",
    "NoSessions": "No active sessions",
    "NoSessionsShort": "no active sessions",
    "Working": "working",
    "Idle": "idle",
    "McpHelp": "The tray's own MCP server: through it one agent opens and runs others. A token says what an agent may do and which subscriptions have it; the tray writes it into their settings, and agents see it in their next session. A server's agents get these rights only if you allow it when you launch an agent there.",
    "SearchWordsMcp": "mcp server agents other sessions headless token skill send prompt open_session",
    "SettingsMcp": "MCP server",
    "TrayFinishedFew": "finished",
    "TrayFinishedMany": "finished",
    "TrayFinishedOne": "finished",
    "TrayWaitingFew": "waiting for you",
    "TrayWaitingMany": "waiting for you",
    "TrayWaitingOne": "waiting for you",
    "ConfigColumnChosen": "Chosen",
    "SettingsTelemetry": "Telemetry",
    "SearchWordsTelemetry": "telemetry analytics privacy error reports statistics",
    "TileViewField": "The card shows subscriptions:",
    "Waiting": "waiting for you",
    "Running": "running",
    "TokensOf": "{0} of {1}",
    "NoContext": "no context data yet",
    "RecentSessions": "Recent",
    "Resume": "Resume",
    "Ago": "{0} ago",
    "GoToWindow": "Go to window",
    "OpenFolder": "Open folder",
    "Detached": "detached",
    "Headless": "no terminal",
    "PromptNotTypedTitle": "The prompt is not in the session",
    "PromptNotTypedText": "An agent opened {0} in {1}, but its prompt did not get into the input. Copy it and paste it yourself.",
    "PromptNotOpenedText": "An agent asked for a session of {0} in {1}, but it did not open. You can copy its prompt.",
    "CopyPrompt": "Copy prompt",
    "FilesPaused": "files: paused",
    "FilesProblem": "files: problem",
    "FilesConflicts": "files: conflicts",
    "FilesPreparing": "files: preparing",
    "FilesFirstPass": "files: copying",
    "FilesStopped": "files: stopped",
    "StopSession": "Stop",
    "StopTitle": "Stop session?",
    "StopText": "“{0}” will be terminated together with its tools. Unsaved work in it is lost.",
    "Cancel": "Cancel",
    "ReadError": "Couldn't read the sessions",
    "LaunchError": "Couldn't start the agent",
    "FolderMapRefused": "The folder could not be prepared on the server: {0}",
    "ActionError": "That didn't work",
    "WindowNotFound": "Couldn't find the window of this session",
    "AgentNotFound": "{0} was not found",
    "TerminalNotAllowed": "Agents Toolkit may not control Terminal",
    "TerminalNotAllowedText": "macOS did not let Agents Toolkit open Terminal: its question about it was declined or not answered. Try again and answer Allow (OK); if macOS does not ask any more, turn on Terminal under Agents Toolkit in System Settings > Privacy & Security > Automation.",
    "TerminalNoAnswer": "No answer to macOS's question",
    "TerminalNoAnswerText": "macOS asked whether Agents Toolkit may control Terminal, and the question timed out. Try again and answer Allow (OK).",
    "Back": "Back",
    "SearchSessions": "Search sessions",
    "SearchPlaceholder": "Title, folder or prompt",
    "SearchAll": "All",
    "SearchLoading": "Reading sessions…",
    "SearchNoMatches": "No sessions match",
    "LanguageMenu": "Language",
    "OpenDataFolder": "Open data folder",
    "OpenCard": "Open card",
    "Exit": "Exit",
    "AddName": "Name",
    "RemoveTitle": "Remove subscription?",
    "RemoveText": "“{0}” leaves the tray.",
    "ErrNameRequired": "Enter a name",
    "ErrNameTooLong": "The name is too long",
    "ErrNameTaken": "This name is already used",
    "ErrNotFound": "This subscription is gone",
    "ErrMainImmutable": "The main subscription can't be removed",
    "LanguageName": "English",
    "SessionsOne": "session",
    "SessionsFew": "sessions",
    "SessionsMany": "sessions",
    "WorkingOne": "working",
    "WorkingFew": "working",
    "WorkingMany": "working",
    "IdleOne": "idle",
    "IdleFew": "idle",
    "IdleMany": "idle",
    "DurationDays": "{0}d",
    "DurationHours": "{0}h",
    "DurationMinutes": "{0}m",
    "DurationUnderMinute": "<1m",
    "SearchWordsAppearance": "appearance behavior behaviour look",
    "SearchWordsSystem": "system general common",
    "SearchWordsLanguage": "language interface",
    "SearchWordsDataFolder": "data folder logs config settings files",
    "SearchWordsAgents": "default agent subscriptions account master sync name rename add remove sign in claude codex antigravity",
    "SearchWordsLaunch": "launch start run",
    "SearchWordsFolders": "default folder directory last used recent pin pinned always",
    "SearchWordsTerminal": "terminal wt window tab console",
    "SearchWordsTerminalApp": "terminal emulator console program kitty foot alacritty ghostty wezterm konsole gnome xterm",
    "SearchWordsShortcuts": "keyboard shortcuts hotkeys keys keybindings keymap",
    "AddCodexSubscription": "Add Codex subscription",
    "CodexAddTitle": "Add a Codex subscription",
    "CodexAddHelp": "It gets a Codex folder of its own (CODEX_HOME) in the app's data folder, with its own sign-in, sessions and history. After adding, a terminal runs codex login: sign in with the other ChatGPT account in the browser (a private window keeps your main login; the terminal shows the link).",
    "CodexCopyField": "Copy from {0}, the master Codex subscription:",
    "CodexSeedConfig": "Settings (config.toml): model, MCP servers, trusted projects",
    "CodexSeedInstructions": "Instructions (AGENTS.md)",
    "CodexSeedSkills": "Skills (skills)",
    "CodexSeedPrompts": "Prompts (prompts)",
    "CodexSeedRules": "Command rules (rules)",
    "CodexSeedNothing": "The main Codex folder has nothing to copy: Codex starts with its defaults.",
    "CodexAddButton": "Add and sign in",
    "FolderRemoveTitle": "Remove “{0}”?",
    "FolderKeep": "Remove, keep its {0} folder",
    "FolderDelete": "Remove and delete its folder (sign-in, history)",
    "FolderNotDeleted": "The subscription was removed, but its folder could not be deleted: {0}",
    "AddAntigravitySubscription": "Add Antigravity subscription",
    "AgyAddTitle": "Add an Antigravity subscription",
    "AgyAddHelp": "It gets a folder of its own in the app's data folder, with its own sign-in, conversations and settings. Antigravity keeps this login in a file in that folder, which it does when it runs over SSH: SSH_CONNECTION is set for it and for the commands it runs. After adding, a terminal runs agy: sign in with the other Google account in the browser (a private window keeps your main login).",
    "AgyAddWarning": "Risk to your Google account: Antigravity's terms call access through third-party tools a breach, and using several accounts to get around quotas or pool them a violation; Google has suspended accounts for both. Forum answers, not official policy, allow switching by hand between separately paid accounts. This app starts the official agy on a login of its own in a way Google does not document. You decide whether to add it.",
    "AgyCopyField": "Copy from {0}, the master Antigravity subscription:",
    "AgySeedSettings": "Settings (settings.json): trusted folders, model; the status line is set either way",
    "AgySeedMcp": "MCP servers (mcp_config.json)",
    "AgySeedNothing": "The main Antigravity folder has nothing to copy: Antigravity starts with its defaults.",
    "SearchSubscriptions": "Search subscriptions",
    "SubscriptionViewMenu": "View",
    "ViewTiles": "Tiles",
    "ViewIcons": "Icons",
    "ViewList": "List",
    "HideTile": "Hide tile",
    "TileBackgroundMenu": "Background",
    "TileSettingsMenu": "Tile settings…",
    "ShowHiddenTiles": "Show hidden tiles ({0})",
    "AllTilesHidden": "Every tile is hidden. Bring them back with the button under “+”.",
    "SettingsTiles": "Tiles",
    "TileViewTitle": "How the card shows subscriptions",
    "ViewAuto": "By their number",
    "ViewAutoDetail": "tiles up to 4, icons up to 16, then the list",
    "TilesTitle": "Subscription tiles",
    "TilesHelp": "A hidden tile leaves the card only: its sessions are still listed, and the tray menu and resumed sessions still use its subscription. Bring it back here or with “Show hidden tiles” under “+” in the card. The background colours the tile, its icon and its line in the list.",
    "ColumnShown": "Shown",
    "ColumnAgent": "Agent",
    "ColumnBackground": "Background",
    "ShowAllTiles": "Show all",
    "TileBackgroundField": "Background of “{0}”:",
    "SearchWordsTileView": "view layout tiles icons list number count compact",
    "SearchWordsTiles": "hide hidden show visible colour color background tint",
    "TileColorNone": "No background",
    "TileColorRed": "Red",
    "TileColorOrange": "Orange",
    "TileColorYellow": "Yellow",
    "TileColorGreen": "Green",
    "TileColorTeal": "Teal",
    "TileColorBlue": "Blue",
    "TileColorPurple": "Purple",
    "TileColorPink": "Pink",
    "TileColorGray": "Grey",
    "HistoryButton": "History",
    "SettingsHistory": "Session history",
    "HistoryFoldersTitle": "Project folders",
    "HistoryFoldersHelp": "A pinned folder's tab comes right after “All” in the history and stays there. A hidden folder leaves the history together with its sessions; tick it again to bring it back. Right-click a tab in the history to pin or hide its folder.",
    "ColumnPinned": "Pinned",
    "ColumnFolder": "Folder",
    "AddHistoryFolder": "Add folder…",
    "SearchWordsHistory": "history sessions project folders pin pinned unpin hide hidden show tabs pages",
    "PinTab": "Pin tab",
    "UnpinTab": "Unpin tab",
    "HideFolder": "Hide folder",
    "HistorySettingsMenu": "History settings…",
    "PinSession": "Pin to the top of Recent",
    "UnpinSession": "Unpin",
    "SearchRange": "{0}–{1} of {2}",
    "PreviousPage": "Previous page",
    "NextPage": "Next page",
    "TooltipContext": "Context",
    "TooltipModel": "Model",
    "TooltipStarted": "Started",
    "TooltipLastActive": "Last active",
    "TooltipPrompts": "Prompts",
    "SettingsVersions": "Installations",
    "InstallsField": "Found on this computer:",
    "ColumnTray": "Tray",
    "ColumnMethod": "Installed with",
    "ColumnVersion": "Version",
    "ColumnPath": "Path",
    "OnPathMark": "PATH",
    "InstallsHelp": "The tray starts the marked install; PATH marks the one a terminal runs.",
    "RescanTip": "Scan again and reload the versions",
    "AgentNotInstalled": "Not installed",
    "VersionTitle": "Version",
    "SwitchField": "Switch the selected install to:",
    "SwitchButton": "Switch…",
    "SwitchCommandHelp": "Opens a terminal running: {0}",
    "InstallTitle": "Install",
    "InstallField": "Install with:",
    "InstallButton": "Install…",
    "InstallRecommended": "{0} (recommended)",
    "InstallCommandHelp": "Opens a terminal running: {0}",
    "NotInstalledMark": "not installed",
    "UninstallButton": "Uninstall…",
    "UninstallCommandHelp": "Uninstalling the selected install opens a terminal running: {0}",
    "UninstallRemovesHelp": "Uninstalling the selected install removes: {0}",
    "UninstallSystemPackage": "The selected install belongs to the system's package manager; remove it there.",
    "UninstallUnknown": "The tray does not know how the selected install got here, so it cannot remove it.",
    "UninstallTitle": "Uninstall {0}?",
    "UninstallText": "{0} at {1} is removed in a terminal. Its settings, sign-ins and sessions stay.",
    "UninstallConfirm": "Uninstall",
    "NoAgentsTitle": "No coding agents installed",
    "NoAgentsText": "Install Claude Code, Codex or the Antigravity CLI to start agents from here.",
    "OpenInstallations": "Open Installations",
    "SwitchAgyHelp": "Opens a terminal: the tray downloads the build, checks its hash and replaces {0}, keeping the old binary. Older builds come from winget-pkgs: Antigravity has no official way to pick a version.",
    "SwitchSameVersion": "The selected install already has this version.",
    "FeedLatest": "latest {0}",
    "FeedStable": "stable {0}",
    "FeedChecked": "checked {0}",
    "FeedLoading": "Loading the versions…",
    "FeedError": "Could not load the versions: {0}",
    "VersionOnDisk": "{0} (on disk)",
    "VersionInstalled": "{0} (installed)",
    "SwitchHomebrew": "Homebrew keeps only the newest version of a cask: update it with brew, or install the agent another way to pick a version.",
    "SwitchSystemPackage": "This install belongs to the system's package manager: pick its version there.",
    "SwitchUnknown": "The tray does not know how this install got here, so it cannot change its version.",
    "SwitchToolMissing": "{0} was not found.",
    "SwitchStillUpdating": "Its updates are on: it may update itself again after a switch.",
    "UpdatesTitle": "Updates",
    "FreezeUpdates": "Freeze updates",
    "FreezeClaudeHelp": "Writes DISABLE_AUTOUPDATER=1 into {0}; switching versions keeps working.",
    "FreezeCodexHelp": "Turns off the update check in config.toml of every Codex folder ({0}) and the app-server daemon's own updater.",
    "FreezeAgyHelp": "Sets AGY_CLI_DISABLE_AUTO_UPDATE=true in {0} and for every agent the tray starts.",
    "FreezeNothing": "There is nothing to freeze yet: the agent has no folder of its own.",
    "UpdatedByPackageManager": "{0} updates this install only when you run it.",
    "UpdatedByUser": "This install never updates itself.",
    "FrozenDrift": "Frozen at {0}, but {1} is installed now.",
    "SwitchBack": "Switch back to {0}",
    "KeepVersion": "Keep {0}",
    "CodexDaemon": "App-server daemon {0}",
    "MethodNative": "native installer",
    "MethodNpm": "npm",
    "MethodBun": "bun",
    "MethodLegacyLocal": "old local install",
    "MethodHomebrew": "Homebrew",
    "MethodWinGet": "WinGet",
    "MethodSystemPackage": "system package",
    "MethodStandalone": "standalone installer",
    "MethodScript": "install script",
    "MethodOther": "other",
    "SearchWordsVersions": "version versions update updates upgrade downgrade rollback pin freeze frozen install installation npm homebrew brew winget path",
    "SettingsConfigurations": "Configurations",
    "ConfigurationsField": "Configurations:",
    "NoConfiguration": "No configuration",
    "AddConfiguration": "Add a configuration",
    "RemoveConfiguration": "Remove the configuration",
    "CopyConfiguration": "Copy the configuration",
    "NewConfigurationName": "Configuration {0}",
    "ConfigNameField": "Name:",
    "ArgumentsField": "Arguments:",
    "AddFlag": "Add flag…",
    "OtherFlag": "Other flag…",
    "RemoveRow": "Remove",
    "MoveUp": "Move up",
    "MoveDown": "Move down",
    "EnvironmentField": "Environment variables:",
    "AddVariable": "Add variable…",
    "OtherVariable": "Other variable…",
    "ConfigPreview": "Starts: {0}",
    "ConfigurationsHelp": "The radio marks the agent's default: a subscription without a configuration of its own starts with it. Values are kept in the encrypted settings. Put a key into a variable: flags can be read on the agent's command line.",
    "DangerousFlag": "turns safety checks off",
    "ProblemNameEmpty": "Give the configuration a name.",
    "ProblemNameTaken": "Another configuration of this agent has this name.",
    "ProblemFlagInvalid": "{0}: not a flag (it starts with - or --).",
    "ProblemFlagReserved": "{0}: the tray sets this itself.",
    "ProblemValueMissing": "{0} needs a value.",
    "ProblemValueNotTaken": "{0} takes no value.",
    "ProblemValueNotAChoice": "{0}: pick one of its values.",
    "ProblemValueUnsafe": "{0}: the value has a line break or a character the terminal reads itself (\" & | < > ^ % !).",
    "ProblemVariableInvalid": "{0}: not a variable name.",
    "ProblemVariableReserved": "{0}: the tray sets this itself.",
    "ProblemVariableUnsafe": "{0}: the value has a line break or is too long.",
    "ConfigurationMenu": "Configuration",
    "EditConfigurations": "Edit configurations…",
    "SearchWordsConfigurations": "configuration configurations run flag flags argument arguments option options environment variable variables env profile",
    "FlagClaudeModel": "Model for the session: an alias (fable, opus, sonnet) or a model's full name.",
    "FlagClaudePermissionMode": "Permission mode the session starts in.",
    "FlagClaudeEffort": "Effort level for the session.",
    "FlagClaudeFallbackModel": "Models to fall back to when the main one is overloaded.",
    "FlagClaudeAgent": "Agent for the session; overrides the 'agent' setting.",
    "FlagClaudeAddDir": "Another directory Claude can access.",
    "FlagClaudeAllowedTools": "Tools to allow, e.g. Bash(git *) Edit.",
    "FlagClaudeDisallowedTools": "Tools to deny, e.g. Bash(rm *).",
    "FlagClaudeAppendSystemPrompt": "Text added to the end of the default system prompt.",
    "FlagClaudeMcpConfig": "MCP servers from a JSON file.",
    "FlagClaudeStrictMcpConfig": "Only the MCP servers from --mcp-config.",
    "FlagClaudeSettings": "A settings file to load on top of the others.",
    "FlagClaudeIde": "Connect to the IDE on startup.",
    "FlagClaudeChrome": "Turn on Claude in Chrome.",
    "FlagClaudeVerbose": "Verbose output.",
    "FlagClaudeDebug": "Debug mode, optionally for some categories (e.g. hooks,mcp).",
    "FlagClaudeSafeMode": "Start with every customization off.",
    "FlagClaudeAllowDangerouslySkipPermissions": "Allow bypassing permission checks as an option, without turning it on.",
    "FlagClaudeDangerouslySkipPermissions": "Bypass every permission check. Only for sandboxes without internet access.",
    "FlagCodexModel": "Model the agent uses.",
    "FlagCodexProfile": "Layer $CODEX_HOME/<name>.config.toml on top of the base config.",
    "FlagCodexSandbox": "Sandbox policy for the commands the model runs.",
    "FlagCodexAskForApproval": "When the model asks for approval before running a command.",
    "FlagCodexApproveForMe": "Route approval requests through automatic review.",
    "FlagCodexSearch": "Live web search for the model.",
    "FlagCodexAddDir": "Another directory writable alongside the workspace.",
    "FlagCodexConfig": "A config value: key=value, parsed as TOML.",
    "FlagCodexEnable": "Turn a feature on (features.<name>=true).",
    "FlagCodexDisable": "Turn a feature off (features.<name>=false).",
    "FlagCodexOss": "Use an open-source provider.",
    "FlagCodexLocalProvider": "Local provider for --oss.",
    "FlagCodexNoAltScreen": "Inline mode: keep the terminal's scrollback.",
    "FlagCodexNoDaemon": "Run without the shared background server.",
    "FlagCodexDangerouslyBypassApprovalsAndSandbox": "Run commands without approvals or a sandbox. Only for externally sandboxed machines.",
    "FlagAntigravityModel": "Model for the session.",
    "FlagAntigravityMode": "Execution mode the session starts in.",
    "FlagAntigravityEffort": "Reasoning effort for the session.",
    "FlagAntigravityAgent": "Agent for the session.",
    "FlagAntigravityAddDir": "Another directory in the workspace.",
    "FlagAntigravityProject": "Project id or name for the session.",
    "FlagAntigravityNewProject": "Create a new project for the session.",
    "FlagAntigravitySandbox": "Run in a sandbox with terminal restrictions.",
    "FlagAntigravityRemoteControl": "Open a remote connection on startup.",
    "FlagAntigravitySettings": "Settings for this session only: JSON or a file.",
    "FlagAntigravityLogFile": "Where the CLI writes its log.",
    "FlagAntigravityDangerouslySkipPermissions": "Approve every tool request without asking.",
    "EnvAnthropicModel": "The model to use.",
    "EnvClaudeCodeSubagentModel": "Default model for subagents.",
    "EnvClaudeCodeMaxOutputTokens": "Maximum output tokens for most requests.",
    "EnvMaxThinkingTokens": "Fixed token budget for extended thinking.",
    "EnvMaxMcpOutputTokens": "Maximum tokens in an MCP tool's response (default 25000).",
    "EnvBashDefaultTimeoutMs": "Default timeout of a shell command, in ms (120000).",
    "EnvBashMaxTimeoutMs": "Longest timeout the model may set for a shell command, in ms (600000).",
    "EnvMcpTimeout": "Timeout of an MCP server's startup, in ms (30000).",
    "EnvDisableTelemetry": "Any value opts out of telemetry.",
    "EnvHttpsProxy": "HTTPS proxy for network connections.",
    "ColumnArguments": "Arguments",
    "FlagClaudeRemoteControl": "Start the session with Remote Control on, optionally under a name.",
    "FlagClaudeRemoteControlSessionNamePrefix": "Prefix of Remote Control session names (default: the computer's name).",
    "FlagClaudeName": "Display name of the session (prompt box, /resume picker, terminal title).",
    "FlagClaudeWorktree": "Create a git worktree for the session, optionally named.",
    "AgentDefaultChoice": "Agent default ({0})",
    "NewConfiguration": "New configuration…",
    "EmptyConfiguration": "Empty configuration",
    "SubscriptionsConfigHelp": "A subscription can start with a configuration of its own; otherwise it follows the agent's default. A tile's right-click menu and the arrow next to \"New agent\" change it too.",
    "TrayVariablesField": "Set by the tray:",
    "SessionOnlyTag": "session only, removed after",
    "AgentsRightsField": "Agents' rights",
    "AgentsSudo": "Agents may use sudo without a password",
    "AgentsSudoHelp": "Packages from the server's repositories the agents install either way, through the tray's helper, once you allow it in their terminal. Ticked, they can run anything as root the same way: for a server that serves agents only.",
    "CancelLaunch": "Cancel the launch",
    "ColumnLastUsed": "Last used",
    "CopyError": "Copy the error",
    "CopyOutput": "Copy the output",
    "LaunchFoldersHelp": "The folders \"New agent in\" offers: the default one, the last and the recent ones. Untick a folder to leave it out (the arrow's menu hides one too); the default folder always stays.",
    "LaunchFoldersTitle": "Folders in New agent in",
    "NoFolderMatches": "No folder matches",
    "SearchFolders": "Search folders",
    "TelemetryField": "What to turn off:",
    "TelemetryHelp": "Ticked: the tray turns this off in every launch of the agent on this computer. All of it is ticked until you untick it; agents on a server always start with it off. The agent's own settings and your environment are not changed.",
    "TelemetryAntigravityNote": "The Antigravity CLI keeps this choice with your account, and the tray cannot pass it at launch: open /config in the CLI and turn off Enable Telemetry.",
    "TelemetryClaudeTelemetry": "Usage telemetry, with feature-flag fetching and the \"How is Claude doing?\" survey",
    "TelemetryClaudeErrorReports": "Error reports",
    "TelemetryCodexAnalytics": "Analytics (metrics exporters you set up under otel stay)",
    "TrayVariablesHelp": "The tray sets these in the agent's process for that session only: they are saved nowhere and are gone once the session ends. A configuration cannot set them.",
    "TrayVariableWhenOtherSubscription": "for subscriptions besides the main one",
    "TrayVariableWhenAlways": "for every launch from the tray",
    "TrayVariableWhenFrozen": "while updates are frozen (Installations)",
    "TrayVariableAgentsToolkitAccount": "Tells the status line which subscription the session runs on.",
    "TrayVariableCodexHome": "The subscription's own Codex folder: its sign-in, sessions and config.",
    "TrayVariableSshConnection": "agy keeps the sign-in in a file of its folder, not in the system's credential store, only in an SSH session; this marker makes the session one, so a subscription besides the main one keeps its own sign-in. agy and the commands it runs see an SSH session.",
    "TrayVariableAgyCliDisableAutoUpdate": "Keeps the Antigravity CLI from updating itself.",
    "ConfigurationTip": "Configuration: {0}",
    "AgentDefaultNone": "Agent default (none)",
    "SettingsMethod": "Method",
    "MethodHelp": "New agents and resumed sessions of every subscription start in the method checked here, unless the subscription has one of its own: pick it above. An IDE runs the agent in its own terminal through the Agents Toolkit plugin.",
    "MethodSystemTag": "system",
    "MethodPluginMissing": "Plugin not installed",
    "MethodPluginOutdated": "The plugin is older than this version of the tray",
    "MethodPluginInstalled": "Plugin installed",
    "InstallPlugin": "Install Plugin",
    "UpdatePlugin": "Update Plugin",
    "InstallingPlugin": "Installing…",
    "PluginRestartNote": "Restart {0} to load the plugin.",
    "RestartNeeded": "Restart needed",
    "PluginInstallFailed": "The plugin was not installed: {0}",
    "MethodSaveBlocked": "Install the plugin of {0} to save, or choose another method.",
    "MethodSubscriptionsHelp": "This subscription's agents start in the method checked here; Default follows the method of All subscriptions.",
    "StopActionField": "When Stop ends an agent:",
    "StopCloseTab": "Close its tab",
    "StopCloseWindow": "Close the whole window",
    "StopActionHelp": "The whole window is the IDE's window: its plugin closes it, with every agent and file open in it (plugin 1.2.0 or later). Terminals give each agent a window of its own, which closes either way.",
    "AgentSessionsField": "What an agent with this token may do:",
    "AgentsOpenSessions": "Open sessions of other agents; you read the prompt and send it",
    "AgentsRunHeadless": "Run agents without a terminal; the prompt is sent at once",
    "TokenSkill": "Give the agents a skill on when and how to use this",
    "AgentSessionsHelp": "Work that starts without you spends the subscription's limit and may do what that agent's own settings and its launch configuration allow. An open session can be watched and stopped in its terminal. The app keeps the skill (agents-toolkit) up to date and removes it with the token.",
    "TokensField": "Tokens:",
    "ColumnTokenRights": "Allows",
    "ColumnTokenSubscriptions": "Subscriptions",
    "AddToken": "New token",
    "RemoveToken": "Delete the token",
    "EditToken": "Change the token",
    "CopyToken": "Copy the token",
    "CopyTokenEntry": "Copy JSON",
    "CopyTokenEntryHelp": "Copy the server with this token as JSON, for the MCP settings of another program",
    "TokenCopied": "Copied",
    "TokenNotCopied": "Not copied",
    "NoTokens": "No tokens: agents cannot open or run others.",
    "TokensHelp": "A subscription has one token or none. A deleted token stops working at once, in open sessions too. A new one can be copied after Apply.",
    "TokenAllowsOpen": "open",
    "TokenAllowsSend": "open and send",
    "TokenAllowsHeadless": "run without a terminal",
    "TokenNoSubscriptions": "none",
    "NewTokenTitle": "New token",
    "NewTokenName": "Token {0}",
    "EditTokenTitle": "Token \"{0}\"",
    "AgentsSendPrompts": "and send the prompt without you, in the open terminal",
    "TokenSubscriptionsField": "Subscriptions that have it:",
    "TokenTakenFrom": "now has the token \"{0}\"",
    "TokenNameTaken": "Another token has this name.",
    "TokenNothingAllowed": "Allow at least one thing.",
    "AccessSessionsDetail": "On that server only, as far as your MCP tokens allow",
    "MethodDefaultChoice": "Default ({0})",
    "MethodSearching": "Looking for terminals and IDEs…",
    "MethodScopeField": "Subscription:",
    "MethodScopeAll": "All subscriptions",
    "MethodsField": "Launch methods:",
    "MethodColumnChosen": "Chosen",
    "ColumnPlugin": "Plugin",
    "MethodPluginNeeded": "{0} (plugin needed)",
    "LaunchMethodMenu": "Launch in",
    "EditLaunchMethods": "Edit launch methods…",
    "LaunchMethodTip": "Starts in: {0}",
    "ConsoleAppName": "Console window",
    "LinuxTerminalAppName": "Terminal ({0})",
    "AppMissingText": "{0} is not on this computer any more. Choose another launch method in Settings › Launch › Method.",
    "HelperMissingText": "{0} has no Agents Toolkit plugin yet. Install it in Settings › Launch › Method.",
    "HelperSilentText": "{0} opened the folder but did not start the agent. If the plugin was installed just now, restart {0}; also check that the plugin is enabled.",
    "OpenMethodSettings": "Open Settings",
    "SearchWordsMethod": "launch method terminal ide vs code vscode cursor jetbrains rider idea intellij webstorm pycharm clion goland plugin wezterm alacritty iterm ghostty kitty console",
    "ClaudeAddTitle": "Add a Claude subscription",
    "ClaudeAddHelp": "It gets a Claude Code folder of its own (CLAUDE_CONFIG_DIR) in the app's data folder, with its own full sign-in (Remote Control works), settings, sessions and history. After adding, a terminal runs claude auth login: sign in with the other Claude account in the browser (a private window keeps your main login; the terminal shows the link).",
    "ClaudeCopyField": "Copy from {0}, the master Claude subscription:",
    "ClaudeSeedSettings": "Settings (settings.json): permissions, hooks, model",
    "ClaudeSeedInstructions": "Instructions (CLAUDE.md)",
    "ClaudeSeedRules": "Rules (rules)",
    "ClaudeSeedSkills": "Skills (skills, without those synced from claude.ai)",
    "ClaudeSeedAgents": "Subagents (agents)",
    "ClaudeSeedCommands": "Commands (commands)",
    "ClaudeSeedOutputStyles": "Output styles (output-styles)",
    "ClaudeSeedMcp": "MCP servers (mcpServers of .claude.json)",
    "ClaudeSeedNothing": "The master has nothing to copy: Claude Code starts with its defaults.",
    "MasterBadge": "master",
    "MakeMaster": "Make master",
    "TakeFromMaster": "Take from master",
    "GiveToMaster": "Give to master",
    "SyncTitleFrom": "From {0} (master) into {1}",
    "SyncTitleTo": "From {0} into {1} (master)",
    "SyncHelp": "{0} becomes a copy of {1} for the ticked items: what {1} lacks is removed from {0}. Files that are replaced or removed are copied to a backup folder first. Sessions, memory and the sign-in are not touched.",
    "SyncItemsField": "Items:",
    "SyncChangesField": "Changes:",
    "SyncNothing": "Nothing to change.",
    "SyncApply": "Sync",
    "SyncAdded": "added",
    "SyncReplaced": "replaced",
    "SyncRemoved": "removed",
    "SyncDone": "Done: {0} changes. Backup: {1}",
    "SyncDoneNoBackup": "Done: {0} changes.",
    "TrayVariableClaudeConfigDir": "The subscription's own Claude Code folder: its sign-in, settings and sessions.",
    "BrowserProfileField": "Browser profile:",
    "BrowserProfileNone": "None",
    "OpenBrowser": "Open browser",
    "NewBrowserProfile": "New profile",
    "BrowserProfileHelpClaude": "Claude in Chrome connects to the session of the account it is signed in to: sign in to the extension in this profile with this subscription's account. Claude Code then starts with the browser tools on (CLAUDE_CODE_ENABLE_CFC).",
    "BrowserProfileHelpCodex": "The tray only opens this profile. Codex works in the profile where its Chrome extension is active.",
    "BrowserProfileHelpAntigravity": "The tray only opens this profile. Antigravity's /browser works in the Chrome that runs with remote debugging allowed.",
    "NoBrowsers": "Chrome or Edge was not found on this computer.",
    "BrowserProfileMissing": "not found",
    "BrowserStepIntro": "Choose a browser profile for {0}, or close the window to skip it (Settings › Subscriptions has it later).",
    "BrowserStepDone": "Done",
    "TrayVariableClaudeCodeEnableCfc": "Claude in Chrome on: the extension in the subscription's browser profile connects to this session.",
    "TrayVariableWhenBrowserProfile": "for a subscription with a browser profile",
]

private let russianTexts: [String: String] = [
    "AppTitle": "Агенты",
    "NewAgent": "Новый агент",
    "NewAgentIn": "Новый агент в",
    "OpeningAgent": "Агент открывается…",
    "ChooseFolder": "Выбрать папку…",
    "DefaultFolderMenu": "Папка по умолчанию",
    "LastUsedFolder": "Последняя использованная",
    "AlwaysFolder": "Всегда эта папка",
    "Settings": "Настройки",
    "SettingsMenu": "Настройки…",
    "SettingsSearch": "Поиск настроек",
    "SettingsNothingFound": "Ничего не найдено",
    "SettingsAppearance": "Внешний вид и поведение",
    "SettingsSystem": "Системные настройки",
    "SettingsLaunch": "Запуск",
    "LanguageField": "Язык:",
    "OkButton": "ОК",
    "ApplyButton": "Применить",
    "Forward": "Вперёд",
    "AgentField": "Агент:",
    "SubscriptionsField": "Подписки:",
    "ColumnDefault": "По умолчанию",
    "ColumnName": "Название",
    "ColumnPlan": "Тариф",
    "NothingToShow": "Нет элементов",
    "ShortcutGroupCard": "Карточка",
    "ShortcutGroupAgents": "Агенты",
    "ExpandAll": "Развернуть все",
    "CollapseAll": "Свернуть все",
    "EditShortcut": "Записать сочетание",
    "RemoveShortcut": "Удалить сочетание",
    "FindByShortcut": "Найти по сочетанию",
    "ShortcutFilter": "Фильтр действий",
    "SettingsAgents": "Агенты",
    "SettingsFolders": "Папки",
    "SettingsTerminal": "Терминал",
    "DataFolder": "Папка данных",
    "DataFolderHelp": "Настройки, подписки, записи строки состояния и логи.",
    "OpenButton": "Открыть",
    "WindowsTerminal": "Windows Terminal",
    "TerminalHelp": "Где открываются новые агенты и продолженные сессии.",
    "TerminalNewWindow": "Новое окно",
    "TerminalNewTab": "Новая вкладка в последнем окне",
    "TerminalAppField": "Эмулятор терминала",
    "TerminalAppHelp": "Программа, в которой открываются новые агенты и продолженные сессии: имя из PATH (kitty, foot, gnome-terminal) или полный путь. Пусто: xdg-terminal-exec, затем $TERMINAL, затем первый найденный из распространённых терминалов.",
    "TerminalAppAutomatic": "Автоматически: {0}",
    "SubscriptionsHelp": "Отмеченная — по умолчанию: её используют меню трея, «Продолжить» и плитка, выбранная при открытии карточки.",
    "AddClaudeSubscription": "Добавить подписку Claude",
    "RenameAccount": "Переименовать",
    "SaveButton": "Сохранить",
    "SignIn": "Войти",
    "SignedIn": "Вход выполнен",
    "NotSignedIn": "Не выполнен вход",
    "HotkeysTitle": "Горячие клавиши",
    "HotkeysHelp": "Дважды щёлкните действие или выберите его и нажмите ✎, затем нажмите клавиши. Esc отменяет.",
    "HotkeyToggleCard": "Открыть или закрыть карточку",
    "HotkeyHistory": "История сессий",
    "HotkeyNotSet": "Не задано",
    "HotkeyRecording": "Нажмите клавиши…",
    "HotkeyClear": "Очистить",
    "HotkeyTaken": "Сочетание занято другим приложением",
    "HotkeyNeedsModifier": "Нужен Ctrl, Alt или Win вместе с буквой, цифрой, F-клавишей или стрелкой",
    "HotkeyUsedFor": "Уже используется: «{0}»",
    "Subscriptions": "Подписки",
    "AddSubscription": "Добавить подписку",
    "MainAccountName": "Основная",
    "DefaultBadge": "По умолчанию",
    "RemoveAccount": "Удалить",
    "FiveHourLimit": "5 часов",
    "WeeklyLimit": "Неделя",
    "MonthlyLimit": "Месяц",
    "ResetsIn": "сброс через {0}",
    "WindowReset": "сброшен",
    "NoUsageYet": "Данных о лимитах пока нет. Они придут с первым ответом в сессии.",
    "NoAgyDataYet": "Данных о лимитах пока нет. Они придут, когда agy поработает со строкой состояния Agents Toolkit (её ставит установщик).",
    "UpdatedAgo": "обновлено {0} назад",
    "ActiveSessions": "Активные сессии",
    "NoSessions": "Нет активных сессий",
    "NoSessionsShort": "нет активных сессий",
    "Working": "работает",
    "Idle": "ждёт",
    "McpHelp": "Собственный MCP-сервер трея: через него один агент открывает и запускает других. Токен говорит, что можно агенту и у каких подписок он есть; трей сам пишет его в их настройки, агенты увидят его в следующей сессии. Агенты подключённого сервера получат эти права, только если вы разрешите это при запуске агента там.",
    "SearchWordsMcp": "mcp сервер агенты другие сессии без терминала токен скилл отправлять промпт open_session",
    "SettingsMcp": "MCP-сервер",
    "TrayFinishedFew": "закончили",
    "TrayFinishedMany": "закончили",
    "TrayFinishedOne": "закончила",
    "TrayWaitingFew": "ждут ответа",
    "TrayWaitingMany": "ждут ответа",
    "TrayWaitingOne": "ждёт ответа",
    "ConfigColumnChosen": "Выбрана",
    "SettingsTelemetry": "Телеметрия",
    "SearchWordsTelemetry": "телеметрия аналитика приватность отчёты ошибки статистика",
    "TileViewField": "Карточка показывает подписки:",
    "Waiting": "ждёт вашего ответа",
    "Running": "запущена",
    "TokensOf": "{0} из {1}",
    "NoContext": "данных о контексте пока нет",
    "RecentSessions": "Недавние",
    "Resume": "Продолжить",
    "Ago": "{0} назад",
    "GoToWindow": "Перейти к окну",
    "OpenFolder": "Открыть папку",
    "Detached": "отключена",
    "Headless": "без терминала",
    "PromptNotTypedTitle": "Промпт не попал в сессию",
    "PromptNotTypedText": "Агент открыл {0} в папке {1}, но промпт не попал в поле ввода. Скопируйте его и вставьте сами.",
    "PromptNotOpenedText": "Агент попросил открыть {0} в папке {1}, но сессия не открылась. Промпт можно скопировать.",
    "CopyPrompt": "Скопировать промпт",
    "FilesPaused": "файлы: пауза",
    "FilesProblem": "файлы: ошибка",
    "FilesConflicts": "файлы: конфликты",
    "FilesPreparing": "файлы: подготовка",
    "FilesFirstPass": "файлы: копирование",
    "FilesStopped": "файлы: остановлены",
    "StopSession": "Остановить",
    "StopTitle": "Остановить сессию?",
    "StopText": "Сессия «{0}» будет завершена вместе с её инструментами. Несохранённая работа пропадёт.",
    "Cancel": "Отмена",
    "ReadError": "Не удалось прочитать сессии",
    "LaunchError": "Не удалось запустить агента",
    "FolderMapRefused": "Не удалось подготовить папку на сервере: {0}",
    "ActionError": "Не получилось",
    "WindowNotFound": "Не удалось найти окно этой сессии",
    "AgentNotFound": "{0} не найден",
    "TerminalNotAllowed": "Agents Toolkit не может управлять Terminal",
    "TerminalNotAllowedText": "macOS не дала Agents Toolkit открыть Terminal: вопрос об этом отклонён или остался без ответа. Попробуйте снова и ответьте «Разрешить» (OK); если macOS больше не спрашивает, включите Terminal у Agents Toolkit в Системных настройках > Конфиденциальность и безопасность > Автоматизация.",
    "TerminalNoAnswer": "Нет ответа на вопрос macOS",
    "TerminalNoAnswerText": "macOS спросила, может ли Agents Toolkit управлять Terminal, но ответа не дождалась. Попробуйте снова и ответьте «Разрешить» (OK).",
    "Back": "Назад",
    "SearchSessions": "Поиск сессий",
    "SearchPlaceholder": "Название, папка или промпт",
    "SearchAll": "Все",
    "SearchLoading": "Читаю сессии…",
    "SearchNoMatches": "Ничего не найдено",
    "LanguageMenu": "Язык",
    "OpenDataFolder": "Открыть папку данных",
    "OpenCard": "Открыть карточку",
    "Exit": "Выход",
    "AddName": "Название",
    "RemoveTitle": "Удалить подписку?",
    "RemoveText": "Подписка «{0}» будет удалена из трея.",
    "ErrNameRequired": "Введите название",
    "ErrNameTooLong": "Слишком длинное название",
    "ErrNameTaken": "Такое название уже есть",
    "ErrNotFound": "Подписка не найдена",
    "ErrMainImmutable": "Основную подписку удалить нельзя",
    "LanguageName": "Русский",
    "SessionsOne": "сессия",
    "SessionsFew": "сессии",
    "SessionsMany": "сессий",
    "WorkingOne": "работает",
    "WorkingFew": "работают",
    "WorkingMany": "работают",
    "IdleOne": "ждёт",
    "IdleFew": "ждут",
    "IdleMany": "ждут",
    "DurationDays": "{0} д",
    "DurationHours": "{0} ч",
    "DurationMinutes": "{0} мин",
    "DurationUnderMinute": "<1 мин",
    "SearchWordsAppearance": "внешний вид поведение",
    "SearchWordsSystem": "системные общие основные",
    "SearchWordsLanguage": "язык интерфейс",
    "SearchWordsDataFolder": "папка данных логи конфиг настройки файлы",
    "SearchWordsAgents": "агент подписки аккаунт эталон синхронизировать название имя переименовать добавить удалить войти по умолчанию",
    "SearchWordsLaunch": "запуск старт",
    "SearchWordsFolders": "папка каталог последняя недавняя закрепить всегда",
    "SearchWordsTerminal": "терминал окно вкладка консоль",
    "SearchWordsTerminalApp": "терминал эмулятор консоль программа",
    "SearchWordsShortcuts": "горячие клавиши сочетания клавиатура",
    "AddCodexSubscription": "Добавить подписку Codex",
    "CodexAddTitle": "Добавить подписку Codex",
    "CodexAddHelp": "У неё будет своя папка Codex (CODEX_HOME) в папке данных приложения: свой вход, сессии и история. После добавления в терминале запустится codex login: войдите в браузере под другим аккаунтом ChatGPT (приватное окно сохранит основной вход; ссылка есть в терминале).",
    "CodexCopyField": "Скопировать из {0}, эталонной подписки Codex:",
    "CodexSeedConfig": "Настройки (config.toml): модель, MCP-серверы, доверенные проекты",
    "CodexSeedInstructions": "Инструкции (AGENTS.md)",
    "CodexSeedSkills": "Навыки (skills)",
    "CodexSeedPrompts": "Промпты (prompts)",
    "CodexSeedRules": "Правила команд (rules)",
    "CodexSeedNothing": "В основной папке Codex нечего копировать: Codex начнёт с настроек по умолчанию.",
    "CodexAddButton": "Добавить и войти",
    "FolderRemoveTitle": "Удалить «{0}»?",
    "FolderKeep": "Удалить, папку {0} оставить",
    "FolderDelete": "Удалить вместе с папкой (вход, история)",
    "FolderNotDeleted": "Подписка удалена, но её папку удалить не удалось: {0}",
    "AddAntigravitySubscription": "Добавить подписку Antigravity",
    "AgyAddTitle": "Добавить подписку Antigravity",
    "AgyAddHelp": "У неё будет своя папка в папке данных приложения: свой вход, разговоры и настройки. Antigravity хранит этот вход в файле в этой папке, как делает при работе по SSH: для него и запускаемых им команд задаётся SSH_CONNECTION. После добавления в терминале запустится agy: войдите в браузере под другим аккаунтом Google (приватное окно сохранит основной вход).",
    "AgyAddWarning": "Риск для аккаунта Google: условия Antigravity называют нарушением доступ через сторонние инструменты и использование нескольких аккаунтов, чтобы обойти квоты или объединить их; Google блокировал аккаунты и за то, и за другое. Ответы на форуме, а не официальные правила, разрешают вручную переключаться между отдельно оплаченными аккаунтами. Приложение запускает официальный agy со своим входом способом, который Google не документирует. Решение о добавлении за вами.",
    "AgyCopyField": "Скопировать из {0}, эталонной подписки Antigravity:",
    "AgySeedSettings": "Настройки (settings.json): доверенные папки, модель; status line прописывается в любом случае",
    "AgySeedMcp": "MCP-серверы (mcp_config.json)",
    "AgySeedNothing": "В основной папке Antigravity нечего копировать: Antigravity начнёт с настроек по умолчанию.",
    "SearchSubscriptions": "Поиск подписок",
    "SubscriptionViewMenu": "Вид",
    "ViewTiles": "Плитки",
    "ViewIcons": "Значки",
    "ViewList": "Список",
    "HideTile": "Скрыть плитку",
    "TileBackgroundMenu": "Фон",
    "TileSettingsMenu": "Настройки плиток…",
    "ShowHiddenTiles": "Показать скрытые плитки ({0})",
    "AllTilesHidden": "Все плитки скрыты. Вернуть их можно кнопкой под «+».",
    "SettingsTiles": "Плитки",
    "TileViewTitle": "Как карточка показывает подписки",
    "ViewAuto": "По их количеству",
    "ViewAutoDetail": "плитки до 4, значки до 16, дальше список",
    "TilesTitle": "Плитки подписок",
    "TilesHelp": "Скрытая плитка пропадает только из карточки: её сессии по-прежнему в списке, а меню в трее и продолжение сессий по-прежнему используют её подписку. Вернуть её можно здесь или пунктом «Показать скрытые плитки» под «+» в карточке. Фон красит плитку, её значок и её строку в списке.",
    "ColumnShown": "Показ",
    "ColumnAgent": "Агент",
    "ColumnBackground": "Фон",
    "ShowAllTiles": "Показать все",
    "TileBackgroundField": "Фон «{0}»:",
    "SearchWordsTileView": "вид раскладка плитки значки иконки список количество число",
    "SearchWordsTiles": "скрыть скрытые показать видимые цвет фон оттенок",
    "TileColorNone": "Без фона",
    "TileColorRed": "Красный",
    "TileColorOrange": "Оранжевый",
    "TileColorYellow": "Жёлтый",
    "TileColorGreen": "Зелёный",
    "TileColorTeal": "Бирюзовый",
    "TileColorBlue": "Синий",
    "TileColorPurple": "Фиолетовый",
    "TileColorPink": "Розовый",
    "TileColorGray": "Серый",
    "HistoryButton": "История",
    "SettingsHistory": "История сессий",
    "HistoryFoldersTitle": "Папки проектов",
    "HistoryFoldersHelp": "Вкладка закреплённой папки идёт в истории сразу после «Все» и остаётся на месте. Скрытая папка пропадает из истории вместе со своими сессиями; поставьте флажок, чтобы вернуть её. Правый клик по вкладке в истории закрепляет или скрывает её папку.",
    "ColumnPinned": "Закреплена",
    "ColumnFolder": "Папка",
    "AddHistoryFolder": "Добавить папку…",
    "SearchWordsHistory": "история сессии папки проекты закрепить открепить скрыть скрытые показать вкладки страницы",
    "PinTab": "Закрепить вкладку",
    "UnpinTab": "Открепить вкладку",
    "HideFolder": "Скрыть папку",
    "HistorySettingsMenu": "Настройки истории…",
    "PinSession": "Закрепить вверху «Недавних»",
    "UnpinSession": "Открепить",
    "SearchRange": "{0}–{1} из {2}",
    "PreviousPage": "Предыдущая страница",
    "NextPage": "Следующая страница",
    "TooltipContext": "Контекст",
    "TooltipModel": "Модель",
    "TooltipStarted": "Запущена",
    "TooltipLastActive": "Активна",
    "TooltipPrompts": "Промпты",
    "SettingsVersions": "Установки",
    "InstallsField": "Найдено на этом компьютере:",
    "ColumnTray": "Трей",
    "ColumnMethod": "Способ",
    "ColumnVersion": "Версия",
    "ColumnPath": "Путь",
    "OnPathMark": "PATH",
    "InstallsHelp": "Трей запускает отмеченную установку; PATH — ту, что запустит терминал.",
    "RescanTip": "Пересканировать и обновить список версий",
    "AgentNotInstalled": "Не установлен",
    "VersionTitle": "Версия",
    "SwitchField": "Переключить выбранную установку на:",
    "SwitchButton": "Переключить…",
    "SwitchCommandHelp": "Откроется терминал с командой: {0}",
    "InstallTitle": "Установка",
    "InstallField": "Установить через:",
    "InstallButton": "Установить…",
    "InstallRecommended": "{0} (рекомендуется)",
    "InstallCommandHelp": "Откроется терминал с командой: {0}",
    "NotInstalledMark": "не установлен",
    "UninstallButton": "Удалить…",
    "UninstallCommandHelp": "Удаление выбранной установки откроет терминал с командой: {0}",
    "UninstallRemovesHelp": "Удаление выбранной установки удалит: {0}",
    "UninstallSystemPackage": "Выбранная установка принадлежит системному менеджеру пакетов; удалите её через него.",
    "UninstallUnknown": "Трей не знает, как появилась выбранная установка, поэтому не может её удалить.",
    "UninstallTitle": "Удалить {0}?",
    "UninstallText": "{0} в {1} будет удалён в терминале. Настройки, входы и сессии останутся.",
    "UninstallConfirm": "Удалить",
    "NoAgentsTitle": "Агенты не установлены",
    "NoAgentsText": "Установите Claude Code, Codex или Antigravity CLI, чтобы запускать агентов отсюда.",
    "OpenInstallations": "Открыть «Установки»",
    "SwitchAgyHelp": "Откроется терминал: трей скачает сборку, проверит хэш и заменит {0}, сохранив прежний файл. Старые сборки — из winget-pkgs: официального выбора версии у Antigravity нет.",
    "SwitchSameVersion": "У выбранной установки уже эта версия.",
    "FeedLatest": "последняя {0}",
    "FeedStable": "стабильная {0}",
    "FeedChecked": "проверено {0}",
    "FeedLoading": "Загрузка списка версий…",
    "FeedError": "Не удалось загрузить список версий: {0}",
    "VersionOnDisk": "{0} (на диске)",
    "VersionInstalled": "{0} (установлена)",
    "SwitchHomebrew": "Homebrew хранит только последнюю версию cask: обновляйте через brew или установите агент другим способом, чтобы выбирать версию.",
    "SwitchSystemPackage": "Эта установка принадлежит пакетному менеджеру системы: версию выбирают в нём.",
    "SwitchUnknown": "Трей не знает, как появилась эта установка, поэтому не может сменить её версию.",
    "SwitchToolMissing": "{0} не найден.",
    "SwitchStillUpdating": "Обновления включены: после переключения агент может снова обновиться сам.",
    "UpdatesTitle": "Обновления",
    "FreezeUpdates": "Заморозить обновления",
    "FreezeClaudeHelp": "Записывает DISABLE_AUTOUPDATER=1 в {0}; переключение версий работает.",
    "FreezeCodexHelp": "Отключает проверку обновлений в config.toml каждой папки Codex ({0}) и собственное обновление демона app-server.",
    "FreezeAgyHelp": "Задаёт AGY_CLI_DISABLE_AUTO_UPDATE=true в {0} и каждому агенту, запущенному из трея.",
    "FreezeNothing": "Пока нечего замораживать: у агента нет своей папки.",
    "UpdatedByPackageManager": "{0} обновляет эту установку, только когда вы его запускаете.",
    "UpdatedByUser": "Эта установка сама не обновляется.",
    "FrozenDrift": "Заморожено на {0}, но сейчас установлена {1}.",
    "SwitchBack": "Вернуть {0}",
    "KeepVersion": "Оставить {0}",
    "CodexDaemon": "Демон app-server {0}",
    "MethodNative": "нативный установщик",
    "MethodNpm": "npm",
    "MethodBun": "bun",
    "MethodLegacyLocal": "старая локальная установка",
    "MethodHomebrew": "Homebrew",
    "MethodWinGet": "WinGet",
    "MethodSystemPackage": "системный пакет",
    "MethodStandalone": "отдельный установщик",
    "MethodScript": "скрипт установки",
    "MethodOther": "другое",
    "SearchWordsVersions": "версия версии обновление обновления апдейт откат даунгрейд закрепить заморозить заморозка установка установки npm homebrew brew winget path",
    "SettingsConfigurations": "Конфигурации",
    "ConfigurationsField": "Конфигурации:",
    "NoConfiguration": "Без конфигурации",
    "AddConfiguration": "Добавить конфигурацию",
    "RemoveConfiguration": "Удалить конфигурацию",
    "CopyConfiguration": "Копировать конфигурацию",
    "NewConfigurationName": "Конфигурация {0}",
    "ConfigNameField": "Имя:",
    "ArgumentsField": "Аргументы:",
    "AddFlag": "Добавить флаг…",
    "OtherFlag": "Другой флаг…",
    "RemoveRow": "Удалить",
    "MoveUp": "Выше",
    "MoveDown": "Ниже",
    "EnvironmentField": "Переменные окружения:",
    "AddVariable": "Добавить переменную…",
    "OtherVariable": "Другая переменная…",
    "ConfigPreview": "Запуск: {0}",
    "ConfigurationsHelp": "Радио отмечает конфигурацию агента по умолчанию: с ней запускаются подписки без своей. Значения хранятся в зашифрованных настройках. Ключ задавайте переменной: флаги видны в командной строке агента.",
    "DangerousFlag": "отключает проверки безопасности",
    "ProblemNameEmpty": "Дайте конфигурации имя.",
    "ProblemNameTaken": "У этого агента уже есть конфигурация с таким именем.",
    "ProblemFlagInvalid": "{0}: это не флаг (он начинается с - или --).",
    "ProblemFlagReserved": "{0}: это трей задаёт сам.",
    "ProblemValueMissing": "{0}: нужно значение.",
    "ProblemValueNotTaken": "{0}: значение не нужно.",
    "ProblemValueNotAChoice": "{0}: выберите одно из значений.",
    "ProblemValueUnsafe": "{0}: в значении перенос строки или символ, который терминал читает сам (\" & | < > ^ % !).",
    "ProblemVariableInvalid": "{0}: это не имя переменной.",
    "ProblemVariableReserved": "{0}: это трей задаёт сам.",
    "ProblemVariableUnsafe": "{0}: в значении перенос строки или оно слишком длинное.",
    "ConfigurationMenu": "Конфигурация",
    "EditConfigurations": "Изменить конфигурации…",
    "SearchWordsConfigurations": "конфигурация конфигурации флаг флаги аргумент аргументы опция опции переменная переменные окружение профиль",
    "FlagClaudeModel": "Модель сессии: псевдоним (fable, opus, sonnet) или полное имя модели.",
    "FlagClaudePermissionMode": "Режим разрешений, в котором начинается сессия.",
    "FlagClaudeEffort": "Уровень усилий для сессии.",
    "FlagClaudeFallbackModel": "Модели на случай перегрузки основной.",
    "FlagClaudeAgent": "Агент для сессии; заменяет настройку 'agent'.",
    "FlagClaudeAddDir": "Ещё одна папка, доступная Claude.",
    "FlagClaudeAllowedTools": "Разрешённые инструменты, например Bash(git *) Edit.",
    "FlagClaudeDisallowedTools": "Запрещённые инструменты, например Bash(rm *).",
    "FlagClaudeAppendSystemPrompt": "Текст в конец системного промпта по умолчанию.",
    "FlagClaudeMcpConfig": "MCP-серверы из JSON-файла.",
    "FlagClaudeStrictMcpConfig": "Только MCP-серверы из --mcp-config.",
    "FlagClaudeSettings": "Файл настроек поверх остальных.",
    "FlagClaudeIde": "Подключиться к IDE при запуске.",
    "FlagClaudeChrome": "Включить Claude in Chrome.",
    "FlagClaudeVerbose": "Подробный вывод.",
    "FlagClaudeDebug": "Режим отладки, можно для отдельных категорий (например hooks,mcp).",
    "FlagClaudeSafeMode": "Запуск с отключёнными настройками и расширениями.",
    "FlagClaudeAllowDangerouslySkipPermissions": "Разрешить обход проверок разрешений как опцию, не включая его.",
    "FlagClaudeDangerouslySkipPermissions": "Обход всех проверок разрешений. Только для песочниц без интернета.",
    "FlagCodexModel": "Модель агента.",
    "FlagCodexProfile": "Слой $CODEX_HOME/<имя>.config.toml поверх основного конфига.",
    "FlagCodexSandbox": "Политика песочницы для команд модели.",
    "FlagCodexAskForApproval": "Когда модель спрашивает разрешение перед командой.",
    "FlagCodexApproveForMe": "Отправлять запросы разрешений на автоматическую проверку.",
    "FlagCodexSearch": "Поиск в интернете для модели.",
    "FlagCodexAddDir": "Ещё одна папка, доступная для записи вместе с рабочей.",
    "FlagCodexConfig": "Значение конфига: key=value, разбирается как TOML.",
    "FlagCodexEnable": "Включить функцию (features.<имя>=true).",
    "FlagCodexDisable": "Выключить функцию (features.<имя>=false).",
    "FlagCodexOss": "Открытый провайдер моделей.",
    "FlagCodexLocalProvider": "Локальный провайдер для --oss.",
    "FlagCodexNoAltScreen": "Строчный режим: сохраняется прокрутка терминала.",
    "FlagCodexNoDaemon": "Без общего фонового сервера.",
    "FlagCodexDangerouslyBypassApprovalsAndSandbox": "Команды без подтверждений и песочницы. Только для изолированных снаружи машин.",
    "FlagAntigravityModel": "Модель сессии.",
    "FlagAntigravityMode": "Режим выполнения, в котором начинается сессия.",
    "FlagAntigravityEffort": "Глубина рассуждений для сессии.",
    "FlagAntigravityAgent": "Агент для сессии.",
    "FlagAntigravityAddDir": "Ещё одна папка в рабочей области.",
    "FlagAntigravityProject": "Id или имя проекта для сессии.",
    "FlagAntigravityNewProject": "Создать новый проект для сессии.",
    "FlagAntigravitySandbox": "Песочница с ограничениями терминала.",
    "FlagAntigravityRemoteControl": "Открыть удалённое подключение при запуске.",
    "FlagAntigravitySettings": "Настройки только для этой сессии: JSON или файл.",
    "FlagAntigravityLogFile": "Куда CLI пишет лог.",
    "FlagAntigravityDangerouslySkipPermissions": "Одобрять все запросы инструментов без вопросов.",
    "EnvAnthropicModel": "Модель.",
    "EnvClaudeCodeSubagentModel": "Модель субагентов по умолчанию.",
    "EnvClaudeCodeMaxOutputTokens": "Максимум выходных токенов для большинства запросов.",
    "EnvMaxThinkingTokens": "Бюджет токенов на расширенное мышление.",
    "EnvMaxMcpOutputTokens": "Максимум токенов в ответе MCP-инструмента (25000).",
    "EnvBashDefaultTimeoutMs": "Тайм-аут команды оболочки по умолчанию, мс (120000).",
    "EnvBashMaxTimeoutMs": "Наибольший тайм-аут команды оболочки, мс (600000).",
    "EnvMcpTimeout": "Тайм-аут запуска MCP-сервера, мс (30000).",
    "EnvDisableTelemetry": "Любое значение отключает телеметрию.",
    "EnvHttpsProxy": "HTTPS-прокси для сетевых подключений.",
    "ColumnArguments": "Аргументы",
    "FlagClaudeRemoteControl": "Сессия с включённым Remote Control, можно задать имя.",
    "FlagClaudeRemoteControlSessionNamePrefix": "Префикс имён сессий Remote Control (по умолчанию имя компьютера).",
    "FlagClaudeName": "Имя сессии (в поле ввода, списке /resume и заголовке терминала).",
    "FlagClaudeWorktree": "Создать для сессии git worktree, можно задать имя.",
    "AgentDefaultChoice": "Как у агента ({0})",
    "NewConfiguration": "Новая конфигурация…",
    "EmptyConfiguration": "Пустая конфигурация",
    "SubscriptionsConfigHelp": "Подписка может запускаться со своей конфигурацией, иначе берётся конфигурация агента. Её же меняют правый клик по тайлу и стрелка рядом с «Новый агент».",
    "TrayVariablesField": "Задаёт трей:",
    "SessionOnlyTag": "только на время сессии, потом удаляется",
    "AgentsRightsField": "Права агентов",
    "AgentsSudo": "Агенты могут использовать sudo без пароля",
    "AgentsSudoHelp": "Пакеты из репозиториев сервера агенты ставят в любом случае, через помощника трея, после вашего разрешения в их терминале. С этой галочкой они так же могут выполнить что угодно от root: для сервера, который служит только агентам.",
    "CancelLaunch": "Отменить запуск",
    "ColumnLastUsed": "Использовалась",
    "CopyError": "Скопировать ошибку",
    "CopyOutput": "Скопировать вывод",
    "LaunchFoldersHelp": "Папки, которые предлагает «New agent in»: папка по умолчанию, последняя и недавние. Снимите галочку, чтобы убрать папку из списка (то же делает значок в меню стрелки); папка по умолчанию остаётся всегда.",
    "LaunchFoldersTitle": "Папки в New agent in",
    "NoFolderMatches": "Ни одна папка не подходит",
    "SearchFolders": "Поиск папок",
    "TelemetryField": "Что отключать:",
    "TelemetryHelp": "Отмечено: трей отключает это при каждом запуске агента на этом компьютере. Всё отмечено, пока вы не снимете галочку; агенты на сервере всегда запускаются с отключённой телеметрией. Настройки самого агента и ваше окружение не меняются.",
    "TelemetryAntigravityNote": "Antigravity CLI хранит этот выбор в аккаунте, и трей не может передать его при запуске: откройте /config в CLI и выключите Enable Telemetry.",
    "TelemetryClaudeTelemetry": "Телеметрия использования, вместе с загрузкой feature flags и опросом «How is Claude doing?»",
    "TelemetryClaudeErrorReports": "Отчёты об ошибках",
    "TelemetryCodexAnalytics": "Аналитика (экспорт метрик, настроенный вами в otel, остаётся)",
    "TrayVariablesHelp": "Трей задаёт их процессу агента только на эту сессию: они нигде не сохраняются и исчезают, когда сессия закончится. Конфигурация задать их не может.",
    "TrayVariableWhenOtherSubscription": "для подписок, кроме основной",
    "TrayVariableWhenAlways": "при каждом запуске из трея",
    "TrayVariableWhenFrozen": "пока обновления заморожены (Установки)",
    "TrayVariableAgentsToolkitAccount": "Сообщает строке статуса, на какой подписке идёт сессия.",
    "TrayVariableCodexHome": "Своя папка Codex у подписки: вход, сессии и конфиг.",
    "TrayVariableSshConnection": "agy хранит вход в файле своей папки, а не в системном хранилище, только в SSH-сессии; эта метка делает сессию такой, и у подписки, кроме основной, остаётся свой вход. agy и запущенные им команды видят SSH-сессию.",
    "TrayVariableAgyCliDisableAutoUpdate": "Не даёт Antigravity CLI обновляться самому.",
    "ConfigurationTip": "Конфигурация: {0}",
    "AgentDefaultNone": "Как у агента (нет)",
    "SettingsMethod": "Способ запуска",
    "MethodHelp": "Новые агенты и продолжения сессий всех подписок запускаются отмеченным здесь способом, если у подписки нет своего: выберите её выше. IDE запускает агента в своём терминале через плагин Agents Toolkit.",
    "MethodSystemTag": "системный",
    "MethodPluginMissing": "Плагин не установлен",
    "MethodPluginOutdated": "Плагин старее этой версии трея",
    "MethodPluginInstalled": "Плагин установлен",
    "InstallPlugin": "Установить плагин",
    "UpdatePlugin": "Обновить плагин",
    "InstallingPlugin": "Установка…",
    "PluginRestartNote": "Перезапустите {0}, чтобы загрузить плагин.",
    "RestartNeeded": "Нужен перезапуск",
    "PluginInstallFailed": "Плагин не установлен: {0}",
    "MethodSaveBlocked": "Установите плагин для {0}, чтобы сохранить, или выберите другой способ.",
    "MethodSubscriptionsHelp": "Агенты этой подписки запускаются отмеченным здесь способом; «По умолчанию» берёт способ из «Все подписки».",
    "StopActionField": "Когда Stop останавливает агента:",
    "StopCloseTab": "Закрыть его вкладку",
    "StopCloseWindow": "Закрыть окно целиком",
    "StopActionHelp": "Окно целиком — это окно IDE: его закрывает плагин, вместе со всеми агентами и открытыми в нём файлами (нужен плагин 1.2.0 или новее). Терминалы дают каждому агенту своё окно, и оно закрывается в любом случае.",
    "AgentSessionsField": "Что можно агенту с этим токеном:",
    "AgentsOpenSessions": "Открывать сессии других агентов; промпт прочтёте и отправите вы",
    "AgentsRunHeadless": "Запускать агентов без терминала; промпт уходит сразу",
    "TokenSkill": "Добавить агентам скилл о том, когда и как этим пользоваться",
    "AgentSessionsHelp": "Работа, начатая без вас, тратит лимит подписки и может всё, что разрешают собственные настройки агента и его конфигурация запуска. За открытой сессией можно следить в терминале и остановить её там. Скилл (agents-toolkit) приложение само обновляет и убирает вместе с токеном.",
    "TokensField": "Токены:",
    "ColumnTokenRights": "Разрешает",
    "ColumnTokenSubscriptions": "Подписки",
    "AddToken": "Новый токен",
    "RemoveToken": "Удалить токен",
    "EditToken": "Изменить токен",
    "CopyToken": "Копировать токен",
    "CopyTokenEntry": "Копировать JSON",
    "CopyTokenEntryHelp": "Копировать сервер с этим токеном как JSON, для настроек MCP другой программы",
    "TokenCopied": "Скопировано",
    "TokenNotCopied": "Не скопировано",
    "NoTokens": "Токенов нет: агенты не могут открывать и запускать других.",
    "TokensHelp": "У подписки один токен или ни одного. Удалённый токен перестаёт работать сразу, в открытых сессиях тоже. Новый можно скопировать после «Применить».",
    "TokenAllowsOpen": "открывать",
    "TokenAllowsSend": "открывать и отправлять",
    "TokenAllowsHeadless": "запускать без терминала",
    "TokenNoSubscriptions": "нет",
    "NewTokenTitle": "Новый токен",
    "NewTokenName": "Токен {0}",
    "EditTokenTitle": "Токен «{0}»",
    "AgentsSendPrompts": "и отправлять промпт без вас, в открытом терминале",
    "TokenSubscriptionsField": "Подписки, у которых он есть:",
    "TokenTakenFrom": "сейчас у неё токен «{0}»",
    "TokenNameTaken": "Токен с таким названием уже есть.",
    "TokenNothingAllowed": "Разрешите хотя бы что-то одно.",
    "AccessSessionsDetail": "Только на этом сервере и не больше, чем разрешают ваши MCP-токены",
    "MethodDefaultChoice": "По умолчанию ({0})",
    "MethodSearching": "Поиск терминалов и IDE…",
    "MethodScopeField": "Подписка:",
    "MethodScopeAll": "Все подписки",
    "MethodsField": "Способы запуска:",
    "MethodColumnChosen": "Выбран",
    "ColumnPlugin": "Плагин",
    "MethodPluginNeeded": "{0} (нужен плагин)",
    "LaunchMethodMenu": "Запускать в",
    "EditLaunchMethods": "Изменить способы запуска…",
    "LaunchMethodTip": "Запуск в: {0}",
    "ConsoleAppName": "Окно консоли",
    "LinuxTerminalAppName": "Терминал ({0})",
    "AppMissingText": "{0} больше нет на этом компьютере. Выберите другой способ запуска в Настройки › Запуск › Способ запуска.",
    "HelperMissingText": "В {0} ещё нет плагина Agents Toolkit. Установите его в Настройки › Запуск › Способ запуска.",
    "HelperSilentText": "{0} открыл папку, но не запустил агента. Если плагин только что установлен, перезапустите {0}; также проверьте, что плагин включён.",
    "OpenMethodSettings": "Открыть настройки",
    "SearchWordsMethod": "способ запуска терминал среда разработки иде плагин консоль",
    "ClaudeAddTitle": "Добавить подписку Claude",
    "ClaudeAddHelp": "У неё будет своя папка Claude Code (CLAUDE_CONFIG_DIR) в папке данных приложения: свой полноценный вход (работает Remote Control), настройки, сессии и история. После добавления в терминале запустится claude auth login: войдите в браузере под другим аккаунтом Claude (приватное окно сохранит основной вход; ссылка есть в терминале).",
    "ClaudeCopyField": "Скопировать из {0}, эталонной подписки Claude:",
    "ClaudeSeedSettings": "Настройки (settings.json): разрешения, хуки, модель",
    "ClaudeSeedInstructions": "Инструкции (CLAUDE.md)",
    "ClaudeSeedRules": "Правила (rules)",
    "ClaudeSeedSkills": "Навыки (skills, кроме синхронизированных с claude.ai)",
    "ClaudeSeedAgents": "Субагенты (agents)",
    "ClaudeSeedCommands": "Команды (commands)",
    "ClaudeSeedOutputStyles": "Стили вывода (output-styles)",
    "ClaudeSeedMcp": "MCP-серверы (mcpServers из .claude.json)",
    "ClaudeSeedNothing": "В эталонной подписке нечего копировать: Claude Code начнёт с настроек по умолчанию.",
    "MasterBadge": "эталон",
    "MakeMaster": "Сделать эталоном",
    "TakeFromMaster": "Взять из эталона",
    "GiveToMaster": "Отдать в эталон",
    "SyncTitleFrom": "Из {0} (эталон) в {1}",
    "SyncTitleTo": "Из {0} в {1} (эталон)",
    "SyncHelp": "{0} станет копией {1} по отмеченным пунктам: чего нет в {1}, будет удалено из {0}. Заменяемые и удаляемые файлы сначала копируются в резервную папку. Сессии, память и вход не меняются.",
    "SyncItemsField": "Пункты:",
    "SyncChangesField": "Изменения:",
    "SyncNothing": "Менять нечего.",
    "SyncApply": "Синхронизировать",
    "SyncAdded": "добавится",
    "SyncReplaced": "заменится",
    "SyncRemoved": "удалится",
    "SyncDone": "Готово: изменений {0}. Резервная копия: {1}",
    "SyncDoneNoBackup": "Готово: изменений {0}.",
    "TrayVariableClaudeConfigDir": "Своя папка Claude Code у подписки: вход, настройки и сессии.",
    "BrowserProfileField": "Профиль браузера:",
    "BrowserProfileNone": "Нет",
    "OpenBrowser": "Открыть браузер",
    "NewBrowserProfile": "Новый профиль",
    "BrowserProfileHelpClaude": "Claude in Chrome подключается к сессии того аккаунта, в который вошло расширение: войдите в расширение в этом профиле аккаунтом этой подписки. Тогда Claude Code запускается с инструментами браузера (CLAUDE_CODE_ENABLE_CFC).",
    "BrowserProfileHelpCodex": "Трей только открывает этот профиль. Codex работает в том профиле, где активно его расширение Chrome.",
    "BrowserProfileHelpAntigravity": "Трей только открывает этот профиль. /browser в Antigravity работает в том Chrome, где разрешена удалённая отладка.",
    "NoBrowsers": "Chrome и Edge на этом компьютере не найдены.",
    "BrowserProfileMissing": "не найден",
    "BrowserStepIntro": "Выберите профиль браузера для {0} или закройте окно, чтобы пропустить шаг (позже он есть в Настройки › Подписки).",
    "BrowserStepDone": "Готово",
    "TrayVariableClaudeCodeEnableCfc": "Claude in Chrome включён: расширение в профиле браузера подписки подключается к этой сессии.",
    "TrayVariableWhenBrowserProfile": "для подписки с профилем браузера",
]
