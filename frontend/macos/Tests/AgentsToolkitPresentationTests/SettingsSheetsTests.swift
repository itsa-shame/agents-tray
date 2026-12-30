import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The settings' sheets over their editors (docs/settings-sheets/PLAN.md; the Windows client's SettingsSheetsTests):
/// the path of steps, the action on each step with the id of the page button it replaces, and what Cancel takes back.
@MainActor
struct SettingsSheetsTests {
    private static let en = Texts.english

    @Test func aNewConfigurationWalksItsStepsAndCancelTakesTheDraftBack() {
        var starts: [String] = []
        var restored = 0
        var name = "Configuration 1"
        let sheet = ConfigurationSheet(texts: { Self.en },
                                       starts: [("\u{1}empty", "Empty configuration"),
                                                ("plan", "Plan  ·  --permission-mode plan")],
                                       start: "\u{1}empty", startFrom: { starts.append($0) },
                                       restore: { restored += 1 }, name: { name })
        var closed = 0
        sheet.onClose = { closed += 1 }

        #expect(sheet.isNew && sheet.cardId == "config-sheet")
        #expect(sheet.title == Self.en.newConfigurationTitle)
        #expect(sheet.startRows.map(\.id) == ["config-start:empty", "config-start:plan"])
        #expect(sheet.startRows[0].isChecked)
        #expect(sheet.steps.map(\.id) == ["sheet-step:Start", "sheet-step:Flags", "sheet-step:Variables",
                                          "sheet-step:Check"])
        #expect(!sheet.steps[1].canGo && !sheet.canGoBack)
        sheet.chooseStart("plan")
        sheet.chooseStart("plan")
        #expect(starts == ["plan"])
        #expect(sheet.startRows[1].isChecked)

        name = " "
        #expect(!sheet.canPrimary)
        name = "Plan"
        for _ in 0..<3 { sheet.primary() }

        #expect(sheet.step == .check && sheet.steps[2].isDone)
        #expect(sheet.primaryId == "config-done" && sheet.primaryText == Self.en.configAdd && sheet.canPrimary)
        sheet.back()
        #expect(sheet.step == .variables && sheet.primaryId == "sheet-next")

        sheet.close()
        sheet.close()
        #expect(restored == 1 && closed == 1)
    }

    @Test func anEditedConfigurationCanJumpToAStepAndDoneKeepsTheDraft() {
        var restored = 0
        let sheet = ConfigurationSheet(texts: { Self.en }, starts: [], start: nil, startFrom: { _ in },
                                       restore: { restored += 1 }, name: { "Review" })

        #expect(!sheet.isNew && sheet.startRows.isEmpty)
        #expect(sheet.title == Texts.format(Self.en.editConfigurationTitle, "Review"))
        #expect(sheet.steps[0].name == Self.en.configStepName && sheet.steps[3].canGo)
        sheet.go(to: "Check")
        #expect(sheet.step == .check && sheet.primaryText == Self.en.configDone)

        sheet.primary()
        #expect(restored == 0)
    }

    @Test func theConfigurationSheetDraftsANewOneAndCancelLeavesTheDraftAsItWas() throws {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: RecordingRpc()),
                                  machines: FakeMachineActions(), folders: FakeFolderActions(),
                                  memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        model.apply(RemoteSamples.state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: SessionsSnapshot(detailed: false, now: RemoteSamples.now, installed: [.claude],
                                               signedIn: [.claude], plans: [:]))
        let before = model.configRows.map(\.id)

        model.addConfigInSheet()
        let sheet = try #require(model.sheet as? ConfigurationSheet)
        #expect(model.configRows.count == before.count + 1)
        #expect(model.configName == Texts.format(model.texts.newConfigurationName, before.count))
        let preset = try #require(LaunchData.presets(.claude).first)
        sheet.chooseStart(preset.id)
        #expect(model.configRows.count == before.count + 1)
        #expect(model.configName == preset.name)

        sheet.close()
        #expect(!model.hasSheet)
        #expect(model.configRows.map(\.id) == before)
        #expect(model.draft.launch == nil)

        model.addConfigInSheet()
        let kept = try #require(model.sheet as? ConfigurationSheet)
        for _ in 0..<4 { kept.primary() }
        #expect(!model.hasSheet && model.configRows.count == before.count + 1 && model.canApply)
    }

    @Test func aSubscriptionFollowsTheAgentsDefaultUntilItHasItsOwnConfiguration() throws {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: RecordingRpc()),
                                  machines: FakeMachineActions(), folders: FakeFolderActions(),
                                  memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        model.apply(RemoteSamples.state(), info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: SessionsSnapshot(detailed: false, now: RemoteSamples.now, installed: [.claude],
                                               signedIn: [.claude], plans: [:]))
        model.addConfig(from: try #require(LaunchData.presets(.claude).first).id)
        let config = try #require(model.selectedConfig)
        #expect(model.shownConfigScope.isEmpty && !model.configRows.contains { $0.id == "inherit" })
        let scope = try #require(model.configScopeOptions.dropFirst().first).value

        model.chooseConfigScope(scope)
        #expect(model.configRows.first?.id == "inherit" && model.configRows.first?.isDefault == true)
        #expect(model.configChoiceColumn == model.texts.configColumnChosen)

        model.chooseConfigDefault(config.id)
        #expect(model.configRows.filter(\.isDefault).map(\.id) == [config.id])
        #expect(model.shownAgentConfigs.choiceOf(scope) == config.id && model.shownAgentConfigs.defaultId == nil)
        model.chooseConfigDefault(nil)
        #expect(model.shownAgentConfigs.choiceOf(scope) == AgentLaunchConfigs.noneChoice)
        model.chooseConfigDefault(SettingsModel.inheritOption)
        #expect(model.shownAgentConfigs.choiceOf(scope) == nil)
    }

    @Test func anInstallSheetRunsOnceThenWaitsForTheScan() {
        var runs = 0
        var found: String?
        let sheet = VersionsSheet(kind: .install, texts: { Self.en },
                                  title: { Texts.format($0.installSheetTitle, "Codex") }, canRun: { true },
                                  run: {
                                      runs += 1
                                      return { found }
                                  })
        #expect(sheet.cardId == "install-sheet" && sheet.primaryId == "versions-install-run")
        #expect(sheet.primaryText == Self.en.versionsInstallRun && sheet.closeText == Self.en.cancel)
        #expect(sheet.steps.map(\.key) == ["Method", "Install"])

        sheet.primary()
        sheet.primary()
        #expect(runs == 1 && !sheet.isChoiceStep && sheet.steps[1].isCurrent)
        #expect(sheet.primaryText == nil && sheet.busyText == Self.en.versionsWaitInstall)
        #expect(sheet.closeText == Self.en.close)

        found = "Codex 0.172.0 is installed."
        sheet.refresh()
        #expect(sheet.doneText == found && sheet.busyText == nil)
    }

    @Test func anUninstallSheetIsTheQuestionAndCannotRunWhileItsPlanSaysNo() {
        let sheet = VersionsSheet(kind: .uninstall, texts: { Self.en },
                                  title: { Texts.format($0.uninstallTitle, "Claude") }, canRun: { false },
                                  run: { { nil } }, subject: "Claude at /Users/user/.local/bin/claude is removed.")

        #expect(sheet.title == "Uninstall Claude?")
        #expect(sheet.steps.map(\.key) == ["Check", "Uninstall"])
        #expect(sheet.primaryText == Self.en.uninstallConfirm && !sheet.canPrimary)
        #expect(sheet.primaryId == "versions-uninstall-run")
    }

    @Test func thePatternsSheetChecksTypedPatternsClosesOnceSavedAndCancelDropsWhatWasTyped() async throws {
        let actions = FakeFolderActions()
        let sync = FolderSyncModel(actions: actions, texts: .english)
        var opened: (any SettingsSheet)?
        sync.openSheet = { opened = $0 }
        let details = sync.details
        details.show(MachineSamples.folder(.inStep, ignores: [".env"]), texts: .english, now: MachineSamples.now)
        #expect(details.ignoresSummary == "Own patterns: 1")

        sync.openPatterns()
        let sheet = try #require(opened as? PatternsSheet)
        var closed = 0
        sheet.onClose = { closed += 1 }
        #expect(sheet.cardId == "patterns-sheet" && sheet.primaryId == "folder-save-patterns" && !sheet.canPrimary)

        details.ignores = "[x"
        await sheet.save()
        #expect(details.ignoresError == "Not a pattern: [x" && closed == 0)

        details.ignores = ".env\n*.tmp"
        await sheet.save()
        #expect(actions.saved == [[".env", "*.tmp"]] && closed == 1)

        sync.openPatterns()
        let again = try #require(opened as? PatternsSheet)
        details.ignores = "dist/"
        again.close()
        #expect(details.ignores == ".env" && details.ignoresError == nil)
    }
}
