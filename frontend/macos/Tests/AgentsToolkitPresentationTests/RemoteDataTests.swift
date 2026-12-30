import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A server's data in the answers (protocol 4): subscriptions named by machine and id, two machines with `main`, what a
/// server's tile and session show and send back.
struct SubscriptionKeyTests {
    @Test func thisComputerKeepsItsIdAServerPutsItsIdFirst() {
        #expect(SubscriptionKeys.of(nil, "main") == "main")
        #expect(SubscriptionKeys.of(MachineIds.local, "main") == "main")
        #expect(SubscriptionKeys.of("build-server", "main") == "build-server/main")
        #expect(SubscriptionKeys.split("work")?.machineId == nil)
        #expect(SubscriptionKeys.split("work")?.accountId == "work")
        #expect(SubscriptionKeys.split("build-server/main")?.machineId == "build-server")
        #expect(SubscriptionKeys.split("build-server/main")?.accountId == "main")
        #expect(SubscriptionKeys.split("a/b/c") == nil)
        #expect(SubscriptionKeys.split("/main") == nil)
        #expect(SubscriptionKeys.sameMachine(nil, MachineIds.local))
        #expect(!SubscriptionKeys.sameMachine(nil, "build-server"))
    }

    @Test func twoMachinesWithMainAreTwoSubscriptions() {
        let accounts = RemoteSamples.accounts(defaultClaude: "build-server/main")

        #expect(accounts.find("main")?.isLocal == true)
        #expect(accounts.find(machineId: "build-server", id: "main")?.machineId == "build-server")
        #expect(accounts.findKey("build-server/main")?.key == "build-server/main")
        #expect(accounts.mainOf(.claude)?.isLocal == true)
        #expect(accounts.defaultFor(.claude)?.key == "build-server/main")
        #expect(accounts.of(.claude).map(\.key) == ["main", "build-server/main"])
    }

    @Test func aDefaultOfAServerNotListedIsThisComputersMain() {
        let accounts = RemoteSamples.accounts(defaultClaude: "other-server/main")

        #expect(accounts.defaultFor(.claude)?.key == "main")
    }

    @Test func pinsAreTheirMachines() {
        let pins = [PinnedSession(id: "s1", agent: .codex, title: "Port", cwd: "/p", lastActivity: RemoteSamples.now,
                                  machineId: "build-server")]
        let recent = [RecentSession(sessionId: "s1", title: "Local", cwd: "/p", lastActivity: RemoteSamples.now,
                                    agent: .codex, promptText: "")]

        #expect(pins.contains(machineId: "build-server", id: "s1"))
        #expect(!pins.contains(id: "s1"))
        let list = RecentList.compose(recent, pins: pins, runningIds: [], count: 5)
        #expect(list.map(\.session.machineId) == ["build-server", nil])
        #expect(list.map(\.pinned) == [true, false])
    }
}

struct ServerTileTests {
    @Test func eachMachinesTilesComeFromItsOwnScanPartUsageAndConfigurations() {
        let rows = CardTiles.rows(RemoteSamples.snapshot(), state: RemoteSamples.state(), texts: .english,
                                  showAgent: false)
        let keys = rows.map(\.key)

        #expect(keys == ["main", "build-server/main"])
        #expect(Set(keys).count == rows.count)
        let local = rows[0]
        let server = rows[1]
        #expect(local.planName == "Max 5x")
        #expect(server.planName == "Pro")
        #expect(local.limits.first?.percent == 34)
        #expect(server.limits.first?.percent == 12)
        #expect(server.configName == "Fast")
        #expect(local.configName.isEmpty)
        #expect(server.isDefault)
        #expect(!local.isDefault)
        #expect(server.newAgentRequest(folder: "/home/user").machineId == "build-server")
    }

    @Test func aServerWithoutTheAgentInItsPartShowsNoTile() {
        let snapshot = RemoteSamples.snapshot(serverInstalled: [.codex])

        let rows = CardTiles.rows(snapshot, state: RemoteSamples.state(), texts: .english, showAgent: false)

        #expect(rows.map(\.key) == ["main"])
    }

