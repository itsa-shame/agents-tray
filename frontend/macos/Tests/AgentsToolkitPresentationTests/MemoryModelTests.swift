import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Agents › Memory: the switch, the store's facts and what keeps it from running, in words (the Windows
/// client's MemoryViewModelTests).
@MainActor
struct MemoryModelTests {
    private static let running = MemoryInfo(
        version: "3.7.5", enabled: true, state: .running, installed: true,
        executable: "/Users/user/Library/Application Support/AgentsToolkit/memory/3.7.5/ai-memory",
        dataFolder: "/Users/user/Library/Application Support/AgentsToolkit/memory/data", url: "http://127.0.0.1:49374",
        dataBytes: 1_200_000)

    private let actions = FakeMemoryActions()

    private func page() -> MemoryModel {
        MemoryModel(actions: actions, texts: .english)
    }

    @Test func nothingShowsBeforeTheFactsAreReadAndOffReadsAsOff() {
        let page = page()
        #expect(!page.hasInfo)
        #expect(!page.canToggle)

        page.show(MemoryInfo(version: "3.7.5", executable: "/memory/3.7.5/ai-memory"))

        #expect(page.hasInfo)
        #expect(page.canToggle)
        #expect(!page.isEnabled)
        #expect(page.stateText == "off")
        #expect(page.stateLevel == .normal)
        #expect(page.versionText == "3.7.5 (downloaded when shared memory is turned on)")
        #expect(!page.hasAddress)
        #expect(page.error == nil)
        #expect(!page.isDownloading)
        #expect(!page.canRetry)
        #expect(!page.showsImport)
    }

    @Test func aRunningStoreShowsItsFactsAndKeepsItsSizeWhenAChangeBringsNone() {
        let page = page()

        page.show(Self.running)

        #expect(page.isEnabled)
        #expect(page.stateText == "running")
        #expect(page.versionText == "3.7.5")
        #expect(page.programText == Self.running.executable)
        #expect(page.dataFolderText == Self.running.dataFolder)
        #expect(page.sizeText == "1.2 MB")
        #expect(page.addressText == "http://127.0.0.1:49374")
        #expect(page.showsImport)

        page.show(MemoryInfo(version: "3.7.5", enabled: true, state: .running, installed: true,
                             url: "http://127.0.0.1:49374"))

        #expect(page.sizeText == "1.2 MB")
    }

    @Test func aDownloadShowsHowFarItIs() {
        let page = page()

        page.show(MemoryInfo(version: "3.7.5", enabled: true, state: .downloading, downloadedBytes: 12_000_000,
                             downloadBytes: 30_000_000))

        #expect(page.isDownloading)
        #expect(page.stateText == "downloading, 12 MB of 30 MB")
        #expect(page.stateLevel == .busy)
        #expect(page.progress == 0.4)

        page.show(MemoryInfo(version: "3.7.5", enabled: true, state: .downloading))

        #expect(page.stateText == "downloading")
        #expect(page.progress == 0)
    }

    @Test func aFailureIsWordedWithTheSystemsOwnWordsAndCanBeTriedAgain() async {
        let page = page()

        page.show(MemoryInfo(version: "3.7.5", enabled: true, state: .failed, problem: .download,
                             error: " connection reset "))

        #expect(page.stateText == "not running")
        #expect(page.stateLevel == .critical)
        #expect(page.error == Texts.english.memoryProblemDownload + " connection reset")
        #expect(page.canRetry)

        await page.setEnabled(true)

        #expect(actions.asked == [true])
        #expect(page.error == nil)
        #expect(page.isDownloading)
        #expect(!page.canRetry)
    }

    @Test func theSwitchSavesAtOnceAndARefusalIsToldOnThePage() async {
        let page = page()
        await page.read()
        #expect(page.hasInfo)

        await page.setEnabled(true)

        #expect(page.isEnabled)
        #expect(page.canToggle)

        actions.answer = { _ in nil }
        await page.setEnabled(false)

        #expect(actions.asked == [true, false])
        #expect(page.isEnabled)
        #expect(page.error?.hasPrefix(Texts.english.actionError + ": ") == true)
        #expect(page.canToggle)
    }

    @Test func aReadThatFailsIsToldAndTheLanguageRewordsTheFacts() async {
        let page = page()
        actions.info = nil

        await page.read()

        #expect(!page.hasInfo)
        #expect(page.error?.hasPrefix(Texts.english.actionError + ": ") == true)

        page.show(Self.running)
        page.showTexts(.russian)

        #expect(page.stateText == Texts.russian.memoryStateRunning)
        #expect(page.error == nil)
    }

