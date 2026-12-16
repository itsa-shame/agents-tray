import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// The Subscriptions page's master (SettingsModel+Master): the mark, Make master, and the sync with the master in the
/// form under the table, as the Windows client's SettingsViewModel.Master does.
@MainActor
struct SettingsMasterTests {
    private let now = RemoteSamples.now

    /// The preview: the rules add a file, the settings replace one; the agent's items, settings first.
    private static let preview = #"""
    {"changes":[{"itemKey":"claude-rules","path":"rules/sql.md","kind":"added"},
    {"itemKey":"claude-settings","path":"settings.json","kind":"replaced"}],
    "items":[{"key":"claude-settings","relativePath":"settings.json","isFolder":false},
    {"key":"claude-rules","relativePath":"rules","isFolder":true}]}
    """#

    private static let synced = #"""
    {"changes":[{"itemKey":"claude-settings","path":"settings.json","kind":"replaced"}],
    "backupFolder":"/Users/user/data/sync-backups/1","items":[]}
    """#

    /// Claude's main subscription (the master) and two folders: "Team" (signed in, Max) and "Work" (not signed in).
    private func state() -> PublishedState {
        let accounts = AccountsState(accounts: [
            Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude, isMaster: true),
            Account(id: "team", name: "Team", isMain: false, createdAt: now, agent: .claude),
            Account(id: "work", name: "Work", isMain: false, createdAt: now, agent: .claude)
        ], defaultAccountId: "main", defaultCodexAccountId: "codex", defaultAntigravityAccountId: "antigravity")
        let samples = RemoteSamples.state()
        return PublishedState(config: samples.config, accounts: accounts, servers: [])
    }

    private func settings(_ rpc: RecordingRpc) -> SettingsModel {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: rpc),
                                  machines: FakeMachineActions(), folders: FakeFolderActions(), memory: FakeMemoryActions())
        model.apply(state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: SessionsSnapshot(detailed: false, now: now, installed: [.claude], signedIn: [.claude],
                                               plans: ["team": "Max"]))
        return model
    }

    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }

    @Test func theMasterIsMarkedAndAnyOtherSubscriptionCanBecomeIt() async {
        let rpc = RecordingRpc(answers: ["subscriptions.setMaster": #"{"error":"notFound"}"#])
        let model = settings(rpc)

        #expect(model.subscriptionRows.map(\.isMaster) == [true, false, false])
        #expect(model.subscriptionRows.map(\.plan) == [model.texts.signedIn, "Max", model.texts.notSignedIn])
        model.selectRow("main")
        #expect(!model.canMakeMaster && !model.canSync)
        model.selectRow("work")
        #expect(model.canMakeMaster)
        model.selectRow("team")
        #expect(model.canMakeMaster && model.canSync)

        model.makeMaster()
        await settle { model.subscriptionsError != nil }
        #expect(rpc.calls.map(\.method).filter { $0.hasPrefix("subscriptions.") } == ["subscriptions.setMaster"])
        #expect(model.subscriptionsError == model.texts.errNotFound)
    }

    @Test func takeFromMasterListsTheTickedItemsChangesThenSyncsThemAndSaysWhereTheBackupWent() async {
        let rpc = RecordingRpc(answers: ["subscriptions.syncPreview": Self.preview, "subscriptions.sync": Self.synced])
        let model = settings(rpc)
        model.selectRow("team")

        model.takeFromMaster()
        await settle { model.syncLoaded }
        let texts = model.texts
        #expect(model.showSyncForm && !model.canMakeMaster)
        #expect(model.syncTitle == Texts.format(texts.syncTitleFrom, "Main", "Team"))
        // Rules are ticked at first, settings not: only the rules' change is listed.
        #expect(model.syncChoices.map(\.chosen) == [false, true])
        #expect(model.syncLines == ["\(texts.syncAdded) · rules/sql.md"])
        model.toggleSyncItem("claude-rules")
        #expect(model.syncShowsNothing && !model.canApplySync)
        model.toggleSyncItem("claude-settings")
        #expect(model.syncLines == ["\(texts.syncReplaced) · settings.json"] && model.canApplySync)

        model.applySync()
        await settle { !model.syncDone.isEmpty }
        #expect(rpc.calls.last?.method == "subscriptions.sync")
        #expect(rpc.calls.last?.params.contains("claude-settings") == true)
        #expect(rpc.calls.last?.params.contains("claude-rules") == false)
        #expect(model.syncDone == Texts.format(texts.syncDone, "1", "/Users/user/data/sync-backups/1"))
        #expect(model.syncCloseText == texts.close && !model.canApplySync)

        model.cancelSync()
        #expect(!model.showSyncForm && model.canSync)
    }

    @Test func plusOpensClaudesFolderFormCopyingFromTheMaster() async {
        let rules = #"[{"key":"claude-rules","relativePath":"rules","isFolder":true}]"#
        let rpc = RecordingRpc(answers: ["subscriptions.seedChoices": rules])
        let model = settings(rpc)

        model.addRow()
        await settle { model.showFolderForm }
        #expect(model.folderCopyField == Texts.format(model.texts.claudeCopyField, "Main"))
        #expect(model.seeds.map(\.chosen) == [true])
        #expect(!model.canAddRow)
    }
}
