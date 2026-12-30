import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A server's tile and session rows (docs/remote-agents/ui.md, The card; the Windows client's ServerRowsTests).
@MainActor
struct ServerRowsTests {
    private static let now = MachineSamples.now
    private static let copy = "/home/agents-toolkit/projects/api-2"

    private static func session(detached: Bool) -> ActiveSession {
        ActiveSession(pid: 4317, sessionId: "abc", title: "Fix the upload test", status: .idle, cwd: copy,
                      accountId: "main", contextPercent: 12, startedAt: now, agent: .claude, machineId: "build-box",
                      launch: "0123456789abcdef0123456789abcdef", detached: detached ? true : nil)
    }

    private static func mapping(conflicts: [FolderConflict] = []) -> FolderState {
        MachineSamples.folder(.inStep, local: "/Users/user/Projects/api", server: copy, conflicts: conflicts)
    }

    @Test func aServersTileNamesItsMachineAfterThePlanInItsTooltipAndItsLaunchName() {
        let account = Account(id: "main", name: "Main", isMain: true, createdAt: Self.now, agent: .claude,
                              machineId: "build-box")

        let row = CardRows.account(account, planLabel: "Max 5x", usage: nil, isDefault: false, texts: .english,
                                   now: Self.now, showAgent: false, machineName: "build box")

        #expect(row.plan == "Max 5x · build box")
        #expect(row.planName == "Max 5x")
        #expect(row.launchName == "Claude · Main · build box")
        #expect(row.tooltip.contains("Runs on build box"))
        #expect(row.listName == "Main (build box)")
        #expect(row.isServer)
    }

    @Test func thisComputersTileIsAsBefore() {
        let account = Account(id: "main", name: "Main", isMain: true, createdAt: Self.now, agent: .claude)

        let row = CardRows.account(account, planLabel: "Pro", usage: nil, isDefault: false, texts: .english,
                                   now: Self.now, showAgent: false)

        #expect(row.plan == "Pro")
        #expect(row.listName == "Main")
        #expect(!row.tooltip.contains("Runs on"))
        #expect(!row.isServer)
    }

    @Test func aDetachedServerSessionOffersAttachAndItsMappedFolderAndNamesItsMachineFirst() {
        var row = CardRows.session(Self.session(detached: true), texts: .english,
                                   accounts: RemoteSamples.state().accounts, showAgent: false,
                                   folders: [Self.mapping()], machineName: "build box")

        #expect(row.details.hasPrefix("build box · "))
        #expect(row.details.contains("detached"))
        #expect(row.showAttach)
        #expect(!row.showFocus)
        #expect(row.folderToOpen == "/Users/user/Projects/api")
        #expect(!row.hasConflicts)
        row.attaching = true
        #expect(!row.showAttach)
    }

    @Test func aFolderInConflictIsSaidRightAfterTheServerWhereANarrowCardStillShowsIt() {
        let row = CardRows.session(Self.session(detached: true), texts: .english,
                                   accounts: RemoteSamples.state().accounts, showAgent: false,
                                   folders: [Self.mapping(conflicts: [MachineSamples.conflict])], machineName: "build box")

        #expect(row.details.hasPrefix("build box · files: conflicts · "))
        #expect(row.hasConflicts)
    }