    @Test func cleanAllIsOfferedForAnInstalledStoreEmptiesItAndForgetsWhatWasFound() async {
        let model = MemoryModel(actions: actions, texts: .english)
        model.show(MemoryInfo(version: "3.7.5"))
        #expect(!model.showsClean)
        model.show(MemoryInfo(version: "3.7.5", enabled: true, state: .running, installed: true, dataBytes: 1_200_000))
        #expect(model.showsClean && model.canClean)
        actions.groups = [MemoryImportGroup(agent: .claude, project: "acme-site", type: "feedback", notes: 3, new: 2)]
        await model.importer.find()
        #expect(model.importer.hasRows)

        await model.clean()

        #expect(actions.cleans == 1)
        #expect(model.cleaned == "The shared memory is empty.")
        #expect(!model.importer.hasRows)
        #expect(model.canClean)

        actions.cleanedInfo = nil
        await model.clean()

        // A no to the question: nothing is told.
        #expect(model.cleaned == nil)
        #expect(model.error == nil)

        actions.cleanRefused = true
        await model.clean()

        #expect(model.cleaned == nil)
        #expect(model.error?.contains("the store's data was not removed") == true)
    }

    @Test func theImportSheetReadsTheFoldersAsItOpensImportsAndBackGoesToChoose() async throws {
        let page = page()
        var opened: (any SettingsSheet)?
        page.openSheet = { opened = $0 }
        actions.groups = [MemoryImportGroup(agent: .claude, project: "acme-site", type: "feedback", notes: 3, new: 2)]
        page.openImport()
        #expect(opened == nil)

        page.show(Self.running)
        page.openImport()
        let sheet = try #require(opened as? MemoryImportSheet)
        #expect(sheet.cardId == "memory-import-sheet" && sheet.steps.map(\.key) == ["Find", "Choose", "Import"])
        for _ in 0..<200 where sheet.step != .choose {
            try? await Task.sleep(for: .milliseconds(10))
        }
        #expect(sheet.step == .choose && sheet.primaryId == "memory-import-run" && !sheet.canPrimary)
        #expect(sheet.closeText == Texts.english.cancel)

        page.importer.toggle("memory-import:claude:acme-site:feedback")
        sheet.primary()
        #expect(sheet.step == .importing)
        for _ in 0..<200 where page.importer.done == nil {
            try? await Task.sleep(for: .milliseconds(10))
        }
        #expect(sheet.canGoBack && sheet.primaryText == nil && sheet.closeText == Texts.english.close)
        sheet.back()
        #expect(sheet.step == .choose)

        var closed = 0
        sheet.onClose = { closed += 1 }
        page.show(MemoryInfo(version: "3.7.5", installed: true))
        #expect(closed == 1)
    }

    @Test func nothingFoundEndsTheImportSheetOnFindWithClose() async throws {
        let page = page()
        var opened: (any SettingsSheet)?
        page.openSheet = { opened = $0 }
        actions.groups = []
        page.show(Self.running)
        page.openImport()
        let sheet = try #require(opened as? MemoryImportSheet)
        for _ in 0..<200 where !page.importer.showsNone {
            try? await Task.sleep(for: .milliseconds(10))
        }
        #expect(sheet.step == .find && sheet.primaryText == nil && sheet.closeText == Texts.english.close)
    }

    @Test func aStoreThatStopsForgetsWhatTheImportFound() async {
        let page = page()
        actions.groups = [MemoryImportGroup(agent: .claude, project: "acme-site", type: "feedback", notes: 3, new: 2)]
        page.show(Self.running)
        await page.importer.find()
        #expect(page.importer.hasRows)

        page.show(MemoryInfo(version: "3.7.5", installed: true))

        #expect(!page.showsImport)
        #expect(!page.importer.hasRows)
        #expect(!page.importer.showsNone)
    }
}

/// The Memory page's import of Claude Code's notes (the Windows client's MemoryImportViewModelTests).
@MainActor
struct MemoryImportModelTests {
    private static let feedback = MemoryImportGroup(agent: .claude, project: "acme-site", type: "feedback", notes: 3, new: 2)
    private static let project = MemoryImportGroup(agent: .claude, project: "acme-site", type: "project", notes: 5, new: 5)

    private let actions = FakeMemoryActions()

    private func importer() -> MemoryImportModel {
        MemoryImportModel(actions: actions, texts: .english)
    }

