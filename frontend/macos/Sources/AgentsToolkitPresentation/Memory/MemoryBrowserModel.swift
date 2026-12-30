import AgentsToolkitProtocol
import Foundation
import Observation

/// The memory browser's window (docs/memory-browser/PLAN.md; the Windows client's MemoryBrowserViewModel): every page of
/// the shared memory with who added and last changed it and when; a search in the pages' titles and texts, filters by
/// project, kind and writer, an order; the chosen page (`open`). The list is read when the window opens or gets the
/// focus and on Refresh; the search is the backend's, the filters and the order work on what was read.
@MainActor
@Observable
public final class MemoryBrowserModel {
    /// How long after the last key the search starts.
    static let typingPause = Duration.milliseconds(250)

    public private(set) var texts: Texts
    public private(set) var rows: [MemoryPageRow] = []
    public private(set) var filter = MemoryFilter()
    public private(set) var sort = MemorySort.changed
    /// The largest first: the newest, or Z to A.
    public private(set) var isDescending = MemorySort.changed.startsDescending
    public private(set) var error: String?
    /// The chosen page.
    public let open: MemoryPageModel

    /// The search's words; the list follows a moment after the last key.
    public var query = "" {
        didSet {
            guard query != oldValue else { return }
            let typed = query
            Task { await search(typed) }
        }
    }

    private let actions: any MemoryBrowserActions
    private let pause: @MainActor () async -> Void
    private var pages: [MemoryPageInfo] = []
    private var hasRead = false
    private var total = 0
    private var upkeep = 0
    private var ticket = 0

    public convenience init(actions: any MemoryBrowserActions, texts: Texts) {
        self.init(actions: actions, texts: texts, pause: { try? await Task.sleep(for: Self.typingPause) })
    }

    init(actions: any MemoryBrowserActions, texts: Texts, pause: @escaping @MainActor () async -> Void) {
        self.actions = actions
        self.texts = texts
        self.pause = pause
        open = MemoryPageModel(actions: actions, texts: texts)
        open.onSaved = { [weak self] in await self?.showSaved() }
    }

    /// What the boxes' options come from: the store's own reports only while they are shown.
    private var listed: [MemoryPageInfo] { filter.upkeep ? pages : pages.filter { !MemoryPageList.isUpkeep($0) } }

    public var projects: [(value: String, text: String)] {
        options(texts.memoryBrowserAllProjects, listed.map(\.project), filter.project, texts.memoryProject)
    }

    public var kinds: [(value: String, text: String)] {
        options(texts.memoryBrowserAllKinds, listed.map(\.kind), filter.kind, texts.memoryKind)
    }

    public var writers: [(value: String, text: String)] {
        let writers = Set(listed.flatMap { [$0.addedBy, $0.changedBy] })
        return options(texts.memoryBrowserAllWriters, writers.map(actions.memoryWriterName), filter.writer) { $0 }
    }

    public var sorts: [(value: String, text: String)] {
        MemorySort.allCases.map { sort in
            let text = switch sort {
            case .changed: texts.memorySortChanged
            case .added: texts.memorySortAdded
            case .title: texts.memorySortTitle
            case .project: texts.memorySortProject
            case .writer: texts.memorySortWriter
            }
            return (sort.rawValue, text)
        }
    }

    /// What a click on the direction's button would do.
    public var directionTip: String { isDescending ? texts.memoryBrowserAscending : texts.memoryBrowserDescending }

    /// "12 of 412 pages"; the store's own reports count only while they are shown.
    public var countText: String {
        hasRead ? Texts.format(texts.memoryBrowserCount, rows.count, filter.upkeep ? total : total - upkeep) : ""
    }

    /// Read, and nothing to list: the memory is empty, or nothing matches; nil otherwise.
    public var emptyText: String? {
        guard hasRead, rows.isEmpty, error == nil else { return nil }
        return total == 0 && query.isEmpty ? texts.memoryBrowserEmpty : texts.memoryBrowserNoMatch
    }

    public func isSelected(_ row: MemoryPageRow) -> Bool {
        open.page.map(row.page.isSamePage) ?? false
    }