    @Test func aServersAgentCountsAsAnAgentWithoutOneHere() {
        let server = ServerScan(machineId: "build-server", readAt: RemoteSamples.now, installed: [.codex])
        let none = SessionsSnapshot(detailed: false, now: RemoteSamples.now)

        #expect(SessionsSnapshot(detailed: false, now: RemoteSamples.now, servers: [server]).anyAgent)
        #expect(!none.anyAgent)
        #expect(!SessionsSnapshot(detailed: false, now: RemoteSamples.now,
                                  servers: [ServerScan(machineId: "build-server", readAt: RemoteSamples.now)]).anyAgent)
    }

    @Test func aServersSessionNamesItsSubscriptionByItsMachineAndOffersOnlyStop() {
        let accounts = RemoteSamples.state().accounts
        let session = ActiveSession(pid: 41, sessionId: "s1", title: "Remote", status: .busy, cwd: "/home/agents-toolkit/p",
                                    accountId: "main", startedAt: RemoteSamples.now, agent: .claude,
                                    machineId: "build-server")

        let row = CardRows.session(session, texts: .english, accounts: accounts, showAgent: false)

        #expect(!row.isLocal)
        #expect(row.stop.machineId == "build-server")
        #expect(row.id.hasPrefix("build-server/"))
        #expect(row.details.hasSuffix("Box"))
    }

    @MainActor
    @Test func aServerTilesMenusSendItsMachineAndKeepTheLocalChoiceByKey() {
        let actions = RecordingActions()
        let state = RemoteSamples.state()
        let row = CardTiles.rows(RemoteSamples.snapshot(), state: state, texts: .english, showAgent: false)[1]
        let configs = state.launchConfigs(on: row.machineId, agent: row.agent)

        let menu = CardMenus.tileConfig(configs, agent: row.agent, machineId: row.machineId, accountId: row.id,
                                        texts: .english, actions: actions)
        command(in: menu) { $0.text == "Fast" }?.run()
        let tile = CardMenus.tile(row, look: TileLook(), configs: configs, texts: .english, actions: actions)
        command(in: tile) { $0.id == "hide-tile" }?.run()

        #expect(actions.configs == ["build-server|main|fast"])
        #expect(actions.looks == ["build-server|main|hidden"])

        let apps = LaunchAppsSnapshot(apps: [LaunchApp(id: "foot", kind: .terminal, name: "foot", path: "/usr/bin/foot")],
                                      systemId: LaunchAppIds.macTerminal)
        let methods = LaunchMethods.none.withSubscription(.claude, row.key, "foot")
        let launch = CardMenus.tileLaunch(apps, methods: methods, agent: .claude, machineId: row.machineId,
                                          accountId: row.id, texts: .english, actions: actions)
        #expect(command(in: launch) { $0.id == "launch:foot" }?.isChecked == true)
        #expect(command(in: launch) { $0.id == "launch-default" }?.isChecked == false)
        command(in: launch) { $0.id == "launch-default" }?.run()
        #expect(actions.launches == ["build-server|main|default"])
        #expect(methods.choiceOf(.claude, "main") == nil)
    }

    private func command(in menu: [MenuEntry], where match: (MenuCommand) -> Bool) -> MenuCommand? {
        for entry in menu {
            if case .command(let command) = entry, match(command) { return command }
        }
        return nil
    }
}

/// The card's actions, recording what the menus ask with which machine.
@MainActor
final class RecordingActions: CardActions {
    var configs: [String] = []
    var looks: [String] = []
    var launches: [String] = []
    var focused = 0
    /// The sign-ins asked: "<machine or local>|<agent>".
    var signIns: [String] = []
    /// The agents the Add subscription window was asked for.
    var addWindows: [AgentKind] = []
    /// The launches given up (the card's cancel).
    var cancelled: [String] = []
    /// The hidden folders saved, each time.
    var hiddenFolders: [[String]] = []
    /// The browsers listed: Chrome with its default profile and a Work one where Claude in Chrome is.
    var browsers = BrowserInventory(browsers: [
        InstalledBrowser(browser: .chrome, profiles: [
            BrowserProfileInfo(folder: "Default", name: "Personal", hasClaudeExtension: false),
            BrowserProfileInfo(folder: "Profile 2", name: "Work", hasClaudeExtension: true)
        ])
    ])
    /// The profiles opened, and the ones made ("<browser>|<agent>|<subscription>").
    var openedBrowsers: [BrowserProfile] = []
    var createdProfiles: [String] = []
    /// The profiles saved for a subscription just added ("<subscription>|<browser>/<folder>").
    var savedProfiles: [String] = []

    func setTileLook(_ tile: AccountRow, _ look: TileLook) {
        looks.append("\(tile.machineId ?? "local")|\(tile.id)|\(look.hidden ? "hidden" : "shown")")
    }

    func setTileConfig(machineId: String?, agent: AgentKind, accountId: String, choice: String?) {
        configs.append("\(machineId ?? "local")|\(accountId)|\(choice ?? "default")")
    }

    func setTileLaunch(machineId: String?, agent: AgentKind, accountId: String, appId: String?) {
        launches.append("\(machineId ?? "local")|\(accountId)|\(appId ?? "default")")
    }

