// The shared toolkit's history (docs/protocol/types.md: ToolkitHistoryPageInfo and the types after it;
// docs/toolkit-history/PLAN.md), kept in step with C#'s AgentsToolkit.Domain.Toolkit by hand.

import Foundation

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryCause: what made a recorded change of the set.
public enum ToolkitHistoryCause: String, WireEnum {
    /// The history began, or was cleared: every entry the set held then.
    case started
    /// An edit, addition or removal in a connected folder, carried to the others.
    case pass
    /// The first merge when the toolkit was turned on.
    case merge
    /// A subscription joined the toolkit that was on.
    case join
    /// A conflict was settled.
    case resolve
    /// An entry's version was put back.
    case restore
    /// A change was undone.
    case undo
    /// The toolkit was turned off; no entries.
    case off
}

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryChange: what a change did to one entry, or to one part of it.
public enum ToolkitHistoryChange: String, WireEnum {
    case added
    case changed
    case removed
}

/// AgentsToolkit.Domain.Toolkit.ToolkitTextKind: which part of an entry a text of its diff is.
public enum ToolkitTextKind: String, WireEnum {
    /// A skill's file; the name is its path in the skill.
    case file
    /// A rule's text.
    case body
    /// A subagent's instructions.
    case instructions
    /// The entry's fields, one per line; an MCP server's variables and headers masked.
    case settings
    /// The entry as one agent writes it; the name is the agent's format.
    case native
    /// An MCP server as one agent writes it, only as a fingerprint: it holds the values.
    case hiddenNative
}

/// AgentsToolkit.Domain.Toolkit.ToolkitDiffLineKind.
public enum ToolkitDiffLineKind: String, WireEnum {
    case context
    case added
    case removed
}

/// AgentsToolkit.Domain.Toolkit.ToolkitDiffLine: a line of a diff, without its line ending.
public struct ToolkitDiffLine: WireModel {
    public let kind: ToolkitDiffLineKind
    public let text: String

    public init(kind: ToolkitDiffLineKind, text: String) {
        self.kind = kind
        self.text = text
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case text
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitDiffLineKind.self, forKey: .kind)
        text = try container.decodeIfPresent(String.self, forKey: .text) ?? ""
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(text, forKey: .text)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitDiffHunk: a run of changed lines with the unchanged lines around it.
public struct ToolkitDiffHunk: WireModel {
    /// The first line's number before, from 1.
    public let oldStart: Int
    /// The first line's number after, from 1.
    public let newStart: Int
    public let lines: [ToolkitDiffLine]

    public init(oldStart: Int, newStart: Int, lines: [ToolkitDiffLine]) {
        self.oldStart = oldStart
        self.newStart = newStart
        self.lines = lines
    }

    private enum CodingKeys: String, CodingKey {
        case oldStart
        case newStart
        case lines
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        oldStart = try container.decodeIfPresent(Int.self, forKey: .oldStart) ?? 1
        newStart = try container.decodeIfPresent(Int.self, forKey: .newStart) ?? 1
        lines = try container.decodeIfPresent([ToolkitDiffLine].self, forKey: .lines) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(oldStart, forKey: .oldStart)
        try container.encode(newStart, forKey: .newStart)
        try container.encode(lines, forKey: .lines)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitTextDiff: how one part of an entry changed: its lines, or a binary file's sizes.
public struct ToolkitTextDiff: WireModel {
    public let kind: ToolkitTextKind
    /// A skill file's path, an agent's format, or the part's name (`body`, `instructions`, `settings`).
    public let name: String
    public let change: ToolkitHistoryChange
    public let hunks: [ToolkitDiffHunk]
    /// A file that is no text: only its sizes are told.
    public let binary: Bool
    public let oldSize: Int64?
    public let newSize: Int64?
    /// The lines are the same; only their endings changed.
    public let onlyLineEndings: Bool

