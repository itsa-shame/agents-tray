import AgentsToolkitProtocol
import Foundation
import Observation

/// An entry of the change open in the history's sheet: what happened to it and its diff.
public struct ToolkitEntryRow: Sendable, Hashable, Identifiable {
    /// `kind/name`, as the backend names it.
    public let key: String
    /// "skill review — changed".
    public let title: String
    public let canRestore: Bool
    /// An undo of the change puts this entry back.
    public let inUndo: Bool
    public let lines: [ToolkitDiffRow]
    public var isSelected = false

    /// `toolkit-change-entry:<kind>/<name>`.
    public var id: String { "toolkit-change-entry:\(key)" }
}

/// The toolkit's history in a sheet (docs/toolkit-history/PLAN.md; the Windows client's ToolkitHistorySheetViewModel):
/// the changes, newest first, a page at a time; the chosen change's entries and the chosen entry's diff. Restore this
/// version puts the entry's value after the change back; the sheet's action undoes the whole change (what it leaves is
/// said first). Only this entry narrows the list to the chosen entry's changes.
@MainActor
@Observable
public final class ToolkitHistorySheet: SettingsSheet {
    /// The changes a page asks for.
    public static let pageSize = 50

    public private(set) var records: [ToolkitHistoryRow] = []
    public private(set) var entries: [ToolkitEntryRow] = []
    public private(set) var undoText = ""
    /// What the last restore or undo did.
    public private(set) var note: String?
    public private(set) var error: String?
    public var onClose: (() -> Void)?
    /// The change to open first; the newest when nil or not on the first page.
    let initial: String?
    private let model: ToolkitModel
    private var change: ToolkitChangeInfo?
    private var key: String?
    private var next: String?
    private var loaded = false
    private var working: String?
    private var opens = 0
    private var closed = false
    private var texts: Texts { model.texts }

    init(model: ToolkitModel, initial: String? = nil) {
        self.model = model
        self.initial = initial
    }