    @Test func anotherAgentsNotesAboutNoProjectReadAsForAllProjectsAndAreChosenWithTheirAgent() async {
        let handbook = MemoryImportGroup(agent: .codex, project: MemoryImportGroup.allProjects, type: "handbook",
                                         notes: 1, new: 1)
        let knowledge = MemoryImportGroup(agent: .antigravity, project: MemoryImportGroup.allProjects,
                                          type: "knowledge", notes: 2, new: 0)
        actions.groups = [Self.feedback, handbook, knowledge]
        let importer = importer()
        await importer.find()

        #expect(importer.rows.map(\.id) == ["memory-import:claude:acme-site:feedback",
                                            "memory-import:codex:_global:handbook",
                                            "memory-import:antigravity:_global:knowledge"])
        #expect(importer.rows[1].text == "Codex · all projects · handbook · notes: 1, new: 1")
        #expect(importer.rows[2].text == "Antigravity · all projects · knowledge · notes: 2, new: 0")

        importer.toggle("memory-import:codex:_global:handbook")
        await importer.importTicked()

        #expect(actions.chosen == [[MemoryImportChoice(agent: .codex, project: "_global", type: "handbook")]])
    }

    @Test func theFilterShowsTheRowsThatHoldEveryWordAndKeepsTheTicksOfTheHiddenOnes() async {
        let handbook = MemoryImportGroup(agent: .codex, project: MemoryImportGroup.allProjects, type: "handbook",
                                         notes: 1, new: 1)
        actions.groups = [Self.feedback, Self.project, handbook]
        let importer = importer()
        await importer.find()
        #expect(importer.visibleRows == importer.rows)
        #expect(importer.ticked == "Ticked: 0 of 3")

        importer.toggle("memory-import:codex:_global:handbook")
        importer.filter = "  ACME  project "

        #expect(importer.visibleRows.map(\.id) == ["memory-import:claude:acme-site:project"])
        #expect(!importer.showsNoMatch)
        #expect(importer.ticked == "Ticked: 1 of 3")
        #expect(importer.canImport)

        importer.filter = "nothing-like-it"

        #expect(importer.visibleRows.isEmpty)
        #expect(importer.showsNoMatch)
        #expect(!importer.canSelectAll)

        importer.filter = ""

        #expect(importer.visibleRows.count == 3)
        #expect(importer.rows[2].isChecked)
    }

    @Test func selectAllTicksTheShownRowsAndThenReadsClearSelection() async {
        let handbook = MemoryImportGroup(agent: .codex, project: MemoryImportGroup.allProjects, type: "handbook",
                                         notes: 1, new: 1)
        actions.groups = [Self.feedback, Self.project, handbook]
        let importer = importer()
        #expect(!importer.canSelectAll)
        await importer.find()
        #expect(importer.selectAllText == "Select all")

        importer.filter = "claude"
        importer.selectAll()

        #expect(importer.rows.map(\.isChecked) == [true, true, false])
        #expect(importer.selectAllText == "Clear selection")
        #expect(importer.ticked == "Ticked: 2 of 3")

        importer.filter = ""

        // One shown row is not ticked: the button selects again.
        #expect(importer.selectAllText == "Select all")

        importer.selectAll()
        importer.selectAll()

        #expect(importer.rows.allSatisfy { !$0.isChecked })
        #expect(!importer.canImport)
    }

    @Test func lookingListsTheGroupsUntickedAndImportWaitsForATick() async {
        actions.groups = [Self.feedback, Self.project]
        let importer = importer()
        #expect(!importer.hasRows)
        #expect(!importer.showsNone)

        await importer.find()

        #expect(importer.rows.map(\.id) == ["memory-import:claude:acme-site:feedback", "memory-import:claude:acme-site:project"])
        #expect(importer.rows[0].text == "Claude · acme-site · feedback · notes: 3, new: 2")
        #expect(importer.rows.allSatisfy { !$0.isChecked })
        #expect(!importer.canImport)
        #expect(!importer.showsNone)

        importer.toggle("memory-import:claude:acme-site:project")

        #expect(importer.canImport)
    }

    @Test func foldersWithoutNotesSaySo() async {
        let importer = importer()

        await importer.find()

        #expect(importer.showsNone)
        #expect(!importer.hasRows)
        #expect(importer.error == nil)
    }

    @Test func importSendsTheTickedGroupsSaysWhatWasWrittenAndReadsAgain() async {
        actions.groups = [Self.feedback, Self.project]
        actions.imported = MemoryImportResult(written: 2, unchanged: 1, failed: 0)
        let importer = importer()
        await importer.find()
        importer.toggle("memory-import:claude:acme-site:feedback")
        actions.groups = [MemoryImportGroup(agent: .claude, project: "acme-site", type: "feedback", notes: 3, new: 0), Self.project]

        await importer.importTicked()

        #expect(actions.chosen == [[MemoryImportChoice(agent: .claude, project: "acme-site", type: "feedback")]])
        #expect(importer.done == "Imported: written 2, unchanged 1.")
        #expect(importer.error == nil)
        #expect(importer.rows[0].text == "Claude · acme-site · feedback · notes: 3, new: 0")
        #expect(importer.rows.allSatisfy { !$0.isChecked })
        #expect(!importer.canImport)
    }

    @Test func notesTheStoreDidNotTakeAreNamedBesideWhatWasWritten() async {
        actions.groups = [Self.feedback]
        actions.imported = MemoryImportResult(written: 1, unchanged: 0, failed: 2, error: "the page is too large")
        let importer = importer()
        await importer.find()
        importer.toggle("memory-import:claude:acme-site:feedback")

        await importer.importTicked()

        #expect(importer.done == "Imported: written 1, unchanged 0.")
        #expect(importer.error == "The store did not take 2: the page is too large")
    }

    @Test func anImportWhoseSecondReadFailsIsStillToldAndFollowsTheLanguage() async {
        actions.groups = [Self.feedback]
        actions.imported = MemoryImportResult(written: 3, unchanged: 0, failed: 0)
        let importer = importer()
        await importer.find()
        importer.toggle("memory-import:claude:acme-site:feedback")
        actions.groups = nil

        await importer.importTicked()

        #expect(importer.done == "Imported: written 3, unchanged 0.")
        #expect(importer.error?.hasPrefix(Texts.english.actionError + ": ") == true)
        #expect(importer.canFind)

        importer.showTexts(.russian)

        #expect(importer.done == Texts.format(Texts.russian.memoryImportDone, 3, 0))
    }

    @Test func aRefusalShowsAsAnErrorAndKeepsTheRows() async {
        actions.groups = [Self.feedback]
        let importer = importer()
        await importer.find()
        importer.toggle("memory-import:claude:acme-site:feedback")
        actions.imported = nil

        await importer.importTicked()

        #expect(importer.error?.hasPrefix(Texts.english.actionError + ": ") == true)
        #expect(importer.done == nil)
        #expect(importer.rows.map(\.isChecked) == [true])
        #expect(importer.canFind)
    }

    @Test func aNewLanguageKeepsTheTicksAndAStoppedStoreForgetsWhatWasFound() async {
        actions.groups = [Self.feedback, Self.project]
        let importer = importer()
        await importer.find()
        importer.toggle("memory-import:claude:acme-site:project")

        importer.showTexts(.russian)

        #expect(importer.rows[1].text == Texts.format(Texts.russian.memoryImportGroup, "Claude", "acme-site", "project", 5, 5))
        #expect(importer.rows.map(\.isChecked) == [false, true])

        importer.reset()

        #expect(!importer.hasRows)
        #expect(!importer.showsNone)
        #expect(!importer.canImport)
    }
}