    public init(kind: ToolkitTextKind, name: String, change: ToolkitHistoryChange, hunks: [ToolkitDiffHunk] = [],
                binary: Bool = false, oldSize: Int64? = nil, newSize: Int64? = nil, onlyLineEndings: Bool = false) {
        self.kind = kind
        self.name = name
        self.change = change
        self.hunks = hunks
        self.binary = binary
        self.oldSize = oldSize
        self.newSize = newSize
        self.onlyLineEndings = onlyLineEndings
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case name
        case change
        case hunks
        case binary
        case oldSize
        case newSize
        case onlyLineEndings
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitTextKind.self, forKey: .kind)
        name = try container.decodeIfPresent(String.self, forKey: .name) ?? ""
        change = try container.decode(ToolkitHistoryChange.self, forKey: .change)
        hunks = try container.decodeIfPresent([ToolkitDiffHunk].self, forKey: .hunks) ?? []
        binary = try container.decodeIfPresent(Bool.self, forKey: .binary) ?? false
        oldSize = try container.decodeIfPresent(Int64.self, forKey: .oldSize)
        newSize = try container.decodeIfPresent(Int64.self, forKey: .newSize)
        onlyLineEndings = try container.decodeIfPresent(Bool.self, forKey: .onlyLineEndings) ?? false
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(change, forKey: .change)
        try container.encode(hunks, forKey: .hunks)
        try container.encode(binary, forKey: .binary)
        try container.encodeIfPresent(oldSize, forKey: .oldSize)
        try container.encodeIfPresent(newSize, forKey: .newSize)
        try container.encode(onlyLineEndings, forKey: .onlyLineEndings)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryFolder: a folder a change came from, with its names then.
public struct ToolkitHistoryFolder: WireModel {
    /// `local/<subscription>` or `<server>/<subscription>`.
    public let id: String
    /// The subscription's name when the change was recorded.
    public let subscription: String
    /// The server's name then; nil for this computer.
    public let machine: String?

