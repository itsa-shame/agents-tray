namespace AgentsToolkit.Protocol;

/// <summary>
///     The protocol between the backend and its clients: JSON-RPC 2.0, one message per line, named parameters in
///     camelCase (the names of the API's parameters), the models as <see cref="Json.ProtocolJson" /> writes them. A
///     client says <see cref="Hello" /> first; a backend of another <see cref="Version" /> is told to
///     <see cref="Exit" /> and started again. The methods follow the API: <c>area.method</c>, the method's name without
///     <c>Async</c>, in camelCase.
/// </summary>
public static class BackendProtocol
{
    /// <summary>Raised on any change of a method's name, parameters or result.</summary>
    /// <remarks>4: subscriptions named by machine and id in the settings and the scans (docs/protocol/README.md).</remarks>
    public const int Version = 5;

    /// <summary>The folder (in the data folder) of the backend's lock and channel.</summary>
    public const string InstanceFolder = "backend";

    /// <summary>The channel's socket file on macOS and Linux.</summary>
    public const string SocketName = "backend.sock";

    // The connection.
    public const string Hello = "hello";
    public const string Exit = "backend.exit";

    // Notifications from the backend.
    public const string StateChanged = "state.changed";
    public const string ScriptFailed = "launch.scriptFailed";
    public const string HelperSilent = "launch.helperSilent";
    public const string LaunchSettled = "launch.settled";
    public const string PromptNotTyped = "launch.promptNotTyped";
    public const string MachinesProgress = "machines.progress";
    public const string MachinesChanged = "machines.changed";
    public const string FoldersChanged = "folders.changed";
    public const string MemoryChanged = "memory.changed";
    public const string ToolkitChanged = "toolkit.changed";

    // IMachinesApi.
    public const string MachinesList = "machines.list";
    public const string MachinesHostKey = "machines.hostKey";
    public const string MachinesTrustHostKey = "machines.trustHostKey";
    public const string MachinesPublicKeys = "machines.publicKeys";
    public const string MachinesCreateKey = "machines.createKey";
    public const string MachinesProbe = "machines.probe";
    public const string MachinesSetUp = "machines.setUp";
    public const string MachinesUpdate = "machines.update";
    public const string MachinesClean = "machines.clean";
    public const string MachinesRemove = "machines.remove";
    public const string MachinesRename = "machines.rename";
    public const string MachinesCancel = "machines.cancel";
    public const string MachinesEndSession = "machines.endSession";

    // ISessionsApi.
    public const string SessionsScan = "sessions.scan";
    public const string SessionsHistory = "sessions.history";
    public const string SessionsRecentFolders = "sessions.recentFolders";
    public const string SessionsFocus = "sessions.focus";
    public const string SessionsStop = "sessions.stop";
    public const string SessionsAttach = "sessions.attach";

    // ISubscriptionsApi.
    public const string SubscriptionsRename = "subscriptions.rename";
    public const string SubscriptionsSetDefault = "subscriptions.setDefault";
    public const string SubscriptionsRemove = "subscriptions.remove";
    public const string SubscriptionsDeleteFolder = "subscriptions.deleteFolder";
    public const string SubscriptionsSeedChoices = "subscriptions.seedChoices";
    public const string SubscriptionsAddWithFolder = "subscriptions.addWithFolder";
    public const string SubscriptionsSetMaster = "subscriptions.setMaster";
    public const string SubscriptionsSetSharedMemory = "subscriptions.setSharedMemory";
    public const string SubscriptionsSetSharedToolkit = "subscriptions.setSharedToolkit";
    public const string SubscriptionsSyncPreview = "subscriptions.syncPreview";
    public const string SubscriptionsSync = "subscriptions.sync";

    // ISettingsApi.
    public const string SettingsApply = "settings.apply";
    public const string SettingsSetLanguage = "settings.setLanguage";
    public const string SettingsSetTerminal = "settings.setTerminal";
    public const string SettingsSetHotkey = "settings.setHotkey";
    public const string SettingsSetTileLook = "settings.setTileLook";
    public const string SettingsShowAllTiles = "settings.showAllTiles";
    public const string SettingsSetSubscriptionView = "settings.setSubscriptionView";
    public const string SettingsPinFolder = "settings.pinFolder";
    public const string SettingsSetDefaultAgent = "settings.setDefaultAgent";
    public const string SettingsSetHistoryFolders = "settings.setHistoryFolders";
    public const string SettingsSetHiddenFolders = "settings.setHiddenFolders";
    public const string SettingsTogglePinnedSession = "settings.togglePinnedSession";
    public const string SettingsSetSubscriptionConfig = "settings.setSubscriptionConfig";
    public const string SettingsSetVersionPref = "settings.setVersionPref";
    public const string SettingsSetSubscriptionLaunch = "settings.setSubscriptionLaunch";
    public const string SettingsAgentToken = "settings.agentToken";

