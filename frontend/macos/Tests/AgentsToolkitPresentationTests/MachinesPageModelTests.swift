import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Machines: the table, the selected server's details, rename, the inline update, the folders (the Windows
/// client's MachinesViewModelTests).
@MainActor
struct MachinesPageModelTests {
    private let actions = FakeMachineActions()

    private func page() -> (MachinesPageModel, Shown) {
        let page = MachinesPageModel(actions: actions, texts: .english)
        let shown = Shown()
        page.showPage = { shown.pages.append(($0, $1)) }
        page.showMachines([MachineSamples.local, MachineSamples.build, MachineSamples.lab])
        return (page, shown)
    }

    @Test func theTableListsThisComputerFirstThenEachServerWithAddressAndState() {
        let (page, _) = page()

        #expect(page.rows.map(\.name) == ["This computer (workstation)", "build box", "lab"])
        #expect(page.rows.map(\.address) == ["", "agents-toolkit@203.0.113.10", "agents-toolkit@198.51.100.7:2222"])
        #expect(page.rows.map(\.state) == ["—", "connected", "unreachable"])
        #expect(page.rows.map(\.level) == [.normal, .normal, .critical])
        #expect(page.rows.map(\.rowId) == ["machine:local", "machine:build-box", "machine:lab"])
        #expect(!page.isServerSelected)
        #expect(!page.canRemove)
    }

    @Test func aSelectedServerShowsItsLinkAddressKeyAndBuildAndLinksToItsPages() {
        let (page, shown) = page()
        page.select("build-box")

        #expect(page.connectionText == "connected")
        #expect(page.problemText == nil)
        #expect(page.keyText == "/Users/user/.ssh/id_ed25519")
        #expect(page.buildText == "0.10.0+abc1234")
        #expect(page.canUpdate)
        page.openSubscriptions()
        page.openInstalls()
        page.openFolders()
        #expect(page.foldersLink == "Folders on build box")
        #expect(shown.pages.map(\.page) == [.subscriptions, .versions, .folderSync])
        #expect(shown.pages.map(\.machine) == ["build-box", "build-box", "build-box"])

        page.select("lab")
        #expect(page.problemText != nil)
        #expect(!page.canUpdate)
        #expect(page.canClean)
        #expect(page.keyText == Texts.english.machineKeyAgent)
    }

    @Test func aRenameChecksTheNameBeforeItAsksAndShowsTheBackendsRefusal() async {
        let (page, _) = page()
        page.select("build-box")
        page.startRename()
        #expect(page.rows.first { $0.isEditing }?.id == "build-box")

        page.renameText = "two\nlines"
        await page.saveRename()
        #expect(page.renameError == Texts.english.machineNameInvalid)

        actions.renameError = "refused"
        page.renameText = "builder"
        await page.saveRename()
        #expect(page.renameError == "refused")

        actions.renameError = nil
        await page.saveRename()
        #expect(!page.rows.contains { $0.isEditing })
    }

    @Test func thisComputerIsNotRenamed() {
        let (page, _) = page()

        page.startRename(MachineIds.local)

        #expect(page.renamingId == nil)
    }

    @Test func updateOpensItsSheetWhichRunsItAndSaysWhenItIsDone() async throws {
        let gate = RunGate()
        actions.gate = gate
        let (page, _) = page()
        var opened: (any SettingsSheet)?
        page.openSheet = { opened = $0 }
        page.select("build-box")
        #expect(page.canOpenUpdate)

        page.openUpdate()
        let sheet = try #require(opened as? UpdateSheet)
        #expect(sheet.cardId == "update-sheet" && sheet.primaryId == "machine-update-run")
        #expect(sheet.title == Texts.format(Texts.english.updateSheetTitle, "build box"))
        #expect(sheet.primaryText == Texts.english.updateMachine && sheet.closeText == Texts.english.cancel)

        sheet.primary()
        await gate.asked()
        #expect(page.showsUpdate && sheet.primaryText == nil && sheet.closeText == Texts.english.close)
        #expect(!page.canUpdate && !page.canRemove)

        // Closed while it runs: the run goes on, and Update… opens on it again.
        sheet.close()
        #expect(page.canOpenUpdate)

        gate.answer(MachineRunOutcome(machine: MachineSamples.build))
        for _ in 0..<200 where !page.hasUpdateDone {
            try? await Task.sleep(for: .milliseconds(10))
        }
        #expect(page.updateDoneText == "build box is updated.")
        page.openUpdate()
        #expect((opened as? UpdateSheet)?.primaryText == nil)
        page.showTexts(.russian)
        #expect(page.updateDoneText == Texts.format(Texts.russian.updateDone, "build box"))
        page.select("lab")
        #expect(!page.showsUpdate)
    }

    @Test func anOlderServerPartAsksForAnUpdateNamingBothBuilds() {
        let (page, _) = page()
        let old = Machine(id: "old", name: "old box", endpoint: SshEndpoint(address: "203.0.113.11", user: "agents-toolkit"),
                          connection: MachineConnection(state: .needsUpdate, since: MachineSamples.now, build: "0.9.0+old"))
        page.showMachines([MachineSamples.local, old])
        page.select("old")

        #expect(page.updateNeeded)
        #expect(page.canUpdate)
        #expect(page.updateHelp.contains("0.9.0+old") && page.updateHelp.contains("0.10.0+abc1234"))
    }
}

/// The pages the Machines page asked to show, with their machine.
@MainActor
final class Shown {
    var pages: [(page: SettingsPage, machine: String?)] = []
}
