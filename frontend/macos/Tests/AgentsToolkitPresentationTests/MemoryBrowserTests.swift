import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The memory browser (the Windows client's MemoryBrowserViewModelTests and MemoryPageEditTests): the list with who and
/// when, the search, the filters, the order, the open page, its versions and its edit.
@MainActor
struct MemoryBrowserTests {
    private static let day = Date(timeIntervalSince1970: 1_797_768_000)
    private static let claude = MemoryWriter(.agent, agent: .claude, accountId: "work", sessionId: "s1")
    private static let codex = MemoryWriter(.agent, agent: .codex, machineId: "build")
    private static let imported = MemoryWriter(.import, agent: .claude)

    private static let ports = page("site", "facts/ports.md", "Ports", "fact", 0, claude, changed: 3, by: codex)
    private static let style = page(MemoryImportGroup.allProjects, "imported/claude/a.md", "a style", "rule", 1, imported)
    private static let zone = page("api", "facts/zone.md", "Zone", "fact", 2, MemoryWriter())

    private let texts = Texts.for(.en)

    private static func page(_ project: String, _ path: String, _ title: String, _ kind: String, _ added: Double,
                             _ writer: MemoryWriter, changed: Double? = nil, by: MemoryWriter? = nil,
                             snippet: String? = nil) -> MemoryPageInfo {
        MemoryPageInfo(project: project, path: path, title: title, kind: kind, added: day + added * 86400,
                       addedBy: writer, changed: day + (changed ?? added) * 86400, changedBy: by ?? writer,
                       versions: changed == nil ? 1 : 2, snippet: snippet)
    }

    private func browser(_ actions: FakeMemoryBrowserActions) async -> MemoryBrowserModel {
        let model = MemoryBrowserModel(actions: actions, texts: texts, pause: {})
        await model.read()
        return model
    }

    private func titles(_ model: MemoryBrowserModel) -> [String] { model.rows.map(\.page.title) }

    @Test func theListShowsWhoWroteEachPageLastAndWhenTheNewestFirst() async {
        let model = await browser(FakeMemoryBrowserActions([Self.style, Self.ports, Self.zone]))

        #expect(titles(model) == ["Ports", "Zone", "a style"])
        #expect(model.rows[0].written.hasPrefix("changed ") && model.rows[0].written.hasSuffix(" · Codex · server build-box"))
        #expect(model.rows[1].written.hasPrefix("added ") && model.rows[1].written.hasSuffix(" · author not recorded"))
        #expect(model.rows[2].written.hasSuffix(" · import of Claude's notes"))
        #expect(model.rows[2].place == "all projects · rule")
        #expect(model.countText == "3 of 3 pages")
        #expect(model.emptyText == nil)
    }

    @Test func theStoresOwnReportsAreListedAndCountedOnlyWhenAskedFor() async {
        let report = Self.page("lab", "_lint/report.md", "Lint report", "lint-report", 5, MemoryWriter(.store))
        let model = await browser(FakeMemoryBrowserActions([Self.style, report, Self.ports]))
        #expect(titles(model) == ["Ports", "a style"] && model.countText == "2 of 2 pages")
        #expect(!model.projects.map(\.value).contains("lab"))

        model.toggleUpkeep()
        #expect(titles(model) == ["Lint report", "Ports", "a style"] && model.countText == "3 of 3 pages")
        #expect(model.projects.map(\.value).contains("lab"))

        model.toggleUpkeep()
        #expect(titles(model) == ["Ports", "a style"])
    }

    @Test func aSessionsSummaryIsEditedWithANoteOnWhatBecomesOfTheEdit() async {
        let summary = Self.page("site", "sessions/s1.md", "Fix the login", "session", 4, Self.claude)
        let model = await browser(FakeMemoryBrowserActions([summary, Self.ports]))
        await model.choose(summary)
        #expect(model.open.canEdit && !model.open.showsSessionNote)
        model.open.edit()
        #expect(model.open.showsSessionNote)
        model.open.endEdit()
        await model.choose(Self.ports)
        model.open.edit()
        #expect(!model.open.showsSessionNote)
    }

    @Test func theOrderFollowsTheChoiceAndItsDirection() async {
        let model = await browser(FakeMemoryBrowserActions([Self.style, Self.ports, Self.zone]))

        model.chooseSort("Title")
        #expect(titles(model) == ["a style", "Ports", "Zone"])
        model.turn()
        #expect(titles(model) == ["Zone", "Ports", "a style"])
        model.chooseSort("Added")
        #expect(model.isDescending && titles(model) == ["Zone", "a style", "Ports"])
        model.chooseSort("Project")
        #expect(titles(model) == ["a style", "Zone", "Ports"])
        model.chooseSort("Writer")
        #expect(titles(model) == ["Zone", "Ports", "a style"])
    }

    @Test func theFiltersNarrowByProjectTypeAndAnyoneWhoWroteThePage() async {
        let model = await browser(FakeMemoryBrowserActions([Self.style, Self.ports, Self.zone]))

        // Added by Claude, changed by Codex since: found under both.
        #expect(model.writers.map(\.text).contains("Claude · WORK"))
        model.chooseWriter("Claude · WORK")
        #expect(titles(model) == ["Ports"] && model.countText == "1 of 3 pages")
        model.chooseProject("api")
        #expect(model.emptyText == texts.memoryBrowserNoMatch)
        model.chooseWriter("")
        #expect(titles(model) == ["Zone"])
        model.chooseProject("")
        model.chooseKind("fact")
        #expect(titles(model) == ["Ports", "Zone"])
    }

    @Test func aSearchKeepsHowManyPagesThereAre() async {
        let actions = FakeMemoryBrowserActions([Self.ports, Self.style, Self.zone])
        let model = await browser(actions)
        actions.found = [Self.page("api", "facts/zone.md", "Zone", "fact", 2, MemoryWriter(), snippet: "the zone")]

        model.query = "zone "
        await model.read()

        #expect(actions.queries.last == "zone")
        #expect(model.rows.map(\.page.snippet) == ["the zone"] && model.countText == "1 of 3 pages")
    }

    @Test func aRefusalIsToldTheRowsStayAndTheNextReadingClearsIt() async {
        let actions = FakeMemoryBrowserActions([Self.zone])
        let model = await browser(actions)

        actions.refuses = true
        await model.read()
        #expect(model.error?.contains("the store is off") == true && model.rows.count == 1)

        actions.refuses = false
        actions.pages = []
        await model.read()
        #expect(model.error == nil && model.emptyText == texts.memoryBrowserEmpty)
    }

    @Test func aPageOpensWithItsFactsTextAndVersionsAndAVersionShowsWhatItChanged() async {
        let actions = FakeMemoryBrowserActions([Self.ports])
        actions.text = MemoryPageText(body: "The text", versions: [
            MemoryPageVersion(id: "v2", time: Self.ports.changed, writer: Self.codex),
            MemoryPageVersion(id: "v1", time: Self.ports.added, writer: Self.claude),
        ], versionId: "v2", canEdit: true)
        actions.diff = [MemoryDiffLine(.removed, "old"), MemoryDiffLine(.added, "new")]
        let model = await browser(actions)
        await model.choose(Self.ports)
        let open = model.open

        #expect(model.isSelected(model.rows[0]))
        #expect(open.addedText.hasSuffix(" · Claude · WORK") && open.changedText.hasSuffix(" · Codex · server build-box"))
        #expect(open.sessionText == "s1" && open.body == "The text" && open.isMarkdown)
        #expect(open.versions.map(\.id) == ["memory-version:now", "memory-version:v2", "memory-version:v1"])

        await open.showVersion("v2")
        #expect(open.showsDiff && !open.showsBody && open.diff.map(\.text) == ["− old", "+ new"])
        actions.diff = []
        await open.showVersion("v1")
        #expect(open.isDiffEmpty)
        await open.showVersion(nil)
        #expect(open.showsBody)
    }

    @Test func aSaveGoesOverTheVersionItWasMadeFrom() async {
        let actions = FakeMemoryBrowserActions([Self.ports])
        let model = await browser(actions)
        await model.choose(Self.ports)

        model.open.edit()
        #expect(model.open.isEditing && !model.open.canSave)
        model.open.draft = "9090"
        #expect(model.open.canSave)
        await model.open.save()

        #expect(actions.saves.map(\.0) == ["v1"] && actions.saves.map(\.1) == ["9090"])
        #expect(!model.open.isEditing && model.open.body == "9090" && actions.queries.count == 2)
    }

    @Test func aPageChangedMeanwhileKeepsTheEditAndMayBeSavedOver() async {
        let actions = FakeMemoryBrowserActions([Self.ports])
        let model = await browser(actions)
        await model.choose(Self.ports)
        model.open.edit()
        model.open.draft = "mine"
        actions.text = MemoryPageText(body: "theirs", versionId: "v2", canEdit: true)
        actions.present = "v2"

        await model.open.save()
        #expect(model.open.isConflict && model.open.error == texts.memoryEditConflict && model.open.draft == "mine")
        await model.open.saveOver()
        #expect(actions.saves.map(\.0) == ["v1", "v2"] && !model.open.isEditing)
    }

    @Test func anEditIsLeftOnlyWhenTheUserLetsItGoAndAReadingDoesNotTouchIt() async {
        let actions = FakeMemoryBrowserActions([Self.ports, Self.zone])
        let model = await browser(actions)
        await model.choose(Self.ports)
        model.open.edit()
        model.open.draft = "mine"

        await model.choose(Self.zone)
        #expect(actions.asked == 1 && model.open.page == Self.ports)
        actions.pages = [Self.page("site", "facts/ports.md", "Ports", "fact", 0, Self.claude, changed: 5), Self.zone]
        await model.read()
        #expect(model.open.isEditing && model.open.draft == "mine")

        actions.drops = true
        await model.choose(Self.zone)
        #expect(model.open.page == Self.zone && !model.open.isEditing)
    }

    @Test func aPageTheStoreWritesItselfOffersNoEdit() async {
        let actions = FakeMemoryBrowserActions([Self.ports])
        actions.text = MemoryPageText(body: "", versionId: "v1", canEdit: false)
        let model = await browser(actions)
        await model.choose(Self.ports)

        #expect(model.open.isReadOnly && !model.open.canEdit)
        model.open.edit()
        #expect(!model.open.isEditing)
    }

    @Test func aWriterIsWordedByWhatIsKnownOfIt() {
        let actions = FakeMemoryBrowserActions([])
        #expect(actions.memoryWriterName(MemoryWriter(.agent, agent: .claude, accountId: "gone")) == "Claude · gone")
        #expect(actions.memoryWriterName(MemoryWriter(.agent, machineId: "build")) == "Agent · server build-box")
        #expect(actions.memoryWriterName(MemoryWriter(.agent, agent: .codex)) == "Codex")
        #expect(actions.memoryWriterName(MemoryWriter(.store)) == "the store's upkeep")
        #expect(actions.memoryWriterName(MemoryWriter(.user)) == "you")
    }
}

@MainActor
private final class FakeMemoryBrowserActions: MemoryBrowserActions {
    var pages: [MemoryPageInfo]
    /// What a search finds.
    var found: [MemoryPageInfo] = []
    var text = MemoryPageText(body: "8080", versionId: "v1", canEdit: true)
    var diff: [MemoryDiffLine] = []
    /// The page's version in the store: a save over another one is a conflict.
    var present = "v1"
    var refuses = false
    var drops = false
    private(set) var asked = 0
    private(set) var queries: [String] = []
    private(set) var saves: [(String, String)] = []

    init(_ pages: [MemoryPageInfo]) {
        self.pages = pages
    }

    func memoryPages(_ query: String) async throws -> [MemoryPageInfo] {
        queries.append(query)
        if refuses { throw BackendError(.unavailable, "the store is off") }
        return query.isEmpty ? pages : found
    }

    func memoryPage(_ page: MemoryPageInfo) async throws -> MemoryPageText { text }

    func memoryPageDiff(_ page: MemoryPageInfo, versionId: String) async throws -> [MemoryDiffLine] { diff }

    func saveMemoryPage(_ page: MemoryPageInfo, versionId: String, body: String) async throws -> MemorySaveOutcome {
        saves.append((versionId, body))
        return versionId == present ? .saved : .conflict
    }

    func dropMemoryEdit() async -> Bool {
        asked += 1
        return drops
    }

    func memoryWriterName(_ writer: MemoryWriter) -> String {
        Texts.for(.en).memoryWriter(writer, account: { $0 == "gone" ? nil : $0.uppercased() }, machine: { "\($0)-box" })
    }
}