    // IInstallationsApi.
    public const string InstallationsSnapshot = "installations.snapshot";
    public const string InstallationsScan = "installations.scan";
    public const string InstallationsCachedFeed = "installations.cachedFeed";
    public const string InstallationsFeed = "installations.feed";
    public const string InstallationsInstallMethods = "installations.installMethods";
    public const string InstallationsPlanInstall = "installations.planInstall";
    public const string InstallationsPlanSwitch = "installations.planSwitch";
    public const string InstallationsPlanUninstall = "installations.planUninstall";
    public const string InstallationsSetFreeze = "installations.setFreeze";

    // ILaunchApi.
    public const string LaunchLaunch = "launch.launch";
    public const string LaunchOpenSession = "launch.openSession";
    public const string LaunchRunHeadless = "launch.runHeadless";
    public const string LaunchHeadlessRun = "launch.headlessRun";
    public const string LaunchStopHeadless = "launch.stopHeadless";
    public const string LaunchInstall = "launch.install";
    public const string LaunchSwitch = "launch.switch";
    public const string LaunchUninstall = "launch.uninstall";
    public const string LaunchOpenFolder = "launch.openFolder";
    public const string LaunchOpenDataFolder = "launch.openDataFolder";
    public const string LaunchAutomaticTerminal = "launch.automaticTerminal";
    public const string LaunchApps = "launch.apps";
    public const string LaunchInstallHelper = "launch.installHelper";
    public const string LaunchCancel = "launch.cancel";

    // The browsers on this computer and their profiles (docs/chrome-profiles/PLAN.md).
    public const string BrowsersList = "browsers.list";
    public const string BrowsersOpen = "browsers.open";
    public const string BrowsersCreate = "browsers.create";

    // Folder mappings (docs/remote-agents/PLAN.md, Folders); a server's copies are the machine protocol's.
    public const string FoldersList = "folders.list";
    public const string FoldersMap = "folders.map";
    public const string FoldersUnmap = "folders.unmap";
    public const string FoldersSetIgnores = "folders.setIgnores";
    public const string FoldersResolve = "folders.resolve";
    public const string FoldersExchange = "folders.exchange";
    public const string FoldersMutagen = "folders.mutagen";

    // The shared memory's store on this computer (docs/shared-memory/PLAN.md).
    public const string MemoryInfo = "memory.info";
    public const string MemorySetEnabled = "memory.setEnabled";
    public const string MemoryImportPreview = "memory.importPreview";
    public const string MemoryImport = "memory.import";
    public const string MemoryClear = "memory.clear";

    // The shared memory's browser (docs/memory-browser/PLAN.md).
    public const string MemoryPages = "memory.pages";
    public const string MemoryPage = "memory.page";
    public const string MemoryPageDiff = "memory.pageDiff";
    public const string MemorySavePage = "memory.savePage";

    // The shared toolkit (docs/shared-toolkit/PLAN.md).
    public const string ToolkitInfo = "toolkit.info";
    public const string ToolkitMergePreview = "toolkit.mergePreview";
    public const string ToolkitEnable = "toolkit.enable";
    public const string ToolkitDisable = "toolkit.disable";
    public const string ToolkitResolve = "toolkit.resolve";

    // The shared toolkit's history (docs/toolkit-history/PLAN.md).
    public const string ToolkitHistory = "toolkit.history";
    public const string ToolkitChange = "toolkit.change";
    public const string ToolkitRestore = "toolkit.restore";
    public const string ToolkitUndo = "toolkit.undo";
    public const string ToolkitClearHistory = "toolkit.clearHistory";

    /// <summary>
    ///     The CLI's question before <c>run</c>: <c>{agent, account, config}</c>, answered with what that launch reads
    ///     (the same JSON the CLI checked before), or null when the backend's state is not the saved one.
    /// </summary>
    public const string LaunchSettings = "launch.settings";

    /// <summary>
    ///     The CLI's question as <c>ssh</c>'s askpass helper while a server is set up (docs/protocol/relay.md):
    ///     <c>{reference, prompt}</c>, answered with the password the backend holds in memory for that reference, or
    ///     refused (<see cref="BackendErrorCode.InvalidArgument" />) when it holds none.
    /// </summary>
    public const string AskpassPassword = "askpass.password";
}
