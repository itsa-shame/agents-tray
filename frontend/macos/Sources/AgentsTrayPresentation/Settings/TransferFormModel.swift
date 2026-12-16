import AgentsTrayProtocol
import Foundation
import Observation

/// A check box of the copy form: a kind of entry, ticked at first but for the instructions.
public struct TransferKindChoice: Sendable, Hashable, Identifiable {
    public let kind: TransferKind
    public let text: String
    public var isChecked: Bool

    /// The check box's control id: `transfer-kind:<kind>`.
    public var id: String { "transfer-kind:" + kind.rawValue }
}

/// The form under the subscriptions table that copies skills, rules, MCP servers and the instructions into a
/// subscription of another agent (docs/shared-memory/PLAN.md, T1 to T6): the target, the kinds to tick, what the
/// ticked kinds would write with what the target agent will not honour of each, Copy, then what it did. Nothing is
/// written before Copy (the Windows client's TransferEditor).
@MainActor
@Observable
public final class TransferFormModel {
    public private(set) var title = ""
    public private(set) var help = ""
    public private(set) var targets: [(value: String, text: String)] = []
    /// The chosen target's key; nil before one is chosen.
    public private(set) var selectedTarget: String?
    public private(set) var kinds: [TransferKindChoice] = []
    /// "added · skill review" and the notes under it: the ticked kinds' changes, or what the copy did.
    public private(set) var changes: [String] = []
    public private(set) var error: String?
    /// What the copy did; empty before it.
    public private(set) var done = ""
    public internal(set) var busy = false

    var all: [TransferChange] = []
    var lines: (TransferChange) -> [String] = { _ in [] }
    var loaded = false
    /// How many of the shown changes would be written (not left out).
    var written = 0
    var texts = Texts.english

    public init() {}

    public var changesText: String { changes.joined(separator: "\n") }

    public var hasChanges: Bool { !changes.isEmpty }

    /// The preview came, and the ticked kinds change nothing.
    public var showsNothing: Bool { loaded && !hasChanges && done.isEmpty }

    public var canApply: Bool { loaded && written > 0 && !busy && done.isEmpty }

    /// Cancel before the copy, Close after it.
    public var closeText: String { done.isEmpty ? texts.cancel : texts.close }

    public var chosen: [TransferKind] { kinds.filter(\.isChecked).map(\.kind) }

    /// The form opens for a source: its targets, none chosen.
    func open(texts: Texts, title: String, targets: [(value: String, text: String)]) {
        self.texts = texts
        selectedTarget = nil
        self.title = title
        help = ""
        self.targets = targets
        kinds = []
        clear()
    }

    /// A target was chosen: the help names it, the kinds are ticked afresh, the preview is awaited.
    func aim(_ target: String, help: String, kindName: (TransferKind) -> String) {
        selectedTarget = target
        self.help = help
        kinds = TransferKind.allCases.map {
            TransferKindChoice(kind: $0, text: kindName($0), isChecked: $0 != .instructions)
        }
        clear()
    }

    /// The preview of every kind; the ticked ones show.
    func show(_ preview: TransferReport, lines: @escaping (TransferChange) -> [String]) {
        all = preview.changes
        self.lines = lines
        loaded = true
        filter()
    }

    func fail(_ error: String) {
        self.error = error
    }

    /// The copy was made: what it wrote, and where what it replaced is.
    func finish(_ report: TransferReport) {
        error = nil
        changes = report.changes.flatMap(lines)
        let count = report.changes.filter { !$0.skipped }.count
        done = report.backupFolder.map { Texts.format(texts.transferDone, count, $0) }
            ?? Texts.format(texts.transferDoneNoBackup, count)
    }

    public func toggleKind(_ kind: TransferKind) {
        guard let index = kinds.firstIndex(where: { $0.kind == kind }) else { return }
        kinds[index].isChecked.toggle()
        filter()
    }

    private func clear() {
        all = []
        loaded = false
        written = 0
        error = nil
        done = ""
        changes = []
    }

    private func filter() {
        let ticked = Set(chosen)
        let shown = all.filter { ticked.contains($0.kind) }
        written = shown.filter { !$0.skipped }.count
        changes = shown.flatMap(lines)
    }
}
