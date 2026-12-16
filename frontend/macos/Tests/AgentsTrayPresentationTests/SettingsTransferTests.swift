import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// The Subscriptions page's shared memory switch, the copy to another agent and a new subscription's sources
/// (SettingsModel+Transfer), as the Windows client's SettingsViewModel.SharedMemory and SettingsViewModel.Transfer do.
@MainActor
struct SettingsTransferTests {
    private let now = RemoteSamples.now

    /// A skill with a field Codex does not read, the instructions, a server Codex cannot have.
    private static let preview = #"""
    {"changes":[
    {"kind":"skills","name":"review","change":"added","sourceId":"team","skipped":false,
     "notes":[{"kind":"agentOnlyFields","detail":"allowed-tools"}]},
    {"kind":"servers","name":"feed","change":"added","sourceId":"team","skipped":true,"notes":[{"kind":"unsupported"}]},
    {"kind":"instructions","name":"","change":"replaced","sourceId":"team","skipped":false,"notes":[]}]}
    """#

    private static let copied = #"""
    {"changes":[{"kind":"skills","name":"review","change":"added","sourceId":"team","skipped":false,"notes":[]},
    {"kind":"servers","name":"feed","change":"added","sourceId":"team","skipped":true,"notes":[{"kind":"unsupported"}]}],
    "backupFolder":"/Users/user/data/sync-backups/2"}
    """#

    /// Claude's main subscription and its folder "Team" (not connected to the common memory), and Codex's main one.
    private func state(sharedMemory: Bool = false) -> PublishedState {
        let accounts = AccountsState(accounts: [
            Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude, isMaster: true),
            Account(id: "team", name: "Team", isMain: false, createdAt: now, agent: .claude, sharedMemory: false),
            Account(id: "codex", name: "Main", isMain: true, createdAt: now, agent: .codex, isMaster: true)
        ], defaultAccountId: "main", defaultCodexAccountId: "codex", defaultAntigravityAccountId: "antigravity")
        return PublishedState(config: Self.with(RemoteSamples.state().config, sharedMemory: sharedMemory),
                              accounts: accounts, servers: [])
    }

    /// The settings with the shared memory's setting changed (the model has no copy-with of its own).
    private static func with(_ config: AppConfig, sharedMemory: Bool) -> AppConfig {
        var json = try! JSONSerialization.jsonObject(with: try! WireJSON.encoder().encode(config)) as! [String: Any]
        json["sharedMemory"] = sharedMemory
        return try! WireJSON.decoder().decode(AppConfig.self, from: try! JSONSerialization.data(withJSONObject: json))
    }

    private func settings(_ rpc: RecordingRpc, sharedMemory: Bool = false) -> SettingsModel {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: rpc),
                                  machines: FakeMachineActions(), folders: FakeFolderActions(), memory: FakeMemoryActions())
        model.apply(state(sharedMemory: sharedMemory), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: SessionsSnapshot(detailed: false, now: now, installed: [.claude, .codex],
                                               signedIn: [.claude, .codex], plans: [:]))
        return model
    }

    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }

    @Test func aSubscriptionOfThisComputerHasTheMemorySwitchWhichSavesAtOnce() async {
        let rpc = RecordingRpc(answers: ["subscriptions.setSharedMemory": #"{"error":"notFound"}"#])
        let model = settings(rpc)
        let texts = model.texts
        #expect(!model.showMemoryConnection)

        model.selectRow("main")

        #expect(model.showMemoryConnection)
        #expect(model.isMemoryConnected)
        #expect(model.memoryConnectionHelp == "\(texts.memoryConnectHelp) \(texts.memoryConnectOff)")

        model.selectRow("team")
        #expect(!model.isMemoryConnected)

        model.toggleMemoryConnection()
        await settle { model.subscriptionsError != nil }

        #expect(rpc.calls.last?.method == "subscriptions.setSharedMemory")
        #expect(rpc.calls.last?.params.contains(#""id":"team""#) == true)
        #expect(rpc.calls.last?.params.contains(#""connected":true"#) == true)
        #expect(model.subscriptionsError == texts.errNotFound)
    }

    @Test func whileSharedMemoryIsOnTheHelpSaysWhatTheSwitchDoesAndCodexIsToldToReviewItsHooks() {
        let model = settings(RecordingRpc(), sharedMemory: true)
        let texts = model.texts

        model.selectRow("main")
        #expect(model.memoryConnectionHelp == texts.memoryConnectHelp)

        model.chooseAgentType(.codex)
        model.selectRow("codex")
        #expect(model.memoryConnectionHelp == "\(texts.memoryConnectHelp) \(texts.memoryConnectCodex)")
    }

    @Test func theCopyListsTheTickedKindsChangesThenCopiesThemAndSaysWhereTheBackupWent() async {
        let rpc = RecordingRpc(answers: ["subscriptions.transferPreview": Self.preview,
                                         "subscriptions.transfer": Self.copied])
        let model = settings(rpc)
        let texts = model.texts
        #expect(!model.canTransfer)
        model.selectRow("team")
        #expect(model.canTransfer)

        model.startTransfer()
        let form = model.transfer
        await settle { form.hasChanges }

        // One subscription of another agent: it is the target at once.
        #expect(model.showTransferForm && !model.canTransfer)
        #expect(form.title == Texts.format(texts.transferTitle, "Team"))
        #expect(form.targets.map(\.value) == ["codex"])
        #expect(form.targets.map(\.text) == ["Main (Codex)"])
        #expect(form.selectedTarget == "codex")
        #expect(form.help == Texts.format(texts.transferHelp, "Team (Claude)", "Main (Codex)", "Codex"))
        #expect(form.kinds.map(\.id) == ["transfer-kind:skills", "transfer-kind:rules", "transfer-kind:servers",
                                         "transfer-kind:instructions"])
        #expect(form.kinds.map(\.isChecked) == [true, true, true, false])
        #expect(form.kinds[3].text == Texts.format(texts.transferKindInstructions, "CLAUDE.md → AGENTS.md"))
        let preview = rpc.calls.last { $0.method == "subscriptions.transferPreview" }
        #expect(preview?.params.contains(#""id":"codex""#) == true)
        #expect(preview?.params.contains(#""sources":["team"]"#) == true)
        #expect(form.changes == [
            "\(texts.syncAdded) · \(Texts.format(texts.transferEntrySkill, "review"))",
            "    " + Texts.format(texts.transferNoteAgentOnlyFields, "Codex", "allowed-tools"),
            "\(texts.transferSkipped) · \(Texts.format(texts.transferEntryServer, "feed"))",
            "    " + Texts.format(texts.transferNoteUnsupported, "Codex")
        ])
        #expect(form.canApply)

        // Only what is left out remains: nothing to copy.
        form.toggleKind(.skills)
        #expect(form.hasChanges && !form.canApply)
        form.toggleKind(.servers)
        #expect(form.showsNothing)
        form.toggleKind(.instructions)
        #expect(form.changes == ["\(texts.syncReplaced) · \(texts.transferEntryInstructions)"] && form.canApply)
        form.toggleKind(.instructions)
        form.toggleKind(.skills)
        form.toggleKind(.servers)

        model.confirmTransfer()
        await settle { !form.done.isEmpty }

        let copy = rpc.calls.last { $0.method == "subscriptions.transfer" }
        #expect(copy?.params.contains(#""kinds":["skills","rules","servers"]"#) == true)
        #expect(form.done == Texts.format(texts.transferDone, 1, "/Users/user/data/sync-backups/2"))
        #expect(form.closeText == texts.close && !form.canApply)

        model.cancelTransfer()
        #expect(!model.showTransferForm && model.canTransfer)
    }

    @Test func aPreviewTheBackendRefusesIsToldInTheForm() async {
        let model = settings(RecordingRpc(answers: ["subscriptions.transferPreview": "not json"]))
        model.selectRow("team")

        model.startTransfer()
        await settle { model.transfer.error != nil }

        #expect(model.transfer.error?.hasPrefix(model.texts.actionError + ": ") == true)
        #expect(!model.transfer.canApply)
    }

    @Test func aNewSubscriptionListsTheMachinesSubscriptionsAsSourcesAndSendsTheTickedOnes() async {
        let preview = #"""
        {"changes":[{"kind":"rules","name":"api","change":"added","sourceId":"codex","skipped":false,"notes":[]}]}
        """#
        let rpc = RecordingRpc(answers: ["subscriptions.seedChoices": "[]", "subscriptions.transferPreview": preview,
                                         "subscriptions.addWithFolder": #"{"error":"nameRequired"}"#])
        let model = settings(rpc)
        let texts = model.texts
        let extras = model.folderExtras

        model.addRow()
        await settle { model.showFolderForm }

        #expect(extras.sources.map(\.controlId) == ["source:main", "source:team", "source:codex"])
        #expect(extras.sources.map(\.text) == ["Main (Claude)", "Team (Claude)", "Main (Codex)"])
        #expect(extras.sources.allSatisfy { !$0.isChecked })
        #expect(extras.showsMemory && extras.connectMemory)
        #expect(!extras.hasPreview && !extras.showsNothing)

        extras.toggleSource("codex")
        await settle { extras.hasPreview }

        let asked = rpc.calls.last { $0.method == "subscriptions.transferPreview" }
        #expect(asked?.params.contains(#""agent":"claude""#) == true)
        #expect(asked?.params.contains(#""id""#) == false)
        #expect(asked?.params.contains(#""kinds":["skills","rules","servers"]"#) == true)
        #expect(extras.previewText == "\(texts.syncAdded) · \(Texts.format(texts.transferEntryRule, "api"))")

        extras.toggleMemory()
        model.confirmAddFolder()
        await settle { model.folderError != nil }

        let added = rpc.calls.last { $0.method == "subscriptions.addWithFolder" }
        #expect(added?.params.contains(#""sources":["codex"]"#) == true)
        #expect(added?.params.contains(#""sharedMemory":false"#) == true)

        extras.toggleSource("codex")
        #expect(!extras.hasPreview && !extras.showsNothing)
    }
}
