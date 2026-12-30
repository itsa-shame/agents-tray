import AgentsToolkitProtocol

/// What the card, its menus and the tray menu ask the app to do: the app talks to the backend, the OS and its windows.
@MainActor
public protocol CardActions: AnyObject {
    // Terminals and folders.
    func newAgent(_ tile: AccountRow, folder: String?)
    /// Gives up launches the card waits on: a server's call by its call id, a launch not opened yet by its id.
    func cancelLaunches(_ ids: [String])
    /// The tray menu's "New agent": the agent on its default subscription.
    func newAgent(folder: String?, agent: AgentKind)
    /// "Choose folder…": a folder picked, then New agent there (the tile's agent, else the default one).
    func chooseFolderAndStart(_ tile: AccountRow?)
    func resume(_ recent: RecentRow)
    func focus(_ session: SessionRow)
    func stop(_ session: SessionRow)
    func openFolder(_ path: String)
    func openDataFolder()
    /// Signs the main Codex or Antigravity subscription of a machine in, in a terminal (a server's through ssh there).
    func signIn(_ agent: AgentKind, machineId: String?)

    // Settings changed from the card.
    func setSubscriptionView(_ view: TileMode)
    func pinFolder(_ folder: String?)
    func choosePinnedFolder()
    func togglePinned(_ recent: RecentRow)
    /// A tile's look: saved here by the subscription's machine and id (also a server's).
    func setTileLook(_ tile: AccountRow, _ look: TileLook)
    func showAllTiles()
    /// A tile's configuration: among its machine's configurations (a server's saved there).
    func setTileConfig(machineId: String?, agent: AgentKind, accountId: String, choice: String?)
    /// A tile's "Launch in": its own launch method (an app's code), or nil to follow the default; saved at once.
    func setTileLaunch(machineId: String?, agent: AgentKind, accountId: String, appId: String?)
    func setLanguage(_ language: Language)
    func setHistoryFolders(_ folders: HistoryFolders)
    /// The card's folder menu: a folder left out of "New agent in" (saved at once).
    func setHiddenFolders(_ folders: [String])

    // This computer's browsers (docs/chrome-profiles/PLAN.md).
    /// The browsers found here; none when the backend cannot say.
    func listBrowsers() async -> BrowserInventory
    /// The browser started on a profile; a failure is told.
    func openBrowser(_ profile: BrowserProfile)
    /// A new profile for a subscription of this computer, made by the browser; nil when it could not (told).
    func createBrowserProfile(browser: BrowserKind, agent: AgentKind, accountId: String) async -> BrowserProfile?
    /// The profile of a subscription of this computer, saved with the other subscriptions' profiles.
    func setBrowserProfile(accountId: String, profile: BrowserProfile)

    // Questions (the test engine answers them while it drives).
    func alert(_ title: String, _ message: String) async
    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool
    /// The chosen button's text; nil when cancelled.
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String?
    func pickFolder(_ title: String) async -> String?

    // Windows and menus.
    func openSettings(_ page: SettingsPage?)
    /// Settings › Launch › Method on a subscription (a tile's "Edit launch methods…").
    func openMethods(agent: AgentKind, accountId: String)
    /// The Add subscription window for the agent (the card's "+", the tray menu).
    func openAddSubscription(_ agent: AgentKind)
    func openHistory()
    /// Settings › Machines on a server (its mark on a tile or a session).
    func showMachine(_ machineId: String)
    /// Settings › Machines on one of a server's folders (a session's Resolve).
    func showFolder(machineId: String, localFolder: String)
    func showMenu(_ entries: [MenuEntry], window: String)
    func exit()
}