    func newAgent(_ tile: AccountRow, folder: String?) {}
    func cancelLaunches(_ ids: [String]) { cancelled.append(contentsOf: ids) }
    func setHiddenFolders(_ folders: [String]) { hiddenFolders.append(folders) }
    func newAgent(folder: String?, agent: AgentKind) {}
    func chooseFolderAndStart(_ tile: AccountRow?) {}
    func resume(_ recent: RecentRow) {}
    func focus(_ session: SessionRow) { focused += 1 }
    func stop(_ session: SessionRow) {}
    func openFolder(_ path: String) {}
    func openDataFolder() {}
    func signIn(_ agent: AgentKind, machineId: String?) { signIns.append("\(machineId ?? "local")|\(agent.rawValue)") }
    func setSubscriptionView(_ view: TileMode) {}
    func pinFolder(_ folder: String?) {}
    func choosePinnedFolder() {}
    func togglePinned(_ recent: RecentRow) {}
    func showAllTiles() {}
    func setLanguage(_ language: Language) {}
    func setHistoryFolders(_ folders: HistoryFolders) {}
    func listBrowsers() async -> BrowserInventory { browsers }
    func openBrowser(_ profile: BrowserProfile) { openedBrowsers.append(profile) }
    func createBrowserProfile(browser: BrowserKind, agent: AgentKind, accountId: String) async -> BrowserProfile? {
        createdProfiles.append("\(browser.rawValue)|\(agent.rawValue)|\(accountId)")
        return BrowserProfile(browser: browser, folder: "AgentsToolkit-\(accountId)")
    }
    func setBrowserProfile(accountId: String, profile: BrowserProfile) {
        savedProfiles.append("\(accountId)|\(BrowserProfilePage.keyOf(profile))")
    }
    func alert(_ title: String, _ message: String) async {}
    func confirm(_ title: String, _ message: String, accept: String, cancel: String) async -> Bool { false }
    func choose(_ title: String, _ message: String, buttons: [String], cancel: String) async -> String? { nil }
    func pickFolder(_ title: String) async -> String? { nil }
    func openSettings(_ page: SettingsPage?) {}
    func openMethods(agent: AgentKind, accountId: String) {}
    func openAddSubscription(_ agent: AgentKind) { addWindows.append(agent) }
    func openHistory() {}
    func showMachine(_ machineId: String) {}
    func showFolder(machineId: String, localFolder: String) {}
    func showMenu(_ entries: [MenuEntry], window: String) {}
    func exit() {}
}

/// A server `build-server` with its own `main`, beside this computer's.
enum RemoteSamples {
    static let now = Date(timeIntervalSince1970: 1_794_917_000)

    static func accounts(defaultClaude: String) -> AccountsState {
        AccountsState(accounts: [
            Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude),
            Account(id: "main", name: "Box", isMain: true, createdAt: now, agent: .claude, machineId: "build-server")
        ], defaultAccountId: defaultClaude, defaultCodexAccountId: "codex", defaultAntigravityAccountId: "antigravity")
    }

    static func state() -> PublishedState {
        let config = AppConfig(language: .en, home: "/home/user", terminal: .newWindow, hotkeys: Hotkeys(), tiles: [:],
                               history: HistoryFolders(), pinnedSessions: [], versions: [:], launchConfigs: [:])
        let fast = LaunchConfig(id: "fast", name: "Fast", arguments: [], environment: [])
        let server = ServerSettings(machineId: "build-server", launchConfigs: [
            .claude: AgentLaunchConfigs(items: [fast], subscriptions: ["main": "fast"], machineId: "build-server")
        ])
        return PublishedState(config: config, accounts: accounts(defaultClaude: "build-server/main"), servers: [server])
    }

    static func snapshot(serverInstalled: [AgentKind] = [.claude]) -> SessionsSnapshot {
        SessionsSnapshot(usage: [
            "main": usage("main", 34, machineId: nil),
            "build-server/main": usage("main", 12, machineId: "build-server")
        ], mainPlan: "Max 5x", detailed: false, now: now, installed: [.claude], signedIn: [.claude],
        servers: [ServerScan(machineId: "build-server", readAt: now, installed: serverInstalled, mainPlan: "Pro")])
    }

    private static func usage(_ id: String, _ percent: Double, machineId: String?) -> AccountUsage {
        AccountUsage(accountId: id, windows: [
            UsageWindow(window: .fiveHour, state: WindowState(percent: percent, isReset: false))
        ], observedAt: now, machineId: machineId)
    }
}