    public init(id: String, subscription: String, machine: String? = nil) {
        self.id = id
        self.subscription = subscription
        self.machine = machine
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case subscription
        case machine
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        subscription = try container.decodeIfPresent(String.self, forKey: .subscription) ?? ""
        machine = try container.decodeIfPresent(String.self, forKey: .machine)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(subscription, forKey: .subscription)
        try container.encodeIfPresent(machine, forKey: .machine)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryEntryInfo: an entry a recorded change touched.
public struct ToolkitHistoryEntryInfo: WireModel {
    public let kind: ToolkitKind
    public let name: String
    public let change: ToolkitHistoryChange
    /// The ids of the folders it came from; empty when the user made it.
    public let origins: [String]

    public init(kind: ToolkitKind, name: String, change: ToolkitHistoryChange, origins: [String] = []) {
        self.kind = kind
        self.name = name
        self.change = change
        self.origins = origins
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case name
        case change
        case origins
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitKind.self, forKey: .kind)
        name = try container.decodeIfPresent(String.self, forKey: .name) ?? ""
        change = try container.decode(ToolkitHistoryChange.self, forKey: .change)
        origins = try container.decodeIfPresent([String].self, forKey: .origins) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(change, forKey: .change)
        try container.encode(origins, forKey: .origins)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryRecordInfo: a recorded change of the toolkit's set.
public struct ToolkitHistoryRecordInfo: WireModel {
    /// `yyyyMMdd-HHmmss-fff-nnn` in UTC; names the change in `toolkit.change`, `toolkit.restore`, `toolkit.undo`.
    public let id: String
    public let time: Date
    public let cause: ToolkitHistoryCause
    /// By kind, then by name; empty for `off`.
    public let entries: [ToolkitHistoryEntryInfo]
    /// The folders the entries came from, with their names then.
    public let folders: [ToolkitHistoryFolder]

    public init(id: String, time: Date, cause: ToolkitHistoryCause, entries: [ToolkitHistoryEntryInfo],
                folders: [ToolkitHistoryFolder] = []) {
        self.id = id
        self.time = time
        self.cause = cause
        self.entries = entries
        self.folders = folders
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case time
        case cause
        case entries
        case folders
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        time = try container.decode(Date.self, forKey: .time)
        cause = try container.decode(ToolkitHistoryCause.self, forKey: .cause)
        entries = try container.decodeIfPresent([ToolkitHistoryEntryInfo].self, forKey: .entries) ?? []
        folders = try container.decodeIfPresent([ToolkitHistoryFolder].self, forKey: .folders) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(time, forKey: .time)
        try container.encode(cause, forKey: .cause)
        try container.encode(entries, forKey: .entries)
        try container.encode(folders, forKey: .folders)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitHistoryPageInfo: a page of the history, the newest change first.
public struct ToolkitHistoryPageInfo: WireModel {
    public let records: [ToolkitHistoryRecordInfo]
    /// The next page's `before`; nil on the last page.
    public let next: String?

    public init(records: [ToolkitHistoryRecordInfo], next: String? = nil) {
        self.records = records
        self.next = next
    }

    private enum CodingKeys: String, CodingKey {
        case records
        case next
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        records = try container.decodeIfPresent([ToolkitHistoryRecordInfo].self, forKey: .records) ?? []
        next = try container.decodeIfPresent(String.self, forKey: .next)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(records, forKey: .records)
        try container.encodeIfPresent(next, forKey: .next)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitEntryChangeInfo: one entry of a recorded change, with what changed in it.
public struct ToolkitEntryChangeInfo: WireModel {
    public let kind: ToolkitKind
    public let name: String
    public let change: ToolkitHistoryChange
    /// The entry's parts that differ, by text kind then name.
    public let texts: [ToolkitTextDiff]
    /// `toolkit.restore` can put its value after the change back.
    public let canRestore: Bool
    /// `toolkit.undo` takes it: the set still holds what the change left.
    public let inUndo: Bool

    public init(kind: ToolkitKind, name: String, change: ToolkitHistoryChange, texts: [ToolkitTextDiff] = [],
                canRestore: Bool = false, inUndo: Bool = false) {
        self.kind = kind
        self.name = name
        self.change = change
        self.texts = texts
        self.canRestore = canRestore
        self.inUndo = inUndo
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case name
        case change
        case texts
        case canRestore
        case inUndo
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitKind.self, forKey: .kind)
        name = try container.decodeIfPresent(String.self, forKey: .name) ?? ""
        change = try container.decode(ToolkitHistoryChange.self, forKey: .change)
        texts = try container.decodeIfPresent([ToolkitTextDiff].self, forKey: .texts) ?? []
        canRestore = try container.decodeIfPresent(Bool.self, forKey: .canRestore) ?? false
        inUndo = try container.decodeIfPresent(Bool.self, forKey: .inUndo) ?? false
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(change, forKey: .change)
        try container.encode(texts, forKey: .texts)
        try container.encode(canRestore, forKey: .canRestore)
        try container.encode(inUndo, forKey: .inUndo)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitChangeInfo: a recorded change with the diff of each of its entries.
public struct ToolkitChangeInfo: WireModel {
    public let record: ToolkitHistoryRecordInfo
    public let entries: [ToolkitEntryChangeInfo]
    /// `toolkit.undo` would do something: the toolkit is on, it is a change, and an entry is still as it left it.
    public let canUndo: Bool

    public init(record: ToolkitHistoryRecordInfo, entries: [ToolkitEntryChangeInfo], canUndo: Bool = false) {
        self.record = record
        self.entries = entries
        self.canUndo = canUndo
    }

    private enum CodingKeys: String, CodingKey {
        case record
        case entries
        case canUndo
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        record = try container.decode(ToolkitHistoryRecordInfo.self, forKey: .record)
        entries = try container.decodeIfPresent([ToolkitEntryChangeInfo].self, forKey: .entries) ?? []
        canUndo = try container.decodeIfPresent(Bool.self, forKey: .canUndo) ?? false
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(record, forKey: .record)
        try container.encode(entries, forKey: .entries)
        try container.encode(canUndo, forKey: .canUndo)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitUndoResult: the toolkit after an undo's pass, and the entries it left as they are.
public struct ToolkitUndoResult: WireModel {
    public let info: ToolkitInfo
    /// The entries changed again after the change (`kind/name`).
    public let left: [String]

    public init(info: ToolkitInfo, left: [String] = []) {
        self.info = info
        self.left = left
    }

    private enum CodingKeys: String, CodingKey {
        case info
        case left
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        info = try container.decode(ToolkitInfo.self, forKey: .info)
        left = try container.decodeIfPresent([String].self, forKey: .left) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(info, forKey: .info)
        try container.encode(left, forKey: .left)
    }
}
