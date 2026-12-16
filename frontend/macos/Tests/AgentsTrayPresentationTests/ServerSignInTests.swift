import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// Whether an agent is signed in, for "+" on Subscriptions, its table and New agent: on a server only the server's scan
/// says so, because a server's accounts always carry each agent's main one; on this computer the main subscription
/// counts as before.
@MainActor
struct ServerSignInTests {
    private let now = RemoteSamples.now

    /// Each machine has its main Claude and main Codex subscription; Codex is installed on both.
    private func state() -> PublishedState {
        let accounts = AccountsState(accounts: [
            Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude),
            Account(id: "codex", name: "Main", isMain: true, createdAt: now, agent: .codex),
            Account(id: "main", name: "Box", isMain: true, createdAt: now, agent: .claude, machineId: "build-server"),
            Account(id: "codex", name: "Main", isMain: true, createdAt: now, agent: .codex, machineId: "build-server")
        ], defaultAccountId: "main", defaultCodexAccountId: "codex", defaultAntigravityAccountId: "antigravity")
        let samples = RemoteSamples.state()
        return PublishedState(config: samples.config, accounts: accounts, servers: samples.servers)
    }

    private func snapshot(serverSignedIn: [AgentKind], localSignedIn: [AgentKind] = [.claude]) -> SessionsSnapshot {
        SessionsSnapshot(detailed: false, now: now, installed: [.claude, .codex], signedIn: localSignedIn,
                         servers: [ServerScan(machineId: "build-server", readAt: now, installed: [.claude, .codex],
                                              signedIn: serverSignedIn)])
    }

    private func settings(_ actions: RecordingActions, serverSignedIn: [AgentKind]) -> SettingsModel {
        let model = SettingsModel(actions: actions, api: BackendAPI(rpc: RecordingRpc()), machines: FakeMachineActions(),
                                  folders: FakeFolderActions(), memory: FakeMemoryActions())
        let server = Machine(id: "build-server", name: "build box",
                             connection: MachineConnection(state: .connected, since: now))
        model.showMachines([MachineSamples.local, server])
        model.apply(state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: snapshot(serverSignedIn: serverSignedIn))
        return model
    }

    @Test func onAServerPlusSignsInAnAgentItsScanDoesNotReportSignedInThoughItsMainSubscriptionIsListed() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [.claude])
        model.chooseSubscriptionsMachine("build-server")
        model.chooseAgentType(.codex)

        #expect(model.subscriptionRows.map(\.id) == ["build-server/codex"])
        #expect(model.subscriptionRows.map(\.plan) == ["Not signed in"])
        #expect(model.addTip == "Sign in")
        model.addRow()

        #expect(actions.signIns == ["build-server|codex"])
        #expect(model.folderForm == nil)
    }

    @Test func onAServerPlusAddsAFolderSubscriptionForAnAgentItsScanReportsSignedIn() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [.claude, .codex])
        model.chooseSubscriptionsMachine("build-server")
        model.chooseAgentType(.codex)

        #expect(model.subscriptionRows.map(\.plan) == ["Signed in"])
        #expect(model.addTip == "Add Codex subscription")
        model.addRow()

        #expect(actions.signIns.isEmpty)
    }

    @Test func onThisComputerTheMainSubscriptionStillCountsAsSignedIn() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [])
        model.chooseSubscriptionsMachine(MachineIds.local)
        model.chooseAgentType(.codex)

        #expect(model.isSignedIn(.codex))
        #expect(model.addTip == "Add Codex subscription")
        #expect(model.subscriptionRows.map(\.plan) == ["Signed in"])
        model.addRow()
        #expect(actions.signIns.isEmpty)
    }

    @Test func newAgentOnAServersCodexThatIsNotSignedInStartsItsSignInThisComputersStartsAsBefore() {
        let tiles = CardTiles.rows(snapshot(serverSignedIn: [.claude], localSignedIn: [.claude]), state: state(),
                                   texts: .english, showAgent: false)
        let serverCodex = tiles.first { $0.key == "build-server/codex" }
        let localCodex = tiles.first { $0.key == "codex" }

        #expect(serverCodex?.newAgentRequest(folder: "/Users/user/site").signIn == true)
        #expect(localCodex?.newAgentRequest(folder: "/Users/user/site").signIn == false)
        #expect(tiles.first { $0.key == "build-server/main" }?.needsSignIn == false)

        let signedIn = CardTiles.rows(snapshot(serverSignedIn: [.claude, .codex]), state: state(), texts: .english,
                                      showAgent: false)
        #expect(signedIn.first { $0.key == "build-server/codex" }?.newAgentRequest(folder: "/x").signIn == false)
    }
}
