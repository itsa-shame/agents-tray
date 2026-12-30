import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Whether an agent is signed in, for the Subscriptions table and New agent: on a server only the server's scan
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
                                  folders: FakeFolderActions(), memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        let server = Machine(id: "build-server", name: "build box",
                             connection: MachineConnection(state: .connected, since: now))
        model.showMachines([MachineSamples.local, server])
        model.apply(state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: snapshot(serverSignedIn: serverSignedIn))
        return model
    }

    /// "+" opens the Add subscription window for the agent and the machine shown; it signs the agent in where needed.
    private func opened(_ model: SettingsModel) -> () -> [String] {
        var calls: [String] = []
        model.openAddSubscription = { agent, machine in calls.append("\(machine ?? "local")|\(agent.rawValue)") }
        return { calls }
    }

    @Test func onAServerTheTableSaysAnAgentItsScanDoesNotReportSignedInIsNotThoughItsMainSubscriptionIsListed() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [.claude])
        let calls = opened(model)
        model.chooseSubscriptionsMachine("build-server")
        model.chooseAgentType(.codex)

        #expect(model.subscriptionRows.map(\.id) == ["build-server/codex"])
        #expect(model.subscriptionRows.map(\.plan) == ["Not signed in"])
        #expect(model.addTip == "Add Codex subscription")
        model.addRow()

        #expect(calls() == ["build-server|codex"])
        #expect(actions.signIns.isEmpty)
    }

    @Test func onAServerAnAgentItsScanReportsSignedInShowsSignedIn() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [.claude, .codex])
        let calls = opened(model)
        model.chooseSubscriptionsMachine("build-server")
        model.chooseAgentType(.codex)

        #expect(model.subscriptionRows.map(\.plan) == ["Signed in"])
        model.addRow()

        #expect(calls() == ["build-server|codex"])
    }

    @Test func onThisComputerTheMainSubscriptionStillCountsAsSignedIn() {
        let actions = RecordingActions()
        let model = settings(actions, serverSignedIn: [])
        let calls = opened(model)
        model.chooseSubscriptionsMachine(MachineIds.local)
        model.chooseAgentType(.codex)

        #expect(model.isSignedIn(.codex))
        #expect(model.addTip == "Add Codex subscription")
        #expect(model.subscriptionRows.map(\.plan) == ["Signed in"])
        model.addRow()
        #expect(calls() == ["local|codex"])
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