    public var id: String { "toolkit-history" }
    public var title: String { texts.toolkitHistoryTitle }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }
    public var primaryText: String? { change == nil ? nil : texts.toolkitHistoryUndo }
    public var primaryId: String { "toolkit-undo" }
    public var canPrimary: Bool { working == nil && change?.canUndo == true }
    public var closeText: String { texts.close }
    public var busyText: String? { working }

    public var hasMore: Bool { next != nil }
    public var hasFilter: Bool { key != nil }
    /// "Changes of skill review" while the list is narrowed to one entry.
    public var filterText: String { key.map { Texts.format(texts.toolkitHistoryFilter, texts.toolkitKeyText($0)) } ?? "" }
    public var hasChange: Bool { change != nil }
    public var lines: [ToolkitDiffRow] { entries.first(where: \.isSelected)?.lines ?? [] }
    public var showsSelectHint: Bool { change == nil && !records.isEmpty }
    public var showsEmpty: Bool { loaded && records.isEmpty }
    public var canRestore: Bool { working == nil && entries.first(where: \.isSelected)?.canRestore == true }
    public var canNarrow: Bool { key == nil && entries.contains(where: \.isSelected) }

    /// The sheet is shown: the first page, then the change to open; nothing is opened when the page was refused.
    func start() async {
        guard await load(before: nil, keep: false) else { return }
        let first = initial.flatMap { id in records.contains { $0.recordId == id } ? id : nil } ?? records.first?.recordId
        if let first { _ = await open(first) }
    }

    /// A page as the backend answered it (the screenshots' made-up history).
    public func showPage(_ page: ToolkitHistoryPageInfo, keep: Bool = false) {
        let rows = page.records.map { ToolkitHistoryRow(texts: texts, record: $0, folderName: model.folderName) }
        records = (keep ? records + rows : rows).map { row in
            var row = row
            row.isSelected = row.recordId == change?.record.id
            return row
        }
        next = page.next
        loaded = true
    }

    /// A change as the backend answered it: its entries, and the diff of the entry chosen before, else the first.
    public func showChange(_ next: ToolkitChangeInfo) {
        let chosen = entries.first(where: \.isSelected)?.key
        change = next
        records = records.map { row in
            var row = row
            row.isSelected = row.recordId == next.record.id
            return row
        }
        var rows = next.entries.map { entry in
            ToolkitEntryRow(key: "\(entry.kind.rawValue)/\(entry.name)",
                            title: texts.toolkitHistoryEntry(entry.kind, entry.name, entry.change),
                            canRestore: entry.canRestore, inUndo: entry.inUndo, lines: texts.toolkitDiffRows(entry.texts))
        }
        let selected = rows.firstIndex { $0.key == chosen } ?? (rows.isEmpty ? nil : 0)
        if let selected { rows[selected].isSelected = true }
        entries = rows
        undoText = undo(next)
    }

    /// A change in the list chosen.
    public func choose(_ recordId: String) {
        Task { _ = await open(recordId) }
    }

    /// An entry of the open change chosen: its diff shows.
    public func chooseEntry(_ key: String) {
        entries = entries.map { row in
            var row = row
            row.isSelected = row.key == key
            return row
        }
    }

    public func more() {
        guard let next else { return }
        Task { _ = await load(before: next, keep: true) }
    }

    /// Only this entry, or (nil) All entries: the list again, the same change open when it is still in it.
    public func narrow(_ entry: String?) {
        let opened = change?.record.id
        key = entry
        Task {
            guard await load(before: nil, keep: false), let opened, records.contains(where: { $0.recordId == opened }) else {
                return
            }
            _ = await open(opened)
        }
    }

    public func restore() {
        guard let change, let entry = entries.first(where: \.isSelected), entry.canRestore else { return }
        note = nil
        Task {
            let done = await run(texts.toolkitHistoryWriting) {
                _ = try await self.model.actions.restoreToolkit(id: change.record.id, key: entry.key)
                self.note = self.texts.toolkitHistoryRestored
            }
            if done { await reload(change.record.id) }
        }
    }

    public func back() {}

    /// Undo this change.
    public func primary() {
        guard canPrimary, let change else { return }
        note = nil
        Task {
            let done = await run(texts.toolkitHistoryWriting) {
                let result = try await self.model.actions.undoToolkit(id: change.record.id)
                self.note = result.left.isEmpty
                    ? self.texts.toolkitHistoryUndone
                    : Texts.format(self.texts.toolkitHistoryUndoneLeft,
                                   result.left.map { self.texts.toolkitKeyText($0) }.joined(separator: ", "))
            }
            if done { await reload(change.record.id) }
        }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }

    private func load(before: String?, keep: Bool) async -> Bool {
        await run(texts.toolkitHistoryReading) {
            let page = try await self.model.actions.toolkitHistory(before: before, limit: Self.pageSize, key: self.key)
            self.showPage(page, keep: keep)
        }
    }

    /// The change opened; an answer that comes after another change was asked for is dropped.
    private func open(_ recordId: String) async -> Bool {
        opens += 1
        let ticket = opens
        return await run(texts.toolkitHistoryReading) {
            let change = try await self.model.actions.toolkitChange(id: recordId)
            if ticket == self.opens { self.showChange(change) }
        }
    }

    /// After a restore or an undo: the first page again (with the new change), the same change open.
    private func reload(_ recordId: String) async {
        if await load(before: nil, keep: false) { _ = await open(recordId) }
    }

    private func undo(_ change: ToolkitChangeInfo) -> String {
        guard change.canUndo else { return "" }
        func names(_ inUndo: Bool) -> String {
            change.entries.filter { $0.inUndo == inUndo }.map { texts.toolkitEntry($0.kind, $0.name) }
                .joined(separator: ", ")
        }
        let takes = Texts.format(texts.toolkitHistoryUndoTakes, names(true))
        let leaves = names(false)
        return leaves.isEmpty ? takes : takes + "\n" + Texts.format(texts.toolkitHistoryUndoLeaves, leaves)
    }

    /// A call with its busy words; a refusal shows under the sheet. Whether the call went through.
    private func run(_ busy: String, _ call: () async throws -> Void) async -> Bool {
        working = busy
        error = nil
        defer { working = nil }
        do {
            try await call()
            return true
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
            return false
        }
    }
}

/// Clear history…: what clearing forgets and what stays, and the action (docs/toolkit-history/PLAN.md, H-U1).
@MainActor
@Observable
public final class ToolkitClearSheet: SettingsSheet {
    public private(set) var error: String?
    public var onClose: (() -> Void)?
    private let model: ToolkitModel
    private var working = false
    private var closed = false
    private var texts: Texts { model.texts }

    init(model: ToolkitModel) {
        self.model = model
    }

    public var id: String { "toolkit-clear" }
    public var title: String { texts.toolkitClearTitle }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }
    public var primaryText: String? { texts.toolkitClearButton }
    public var primaryId: String { "toolkit-clear-history" }
    public var canPrimary: Bool { !working }
    public var closeText: String { texts.cancel }
    public var busyText: String? { nil }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        working = true
        Task {
            defer { working = false }
            do {
                model.show(try await model.actions.clearToolkitHistory())
                close()
            } catch {
                self.error = "\(texts.actionError): \(error.localizedDescription)"
            }
        }
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }
}