    @Test func aFinishedServerSessionNamesItsServerAndResumesThroughTheLocalFolderItsCopyIsOf() {
        let machine = Machine(id: "build-box", name: "build box")
        let places = RecentPlaces(folders: [Self.mapping()], machines: [machine])
        let recent = RecentSession(sessionId: "11111111-2222-4333-8444-555555555555", title: "Fix the build",
                                   cwd: Self.copy, lastActivity: Self.now.addingTimeInterval(-3600), agent: .claude,
                                   promptText: "", machineId: "build-box")
        let local = RecentSession(sessionId: "11111111-2222-4333-8444-555555555556", title: "Here",
                                  cwd: "/Users/user/Projects/site", lastActivity: Self.now.addingTimeInterval(-3600),
                                  agent: .claude, promptText: "")

        let row = CardRows.recent(recent, texts: .english, now: Self.now, showAgent: false, pinned: false, places: places)
        let unmapped = CardRows.recent(recent, texts: .english, now: Self.now, showAgent: false, pinned: false,
                                       places: RecentPlaces(folders: [], machines: [machine]))
        let here = CardRows.recent(local, texts: .english, now: Self.now, showAgent: false, pinned: false, places: places)

        #expect(row.details.hasPrefix("build box · api · "))
        #expect(row.resumeFolder == "/Users/user/Projects/api")
        #expect(unmapped.resumeFolder == nil)
        #expect(unmapped.details.hasPrefix("build box · api-2 · "))
        #expect(here.resumeFolder == "/Users/user/Projects/site")
        #expect(here.details.hasPrefix("site · "))
    }

    @Test func detachedStaysLastAlsoAfterTheSubscriptionsNameOfAnAgentWithSeveral() {
        // RemoteSamples has two Claude subscriptions: the row names the session's ("Box", the server's main).
        let session = ActiveSession(pid: 41, sessionId: "s1", title: "Remote", status: .idle, cwd: "/home/agents-toolkit/site",
                                    accountId: "main", startedAt: Self.now, agent: .claude, machineId: "build-server",
                                    launch: "0123456789abcdef0123456789abcdef", detached: true)

        let row = CardRows.session(session, texts: .english, accounts: RemoteSamples.state().accounts, showAgent: false,
                                   machineName: "build box")

        #expect(row.details.hasPrefix("build box · "))
        #expect(row.details.hasSuffix(" · site · Box · detached"))
    }

    @Test func anAttachedServerSessionGoesToItsTerminalAndWithoutAMappingHasNoFolder() {
        let row = CardRows.session(Self.session(detached: false), texts: .english,
                                   accounts: RemoteSamples.state().accounts, showAgent: false, machineName: "build box")

        #expect(row.showFocus)
        #expect(!row.showAttach)
        #expect(!row.canOpenFolder)
    }

    @Test func aServerOutOfReachMakesItsTileUnavailableWithTheReason() {
        let state = RemoteSamples.state()
        let lab = Machine(id: "build-server", name: "build box",
                          connection: MachineConnection(state: .unreachable, since: Self.now, problem: .unreachable))

        let rows = CardTiles.rows(RemoteSamples.snapshot(), state: state, texts: .english, showAgent: false,
                                  machines: [lab])
        let server = rows.first { $0.isServer }

        #expect(rows.first { !$0.isServer }?.isAvailable == true)
        #expect(server?.isAvailable == false)
        #expect(server?.unavailableText == "build box is not connected: unreachable")
        #expect(server?.tooltip.contains("build box is not connected") == true)
    }

    @Test func aClickOnADetachedRowAttachesOnceAndTheRowWaitsForItsTerminal() {
        let actions = RecordingActions()
        let model = CardModel(actions: actions)
        model.machines = [Machine(id: "build-server", name: "build box",
                                  connection: MachineConnection(state: .connected, since: Self.now))]
        let detached = ActiveSession(pid: 41, sessionId: "s1", title: "Remote", status: .busy, cwd: "/home/agents-toolkit/p",
                                     accountId: "main", startedAt: Self.now, agent: .claude, machineId: "build-server",
                                     launch: "0123456789abcdef0123456789abcdef", detached: true)
        let snapshot = SessionsSnapshot(sessions: [detached], detailed: false, now: Self.now, installed: [.claude],
                                        servers: [ServerScan(machineId: "build-server", readAt: Self.now)])
        model.apply(snapshot, state: RemoteSamples.state())

        model.focus(model.sessions[0])
        model.focus(model.sessions[0])

        #expect(actions.focused == 1)
        #expect(model.sessions[0].attaching)
        model.apply(snapshot, state: RemoteSamples.state())
        #expect(model.sessions[0].attaching)
        #expect(model.sessions[0].details.hasPrefix("build box · "))
    }
}
