import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// A subscription's sheet (its name and its shared memory switch) and the copy to another agent in its sheet
/// (SettingsModel+Subscriptions, SettingsModel+Transfer), as the Windows client's SubscriptionSheetViewModel and
/// TransferSheetViewModel do.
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

    @Test func aSubscriptionsSheetSavesTheMemorySwitchAndKeepsItsRefusalOpen() async throws {
        let rpc = RecordingRpc(answers: ["subscriptions.setSharedMemory": #"{"error":"notFound"}"#])
        let model = settings(rpc)
        let texts = model.texts
        #expect(!model.canEditRow)

        model.selectRow("team")
        #expect(model.canEditRow)
        model.editRow()

        let sheet = try #require(model.sheet as? SubscriptionSheet)
        #expect(sheet.cardId == "subscription-sheet" && sheet.primaryId == "subscription-save")
        #expect(sheet.title == Texts.format(texts.subscriptionSheetTitle, "Team", "Claude"))
        #expect(sheet.isLocal && !sheet.connectMemory)
        #expect(sheet.memoryHelp == "\(texts.memoryConnectHelp) \(texts.memoryConnectOff)")

        sheet.toggleMemory()
        await sheet.saveChanges()

        // Selecting the row reads the browsers too: the switch's call is found by its method.
        let saved = rpc.calls.last { $0.method == "subscriptions.setSharedMemory" }
        #expect(saved?.params.contains(#""id":"team""#) == true)
        #expect(saved?.params.contains(#""connected":true"#) == true)
        #expect(!rpc.calls.contains { $0.method == "subscriptions.rename" })
        #expect(sheet.error == texts.errNotFound && model.hasSheet)
    }

    @Test func aSubscriptionsSheetRenamesItAndClosesOnceSaved() async throws {
        let rpc = RecordingRpc(answers: ["subscriptions.rename": "{}"])
        let model = settings(rpc)

        model.openSubscription("team")
        let sheet = try #require(model.sheet as? SubscriptionSheet)
        #expect(model.subscriptionRows.first { $0.id == "team" }?.isSelected == true)
        sheet.name = "  "
        #expect(!sheet.canPrimary)
        sheet.name = " Crew "
        await sheet.saveChanges()

        let rename = rpc.calls.last { $0.method == "subscriptions.rename" }
        #expect(rename?.params.contains(#""name":"Crew""#) == true)
        #expect(!rpc.calls.contains { $0.method == "subscriptions.setSharedMemory" })
        #expect(!model.hasSheet)
    }

    @Test func whileSharedMemoryIsOnTheHelpSaysWhatTheSwitchDoesAndCodexIsToldToReviewItsHooks() throws {
        let model = settings(RecordingRpc(), sharedMemory: true)
        let texts = model.texts

        model.openSubscription("main")
        #expect(try #require(model.sheet as? SubscriptionSheet).memoryHelp == texts.memoryConnectHelp)

        model.chooseAgentType(.codex)
        #expect(!model.hasSheet)
        model.openSubscription("codex")
        let codex = try #require(model.sheet as? SubscriptionSheet)
        #expect(codex.memoryHelp == "\(texts.memoryConnectHelp) \(texts.memoryConnectCodex)")
        codex.toggleMemory()
        #expect(codex.memoryHelp == texts.memoryConnectHelp)
    }

    @Test func plusOpensTheAddSubscriptionWindowForTheAgentAndTheMachineShown() {
        let model = settings(RecordingRpc())
        var opened: [String] = []
        model.openAddSubscription = { agent, machine in opened.append("\(machine ?? "local")|\(agent.rawValue)") }

        model.chooseAgentType(.codex)
        model.addRow()

        #expect(opened == ["local|codex"])
        #expect(!model.hasSheet)
    }

    @Test func theCopyWalksItsStepsListsTheTickedKindsChangesThenCopiesThemAndSaysWhereTheBackupWent() async throws {
        let rpc = RecordingRpc(answers: ["subscriptions.transferPreview": Self.preview,
                                         "subscriptions.transfer": Self.copied])
        let model = settings(rpc)
        let texts = model.texts
        #expect(!model.canTransfer)
        model.selectRow("team")
        #expect(model.canTransfer)

        model.startTransfer()
        let form = model.transfer
        let sheet = try #require(model.sheet as? TransferSheet)
        await settle { form.hasChanges }

        // One subscription of another agent: it is the target at once.
        #expect(!model.canTransfer && sheet.cardId == "transfer-sheet")
        #expect(sheet.step == .target && sheet.canPrimary && !sheet.canGoBack)
        #expect(sheet.steps.map(\.id) == ["sheet-step:Target", "sheet-step:Choose", "sheet-step:Review",
                                          "sheet-step:Done"])
        #expect(form.title == Texts.format(texts.transferTitle, "Team"))
        #expect(form.targets.map(\.value) == ["codex"])
        #expect(form.targets.map(\.text) == ["Main (Codex)"])
        #expect(form.selectedTarget == "codex")
        #expect(form.help == Texts.format(texts.transferHelp, "Team (Claude)", "Main (Codex)", "Codex"))
        sheet.primary()
        #expect(sheet.step == .choose && sheet.steps[0].isDone && sheet.steps[1].isCurrent)
        #expect(form.kinds.map(\.id) == ["transfer-kind:skills", "transfer-kind:rules", "transfer-kind:servers",
                                         "transfer-kind:instructions"])
        #expect(form.kinds.map(\.isChecked) == [true, true, true, false])
        #expect(form.kinds[3].text == Texts.format(texts.transferKindInstructions, "CLAUDE.md → AGENTS.md"))
        let preview = rpc.calls.last { $0.method == "subscriptions.transferPreview" }
        #expect(preview?.params.contains(#""id":"codex""#) == true)
        #expect(preview?.params.contains(#""sources":["team"]"#) == true)
        sheet.primary()
        #expect(sheet.step == .review && sheet.primaryId == "transfer-form-apply")
        #expect(form.changes == [
            "\(texts.syncAdded) · \(Texts.format(texts.transferEntrySkill, "review"))",
            "    " + Texts.format(texts.transferNoteAgentOnlyFields, "Codex", "allowed-tools"),
            "\(texts.transferSkipped) · \(Texts.format(texts.transferEntryServer, "feed"))",
            "    " + Texts.format(texts.transferNoteUnsupported, "Codex")
        ])
        #expect(sheet.canPrimary)

        // Only what is left out remains: nothing to copy.
        form.toggleKind(.skills)
        #expect(form.hasChanges && !sheet.canPrimary)
        form.toggleKind(.servers)
        #expect(form.showsNothing)
        form.toggleKind(.instructions)
        #expect(form.changes == ["\(texts.syncReplaced) · \(texts.transferEntryInstructions)"] && sheet.canPrimary)
        form.toggleKind(.instructions)
        form.toggleKind(.skills)
        form.toggleKind(.servers)

        sheet.primary()
        await settle { !form.done.isEmpty }

        let copy = rpc.calls.last { $0.method == "subscriptions.transfer" }
        #expect(copy?.params.contains(#""kinds":["skills","rules","servers"]"#) == true)
        #expect(sheet.step == .done && sheet.primaryText == nil && !sheet.canGoBack)
        #expect(form.done == Texts.format(texts.transferDone, 1, "/Users/user/data/sync-backups/2"))
        #expect(sheet.closeText == texts.close)

        sheet.close()
        #expect(!model.hasSheet && model.canTransfer)
    }

    @Test func aPreviewTheBackendRefusesIsToldInTheSheet() async {
        let model = settings(RecordingRpc(answers: ["subscriptions.transferPreview": "not json"]))
        model.selectRow("team")

        model.startTransfer()
        await settle { model.transfer.error != nil }

        #expect(model.transfer.error?.hasPrefix(model.texts.actionError + ": ") == true)
        #expect(!model.transfer.canApply)
    }
}