/// A server's shared memory line on Settings › Machines (the Windows client's MachineHelpersTests).
@MainActor
struct MachineMemoryTextTests {
    private func server(_ memory: MachineMemory?) -> Machine {
        Machine(id: "build-server", name: "build box",
                endpoint: SshEndpoint(address: "203.0.113.10", port: 22, user: "agents-toolkit"), memory: memory)
    }

    @Test func aServersMemoryReadsAsItsLinkStands() {
        let texts = Texts.english

        #expect(MachineStates.memoryText(Machine(id: MachineIds.local, name: "workstation"), texts) == "—")
        #expect(MachineStates.memoryText(server(nil), texts) == "—")
        #expect(MachineStates.memoryText(server(MachineMemory()), texts) == "not set up")
        #expect(MachineStates.memoryText(server(MachineMemory(version: "3.7.5")), texts) == "not connected")
        #expect(MachineStates.memoryText(server(MachineMemory(version: "3.7.5", connected: true)), texts)
            == "linked, but the store does not answer through the connection")
        #expect(MachineStates.memoryText(server(MachineMemory(version: "3.7.5", connected: true, reachable: true)), texts)
            == "connected (store 3.7.5)")
        #expect(MachineStates.memoryText(server(MachineMemory(error: "the upload was cut short")), texts)
            == "not set up. the upload was cut short")
    }
}