    /// The pages for the present query read again; of several readings under way the last one's answer shows.
    public func read() async {
        ticket += 1
        let asked = ticket
        let words = query.trimmingCharacters(in: .whitespacesAndNewlines)
        do {
            let next = try await actions.memoryPages(words)
            if asked == ticket { await show(next, searched: !words.isEmpty) }
        } catch {
            if asked == ticket { self.error = "\(texts.actionError): \(error.localizedDescription)" }
        }
    }

    /// The language, a subscription's or a server's name changed.
    public func showTexts(_ next: Texts) {
        texts = next
        open.showTexts(next)
        showRows()
    }

    public func chooseProject(_ project: String) {
        filter.project = project
        showRows()
    }

    public func chooseKind(_ kind: String) {
        filter.kind = kind
        showRows()
    }

    public func chooseWriter(_ writer: String) {
        filter.writer = writer
        showRows()
    }

    /// Lists the store's own reports, or leaves them out again.
    public func toggleUpkeep() {
        filter.upkeep.toggle()
        showRows()
    }

    public func chooseSort(_ value: String) {
        guard let next = MemorySort(rawValue: value) else { return }
        sort = next
        isDescending = next.startsDescending
        showRows()
    }

    /// The other direction.
    public func turn() {
        isDescending.toggle()
        showRows()
    }

    public func choose(_ page: MemoryPageInfo) async {
        guard await mayLeave() else { return }
        await open.show(page)
    }

    /// Whether the open page may be left: nothing is being edited, or the user lets the edit go.
    public func mayLeave() async -> Bool {
        guard open.hasChanges else { return true }
        return await actions.dropMemoryEdit()
    }

    private func search(_ typed: String) async {
        await pause()
        if typed == query { await read() }
    }

    private func show(_ next: [MemoryPageInfo], searched: Bool) async {
        error = nil
        // A search's: how many there are in all stays as it was.
        if !searched {
            total = next.count
            upkeep = next.filter(MemoryPageList.isUpkeep).count
        }
        // The same again (the window got the focus back): the rows stay as they are.
        if hasRead, next == pages { return }
        hasRead = true
        pages = next
        showRows()
        // The open page was changed meanwhile: its new text and version are read, unless it is being edited.
        guard let opened = open.page, !open.isEditing,
              let now = rows.first(where: { $0.page.isSamePage(opened) })?.page, now.changed != opened.changed
        else { return }
        await open.show(now)
    }

    /// After a save: the list again, and the page with its new version, also when the search leaves it out now.
    private func showSaved() async {
        await read()
        guard let saved = open.page, !rows.contains(where: { $0.page.isSamePage(saved) }) else { return }
        do {
            let all = try await actions.memoryPages("")
            if open.page == saved, let now = all.first(where: { $0.isSamePage(saved) }) { await open.show(now) }
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    private func showRows() {
        var names: [MemoryWriter: String] = [:]
        func name(_ writer: MemoryWriter) -> String {
            if let known = names[writer] { return known }
            let name = actions.memoryWriterName(writer)
            names[writer] = name
            return name
        }
        rows = MemoryPageList.view(pages, filter: filter, sort: sort, descending: isDescending, writerName: name).map {
            let written = texts.memoryWhenAndWho($0.changed, name($0.changedBy))
            return MemoryPageRow(
                page: $0, place: "\(texts.memoryProject($0.project)) · \(texts.memoryKind($0.kind))",
                written: Texts.format($0.versions > 1 ? texts.memoryRowChanged : texts.memoryRowAdded, written))
        }
    }

    /// A box's options from the pages read; a chosen value nothing has now stays listed, so it can be seen.
    private func options(_ all: String, _ values: [String], _ chosen: String, _ text: (String) -> String)
        -> [(value: String, text: String)]
    {
        let known = Set(values + [chosen]).filter { !$0.isEmpty }.map { (value: $0, text: text($0)) }
        return [(value: "", text: all)] + known.sorted { $0.text.localizedCaseInsensitiveCompare($1.text) == .orderedAscending }
    }
}
