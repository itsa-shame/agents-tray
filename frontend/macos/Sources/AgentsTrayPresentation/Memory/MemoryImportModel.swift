import AgentsTrayProtocol
import Foundation
import Observation

/// One check box of the import of Claude Code's notes: the notes of one type in one project. None is ticked at
/// first: old notes are a point in time, and what goes into every agent's memory is chosen.
public struct MemoryImportRow: Sendable, Hashable, Identifiable {
    public let group: MemoryImportGroup
    /// "Claude · acme-site · feedback · notes: 3, new: 2".
    public let text: String
    public var isChecked = false

    /// The row's control id: `memory-import:<agent>:<project>:<type>`.
    public var id: String { "memory-import:\(group.agent.rawValue):\(group.project):\(group.type)" }
}

/// The Memory page's import of Claude Code's own notes (docs/shared-memory/PLAN.md, decision 11): Look for notes reads
/// what the Claude folders of this computer hold, by project and type with how many are new; the ticked groups are
/// imported, and the line under them says what was written. Shown while the store runs (the Windows client's
/// MemoryImportViewModel).
@MainActor
@Observable
public final class MemoryImportModel {
    public private(set) var texts: Texts
    public private(set) var rows: [MemoryImportRow] = []
    /// What the last import did; nil before one.
    public private(set) var done: String?
    /// Why the notes could not be read or written; nil otherwise.
    public private(set) var error: String?

    var busy = false
    /// The folders were read at least once since the store started.
    var found = false
    var groups: [MemoryImportGroup] = []
    var result: MemoryImportResult?
    let actions: any MemoryActions

    public init(actions: any MemoryActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
    }

    public var hasRows: Bool { !rows.isEmpty }

    /// The folders were read and hold no note.
    public var showsNone: Bool { found && !hasRows }

    public var canFind: Bool { !busy }

    /// Something is ticked and nothing is on its way.
    public var canImport: Bool { !busy && rows.contains { $0.isChecked } }

    /// The language changed: the rows and the last import's line in it, the ticks kept.
    public func showTexts(_ next: Texts) {
        texts = next
        let ticked = Set(rows.filter(\.isChecked).map(\.id))
        rows = groups.map(row).map { row in
            var kept = row
            kept.isChecked = ticked.contains(row.id)
            return kept
        }
        if done != nil { showResult() }
    }

    /// The store stopped: what was found is forgotten.
    public func reset() {
        found = false
        groups = []
        result = nil
        rows = []
        done = nil
        error = nil
    }

    public func toggle(_ id: String) {
        guard let index = rows.firstIndex(where: { $0.id == id }) else { return }
        rows[index].isChecked.toggle()
    }

    /// Reads what Claude Code's folders hold.
    public func find() async {
        guard !busy else { return }
        busy = true
        error = nil
        done = nil
        result = nil
        defer { busy = false }
        do {
            groups = try await actions.memoryImportPreview()
            found = true
            rows = groups.map(row)
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// Imports the ticked groups, then reads the folders again: what was new is not any more.
    public func importTicked() async {
        guard canImport else { return }
        let chosen = rows.filter(\.isChecked).map { MemoryImportChoice(agent: $0.group.agent, project: $0.group.project, type: $0.group.type) }
        busy = true
        error = nil
        done = nil
        result = nil
        defer {
            // After the rows: the line shows beside the counts it changed. An import whose second read failed is
            // still told.
            showResult()
            busy = false
        }
        do {
            result = try await actions.importMemory(chosen)
            groups = try await actions.memoryImportPreview()
            rows = groups.map(row)
        } catch {
            self.error = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// The last import in words: what was written, and what the store did not take.
    private func showResult() {
        guard let result else { return }
        done = Texts.format(texts.memoryImportDone, result.written, result.unchanged)
        if result.failed > 0 { error = Texts.format(texts.memoryImportFailed, result.failed, result.error ?? "") }
    }

    private func row(_ group: MemoryImportGroup) -> MemoryImportRow {
        // Notes that are about no project are worded, not shown by the store's name for them.
        let project = group.project == MemoryImportGroup.allProjects ? texts.memoryImportAllProjects : group.project
        return MemoryImportRow(group: group,
                               text: Texts.format(texts.memoryImportGroup, group.agent.displayName, project, group.type,
                                                  group.notes, group.new))
    }
}
