import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A backend that records each call's method and parameters (as JSON) and answers from what a test set (`null`
/// otherwise).
final class RecordingRpc: RpcCalling, @unchecked Sendable {
    private let lock = NSLock()
    private var recorded: [(method: String, params: String)] = []
    private let answers: [String: String]

    init(answers: [String: String] = [:]) {
        self.answers = answers
    }

    var calls: [(method: String, params: String)] { lock.withLock { recorded } }

    func call<Result: Decodable & Sendable>(_ method: String, params: (any Encodable & Sendable)?) async throws
        -> Result
    {
        record(method, params)
        let json = answers[method] ?? "null"
        if json == "null", let nullable = Result.self as? any RpcNullable.Type, let value = nullable.nullValue as? Result {
            return value
        }
        return try WireJSON.decoder().decode(Result.self, from: Data(json.utf8))
    }

    func perform(_ method: String, params: (any Encodable & Sendable)?) async throws {
        record(method, params)
    }

    private func record(_ method: String, _ params: (any Encodable & Sendable)?) {
        let text = params.flatMap { try? WireJSON.encoder().encode($0) }.map { String(decoding: $0, as: UTF8.self) } ?? ""
        lock.withLock { recorded.append((method, text)) }
    }
}

/// The machine select of the Subscriptions and Installations pages (U2, U3) and the Machines page in the tree.
@MainActor
struct SettingsMachinesTests {
    private static let rpc = { RecordingRpc(answers: ["installations.snapshot": #"{"installs":[],"freezes":{}}"#]) }

    private func settings(_ rpc: RecordingRpc, lab: MachineConnectionState = .connected) -> SettingsModel {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: rpc), machines: FakeMachineActions(),
                                  folders: FakeFolderActions(), memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        let server = Machine(id: "build-server", name: "build box",
                             connection: MachineConnection(state: lab, since: MachineSamples.now, problem: .unreachable))
        model.showMachines([MachineSamples.local, server])
        model.apply(RemoteSamples.state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: RemoteSamples.snapshot())
        return model
    }

    @Test func theSubscriptionsPageShowsTheChosenMachinesSubscriptions() {
        let model = settings(Self.rpc())

        #expect(model.hasServers)
        #expect(model.machineOptions.map(\.value) == [MachineIds.local, "build-server"])
        #expect(model.machineOptions[0].text.contains("workstation"))
        #expect(model.subscriptionRows.map(\.id) == ["main"])

        model.chooseSubscriptionsMachine("build-server")

        #expect(model.selectedSubscriptionsMachine == "build-server")
        #expect(model.subscriptionRows.map(\.id) == ["build-server/main"])
        #expect(model.subscriptionRows.map(\.name) == ["Box"])
        #expect(model.subscriptionsMachineNote == "")
    }

    @Test func aServerOutOfReachShowsItsLastSubscriptionsWithANote() {
        let model = settings(Self.rpc(), lab: .unreachable)

        model.chooseSubscriptionsMachine("build-server")

        #expect(model.subscriptionRows.count == 1)
        #expect(model.subscriptionsMachineNote.hasPrefix("build box is not connected: unreachable. "))
    }

    @Test func aServersDefaultIsDraftedByItsKeyAndSetThere() async throws {
        let rpc = Self.rpc()
        let model = settings(rpc)
        model.chooseSubscriptionsMachine(MachineIds.local)
        model.chooseDefault("main")
        #expect(model.canApply)

        model.applyChanges()
        try await waitFor { rpc.calls.contains { $0.method == "subscriptions.setDefault" } }

        let call = try #require(rpc.calls.first { $0.method == "subscriptions.setDefault" })
        #expect(call.params.contains(#""id":"main""#))
        #expect(!call.params.contains("build-server"))
    }

    @Test func anAppliedDefaultStaysShownUntilTheSavedStateHasIt() async throws {
        let rpc = RecordingRpc(answers: ["installations.snapshot": #"{"installs":[],"freezes":{}}"#,
                                         "subscriptions.setDefault": "{}"])
        let model = settings(rpc)
        let info = BackendInfo(dataDir: "/Users/user/data", savesChanges: true)
        model.chooseSubscriptionsMachine(MachineIds.local)
        model.chooseDefault("main")

        model.applyChanges()
        // Sent, the state still names the old default: the radio does not jump back to it.
        #expect(model.subscriptionRows.first { $0.id == "main" }?.isDefault == true)
        #expect(!model.canApply)
        try await waitFor { rpc.calls.contains { $0.method == "subscriptions.setDefault" } }

        let old = RemoteSamples.state()
        let saved = PublishedState(config: old.config, accounts: RemoteSamples.accounts(defaultClaude: "main"),
                                   servers: old.servers)
        model.apply(saved, info: info, snapshot: RemoteSamples.snapshot())
        #expect(model.subscriptionRows.first { $0.id == "main" }?.isDefault == true)
        // The state had it, so the draft is gone: a later change made elsewhere shows.
        model.apply(old, info: info, snapshot: RemoteSamples.snapshot())
        #expect(model.subscriptionRows.first { $0.id == "main" }?.isDefault == false)
    }

    @Test func aServersVersionChoiceIsDraftedApartAndWrittenThere() async throws {
        let rpc = Self.rpc()
        let model = settings(rpc)
        model.chooseVersionMachine("build-server")
        #expect(model.installsFieldText == "Found on build box:")

        model.chooseInstall("/home/agents-toolkit/.local/bin/claude")
        #expect(model.canApply)
        #expect(model.draft.isEmpty)

        model.applyChanges()
        try await waitFor { rpc.calls.contains { $0.method == "settings.setVersionPref" } }

        let call = try #require(rpc.calls.first { $0.method == "settings.setVersionPref" })
        #expect(call.params.contains(#""machineId":"build-server""#))
        #expect(rpc.calls.contains { $0.method == "installations.snapshot" && $0.params.contains("build-server") })
        #expect(!model.canApply)
    }

    @Test func theTilesAndMethodsPagesListEveryMachinesSubscriptionsTheConfigurationsPageThisComputers() {
        let model = settings(Self.rpc())

        #expect(model.tileRows.map(\.name) == ["Main", "Box (build box)"])
        #expect(model.methodScopeOptions.map(\.value).contains("claude:build-server/main"))
    }

    private func waitFor(_ done: () -> Bool) async throws {
        for _ in 0..<200 where !done() {
            try await Task.sleep(for: .milliseconds(10))
        }
        #expect(done())
    }
}
