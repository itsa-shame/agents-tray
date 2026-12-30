import AgentsToolkitProtocol
import Foundation

/// What the memory browser asks of the app (docs/memory-browser/PLAN.md): the calls over the backend's `memory.*`. Each
/// throws when the backend refuses; the window words the refusal.
@MainActor
public protocol MemoryBrowserActions: AnyObject {
    /// The pages that match the query, every page for an empty one (`memory.pages`).
    func memoryPages(_ query: String) async throws -> [MemoryPageInfo]
    /// A page's text and versions (`memory.page`).
    func memoryPage(_ page: MemoryPageInfo) async throws -> MemoryPageText
    /// What a version changed (`memory.pageDiff`).
    func memoryPageDiff(_ page: MemoryPageInfo, versionId: String) async throws -> [MemoryDiffLine]
    /// The page's edited text over the version it was made from (`memory.savePage`).
    func saveMemoryPage(_ page: MemoryPageInfo, versionId: String, body: String) async throws -> MemorySaveOutcome
    /// Asks whether an edit that was not saved may be dropped.
    func dropMemoryEdit() async -> Bool
    /// Who wrote it, with the subscription's and the server's names as they are now.
    func memoryWriterName(_ writer: MemoryWriter) -> String
}

/// What the list is ordered by.
public enum MemorySort: String, CaseIterable, Sendable {
    case changed = "Changed"
    case added = "Added"
    case title = "Title"
    case project = "Project"
    /// Who changed the page last.
    case writer = "Writer"

    /// Whether the order starts with the largest: the newest first for a time, A to Z for a name.
    public var startsDescending: Bool { self == .changed || self == .added }
}

/// What the list is narrowed to; an empty value takes every page.
public struct MemoryFilter: Equatable, Sendable {
    public var project = ""
    public var kind = ""
    /// Who added or last changed the page, by the name shown.
    public var writer = ""
    /// The pages the store writes for itself (its reports) are listed too.
    public var upkeep = false

    public init() {}
}

/// A page in the list: its title, project and kind, when and by whom it was last changed.
public struct MemoryPageRow: Identifiable, Equatable {
    public let page: MemoryPageInfo
    /// "acme-site · fact".
    public let place: String
    /// "changed 25.12.2026 20:53 · Claude · Work"; "added …" for a page never changed since.
    public let written: String

    /// `memory-page:<project>/<path>`.
    public var id: String { "memory-page:\(page.project)/\(page.path)" }
}

/// A row over the open page's text: the page as it is now, or a version and what it changed.
public struct MemoryVersionRow: Identifiable, Equatable {
    /// The version whose change the row shows; nil for the page's present text.
    public let versionId: String?
    public let text: String

    /// `memory-version:<id>`; `memory-version:now` for the present text.
    public var id: String { "memory-version:\(versionId ?? "now")" }
}

/// A line of what a version changed, with its sign, or "…" for what is left out.
public struct MemoryDiffRow: Identifiable, Equatable {
    public let id: Int
    public let text: String
    public let isAdded: Bool
    public let isRemoved: Bool

    init(_ id: Int, _ line: MemoryDiffLine) {
        self.id = id
        isAdded = line.kind == .added
        isRemoved = line.kind == .removed
        text = switch line.kind {
        case .added: "+ \(line.text)"
        case .removed: "− \(line.text)"
        case .gap: "…"
        case .context: "  \(line.text)"
        }
    }
}

/// The browser's list (the Windows client's MemoryPageList).
enum MemoryPageList {
    static func view(_ pages: [MemoryPageInfo], filter: MemoryFilter, sort: MemorySort, descending: Bool,
                     writerName: (MemoryWriter) -> String) -> [MemoryPageInfo] {
        let kept = pages.filter { page in
            (filter.upkeep || !isUpkeep(page))
                && (filter.project.isEmpty || page.project == filter.project)
                && (filter.kind.isEmpty || page.kind == filter.kind)
                && (filter.writer.isEmpty || writerName(page.addedBy) == filter.writer
                    || writerName(page.changedBy) == filter.writer)
        }
        return kept.sorted { first, second in
            switch order(first, second, sort, writerName) {
            case .orderedAscending: return !descending
            case .orderedDescending: return descending
            case .orderedSame:
                // The last changed first, then a fixed order, so the list never shuffles.
                if first.changed != second.changed { return first.changed > second.changed }
                return (first.project, first.path) < (second.project, second.path)
            }
        }
    }

    /// A page the store writes for itself: its daily report on a project.
    static func isUpkeep(_ page: MemoryPageInfo) -> Bool { page.changedBy.kind == .store }

    private static func order(_ first: MemoryPageInfo, _ second: MemoryPageInfo, _ sort: MemorySort,
                              _ writerName: (MemoryWriter) -> String) -> ComparisonResult {
        switch sort {
        case .changed: first.changed.compare(second.changed)
        case .added: first.added.compare(second.added)
        case .title: first.title.localizedCaseInsensitiveCompare(second.title)
        case .project: first.project.localizedCaseInsensitiveCompare(second.project)
        case .writer: writerName(first.changedBy).localizedCaseInsensitiveCompare(writerName(second.changedBy))
        }
    }
}
