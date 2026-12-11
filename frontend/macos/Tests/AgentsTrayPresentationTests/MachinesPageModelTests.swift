import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// Settings › Machines: the table, the selected server's details, rename, the inline update, the folders (the Windows
/// client's MachinesViewModelTests).
@MainActor
struct MachinesPageModelTests {
    private let actions = FakeMachineActions()
    private let folders = FakeFolderActions()

    private func page() -> (MachinesPageModel, Shown) {
        let page = MachinesPageModel(actions: actions, folders: folders, texts: .english)
        let shown = Shown()
        page.showPage = { shown.pages.append(($0, $1)) }
        page.showMachines([MachineSamples.local, MachineSamples.build, MachineSamples.lab])
        return (page, shown)
    }

    @Test func theTableListsThisComputerFirstThenEachServerWithAddressAndState() {
        let (page, _) = page()

        #expect(page.rows.map(\.name) == ["This computer (workstation)", "build box", "lab"])
        #expect(page.rows.map(\.address) == ["", "agents-tray@203.0.113.10", "agents-tray@198.51.100.7:2222"])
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
        #expect(shown.pages.map(\.page) == [.subscriptions, .versions])
        #expect(shown.pages.map(\.machine) == ["build-box", "build-box"])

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

    @Test func anUpdateRunsInlineAndSaysWhenItIsDone() async {
        let gate = RunGate()
        actions.gate = gate
        let (page, _) = page()
        page.select("build-box")

        let running = Task { await page.update() }
        await gate.asked()
        #expect(page.showsUpdate)
        #expect(!page.canUpdate)
        #expect(!page.canRemove)

        gate.answer(MachineRunOutcome(machine: MachineSamples.build))
        await running.value
        #expect(page.updateDoneText == "build box is updated.")
        page.showTexts(.russian)
        #expect(page.updateDoneText == Texts.format(Texts.russian.updateDone, "build box"))
        page.select("lab")
        #expect(!page.showsUpdate)
    }

    @Test func theFoldersOfTheSelectedServerListWithTheirStateAndResolveOpensOne() {
        let (page, _) = page()
        page.showFolders([
            MachineSamples.folder(.inStep),
            MachineSamples.folder(.paused, local: "/Users/user/Projects/api", server: "/home/agents-tray/projects/api-2"),
            MachineSamples.folder(.inStep, machineId: "lab", local: "/Users/user/Projects/docs",
                                  server: "/home/agents-tray/projects/docs-3")
        ])

        page.showFolder(machineId: "build-box", localFolder: "/Users/user/Projects/api")
        #expect(page.canUpdate)
        #expect(page.canMapFolder)

        #expect(page.folderRows.map(\.localFolder) == ["/Users/user/Projects/site", "/Users/user/Projects/api"])
        #expect(page.folderRows.map(\.state) == ["in step", "paused: the server is unreachable"])
        #expect(page.folderRows[1].isSelected)
        #expect(page.folderRows[1].id == "folder:/Users/user/Projects/api")
        #expect(page.folderDetails.folder?.localFolder == "/Users/user/Projects/api")
        page.select("lab")
        #expect(page.folderRows.map(\.localFolder) == ["/Users/user/Projects/docs"])
        #expect(!page.canMapFolder)
    }

    @Test func anOlderServerPartAsksForAnUpdateNamingBothBuilds() {
        let (page, _) = page()
        let old = Machine(id: "old", name: "old box", endpoint: SshEndpoint(address: "203.0.113.11", user: "agents-tray"),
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
