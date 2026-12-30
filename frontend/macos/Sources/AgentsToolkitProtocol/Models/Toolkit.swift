// The shared toolkit (docs/protocol/types.md: ToolkitInfo and the types after it), kept in step with C#'s
// AgentsToolkit.Domain.Toolkit by hand.

import Foundation

/// AgentsToolkit.Domain.Toolkit.ToolkitKind: what the toolkit keeps in step, in this order.
public enum ToolkitKind: String, WireEnum {
    case skills
    case rules
    case agents
    case servers
}

/// AgentsToolkit.Domain.Toolkit.ToolkitCount: how many entries of a kind the toolkit's set holds.
public struct ToolkitCount: WireModel {
    public let kind: ToolkitKind
    public let count: Int

    public init(kind: ToolkitKind, count: Int) {
        self.kind = kind
        self.count = count
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case count
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitKind.self, forKey: .kind)
        count = try container.decodeIfPresent(Int.self, forKey: .count) ?? 0
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(count, forKey: .count)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitFolderInfo: a connected subscription's folder in the toolkit.
public struct ToolkitFolderInfo: WireModel {
    /// Its id in the toolkit: the machine (`local` for this computer) and the subscription, as `local/work`.
    public let folder: String
    /// The server it is on; nil for this computer.
    public let machineId: String?
    public let accountId: String
    /// Why the last pass left it out; nil when it took part.
    public let unread: String?
    /// How many entries it could not write at the last pass.
    public let failed: Int

    public init(folder: String, machineId: String? = nil, accountId: String, unread: String? = nil, failed: Int = 0) {
        self.folder = folder
        self.machineId = machineId
        self.accountId = accountId
        self.unread = unread
        self.failed = failed
    }

    private enum CodingKeys: String, CodingKey {
        case folder
        case machineId
        case accountId
        case unread
        case failed
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folder = try container.decode(String.self, forKey: .folder)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
        accountId = try container.decode(String.self, forKey: .accountId)
        unread = try container.decodeIfPresent(String.self, forKey: .unread)
        failed = try container.decodeIfPresent(Int.self, forKey: .failed) ?? 0
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(folder, forKey: .folder)
        try container.encodeIfPresent(machineId, forKey: .machineId)
        try container.encode(accountId, forKey: .accountId)
        try container.encodeIfPresent(unread, forKey: .unread)
        try container.encode(failed, forKey: .failed)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitVariantKind: what choosing a variant does.
public enum ToolkitVariantKind: String, WireEnum {
    /// Keeps this value everywhere.
    case value
    /// Removes the entry everywhere (a removal's side of a conflict, a mass removal accepted).
    case removed
    /// Puts a folder's lost entries back (a mass removal refused).
    case restore
}

/// AgentsToolkit.Domain.Toolkit.ToolkitVariantInfo: one answer to a conflict.
public struct ToolkitVariantInfo: WireModel {
    /// Names it in a choice; the same while what it holds is the same.
    public let id: String
    /// The folders that hold or made it, as `local/work`; `toolkit` for the set's own value.
    public let folders: [String]
    public let kind: ToolkitVariantKind
    /// The value to read; nil for a removal or a restore.
    public let text: String?

    public init(id: String, folders: [String], kind: ToolkitVariantKind = .value, text: String? = nil) {
        self.id = id
        self.folders = folders
        self.kind = kind
        self.text = text
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case folders
        case kind
        case text
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        folders = try container.decodeIfPresent([String].self, forKey: .folders) ?? []
        kind = try container.decodeIfPresent(ToolkitVariantKind.self, forKey: .kind) ?? .value
        text = try container.decodeIfPresent(String.self, forKey: .text)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(folders, forKey: .folders)
        try container.encode(kind, forKey: .kind)
        try container.encodeIfPresent(text, forKey: .text)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitConflictInfo: what a pass cannot decide alone, until a variant is chosen.
public struct ToolkitConflictInfo: WireModel {
    /// Names it in a choice: the entry's `kind/name`, or `removed:<folder>`.
    public let id: String
    public let variants: [ToolkitVariantInfo]
    /// The entry's kind and name; nil for a mass removal.
    public let kind: ToolkitKind?
    public let name: String?
    /// The folder that lost many entries at once; nil for an entry's conflict.
    public let removedIn: String?
    /// A mass removal's entries, as `kind/name`.
    public let keys: [String]

    public init(id: String, variants: [ToolkitVariantInfo], kind: ToolkitKind? = nil, name: String? = nil,
                removedIn: String? = nil, keys: [String] = []) {
        self.id = id
        self.variants = variants
        self.kind = kind
        self.name = name
        self.removedIn = removedIn
        self.keys = keys
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case variants
        case kind
        case name
        case removedIn
        case keys
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        variants = try container.decodeIfPresent([ToolkitVariantInfo].self, forKey: .variants) ?? []
        kind = try container.decodeIfPresent(ToolkitKind.self, forKey: .kind)
        name = try container.decodeIfPresent(String.self, forKey: .name)
        removedIn = try container.decodeIfPresent(String.self, forKey: .removedIn)
        keys = try container.decodeIfPresent([String].self, forKey: .keys) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(variants, forKey: .variants)
        try container.encodeIfPresent(kind, forKey: .kind)
        try container.encodeIfPresent(name, forKey: .name)
        try container.encodeIfPresent(removedIn, forKey: .removedIn)
        try container.encode(keys, forKey: .keys)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitInfo: the shared toolkit as this computer has it (`toolkit.info`, `toolkit.changed`).
public struct ToolkitInfo: WireModel {
    public let enabled: Bool
    /// A pass is going on.
    public let busy: Bool
    public let counts: [ToolkitCount]
    public let folders: [ToolkitFolderInfo]
    public let conflicts: [ToolkitConflictInfo]
    /// The linked servers, by machine id, whose folders follow another computer's toolkit.
    public let foreign: [String]
    public let lastPass: Date?
    /// Why the last pass could not run at all.
    public let error: String?
    /// The id of the newest change in the history; a client reloads the history it shows when this changes.
    public let lastChange: String?

    public init(enabled: Bool = false, busy: Bool = false, counts: [ToolkitCount] = [], folders: [ToolkitFolderInfo] = [],
                conflicts: [ToolkitConflictInfo] = [], foreign: [String] = [], lastPass: Date? = nil, error: String? = nil,
                lastChange: String? = nil) {
        self.enabled = enabled
        self.busy = busy
        self.counts = counts
        self.folders = folders
        self.conflicts = conflicts
        self.foreign = foreign
        self.lastPass = lastPass
        self.error = error
        self.lastChange = lastChange
    }

    private enum CodingKeys: String, CodingKey {
        case enabled
        case busy
        case counts
        case folders
        case conflicts
        case foreign
        case lastPass
        case error
        case lastChange
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        enabled = try container.decodeIfPresent(Bool.self, forKey: .enabled) ?? false
        busy = try container.decodeIfPresent(Bool.self, forKey: .busy) ?? false
        counts = try container.decodeIfPresent([ToolkitCount].self, forKey: .counts) ?? []
        folders = try container.decodeIfPresent([ToolkitFolderInfo].self, forKey: .folders) ?? []
        conflicts = try container.decodeIfPresent([ToolkitConflictInfo].self, forKey: .conflicts) ?? []
        foreign = try container.decodeIfPresent([String].self, forKey: .foreign) ?? []
        lastPass = try container.decodeIfPresent(Date.self, forKey: .lastPass)
        error = try container.decodeIfPresent(String.self, forKey: .error)
        lastChange = try container.decodeIfPresent(String.self, forKey: .lastChange)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(enabled, forKey: .enabled)
        try container.encode(busy, forKey: .busy)
        try container.encode(counts, forKey: .counts)
        try container.encode(folders, forKey: .folders)
        try container.encode(conflicts, forKey: .conflicts)
        try container.encode(foreign, forKey: .foreign)
        try container.encodeIfPresent(lastPass, forKey: .lastPass)
        try container.encodeIfPresent(error, forKey: .error)
        try container.encodeIfPresent(lastChange, forKey: .lastChange)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitChangeKind: what a merge would do to an entry in a folder.
public enum ToolkitChangeKind: String, WireEnum {
    case added
    case replaced
    case removed
}

/// AgentsToolkit.Domain.Toolkit.NotHereReason: why an entry is not written into a folder after all.
public enum NotHereReason: String, WireEnum {
    /// The folder's agent cannot have it.
    case unsupported
    /// The folder has an entry of that name that is not the toolkit's to replace.
    case `protected`
    /// It runs a program of another OS than the folder's machine.
    case otherOs
}

/// AgentsToolkit.Domain.Toolkit.ToolkitNoteKind: what a preview tells about an entry its agent will not take as it is;
/// the client words each.
public enum ToolkitNoteKind: String, WireEnum {
    case agentOnlyFields
    case shellInjection
    case agentVariables
    case codexMetadata
    case scopeLost
    case tooLarge
    case unsupported
    case `protected`
}

/// AgentsToolkit.Domain.Toolkit.ToolkitNote: one thing a preview tells about an entry, with its own detail.
public struct ToolkitNote: WireModel {
    public let kind: ToolkitNoteKind
    public let detail: String?

    public init(kind: ToolkitNoteKind, detail: String? = nil) {
        self.kind = kind
        self.detail = detail
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case detail
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitNoteKind.self, forKey: .kind)
        detail = try container.decodeIfPresent(String.self, forKey: .detail)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encodeIfPresent(detail, forKey: .detail)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitChange: one entry a merge would change in a folder.
public struct ToolkitChange: WireModel {
    public let kind: ToolkitKind
    public let name: String
    public let change: ToolkitChangeKind
    /// Why it would not be written there after all; nil when it would.
    public let notHere: NotHereReason?
    public let notes: [ToolkitNote]

    public init(kind: ToolkitKind, name: String, change: ToolkitChangeKind, notHere: NotHereReason? = nil,
                notes: [ToolkitNote] = []) {
        self.kind = kind
        self.name = name
        self.change = change
        self.notHere = notHere
        self.notes = notes
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case name
        case change
        case notHere
        case notes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(ToolkitKind.self, forKey: .kind)
        name = try container.decode(String.self, forKey: .name)
        change = try container.decode(ToolkitChangeKind.self, forKey: .change)
        notHere = try container.decodeIfPresent(NotHereReason.self, forKey: .notHere)
        notes = try container.decodeIfPresent([ToolkitNote].self, forKey: .notes) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(change, forKey: .change)
        try container.encodeIfPresent(notHere, forKey: .notHere)
        try container.encode(notes, forKey: .notes)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitFolderChanges: what a merge would change in one folder.
public struct ToolkitFolderChanges: WireModel {
    public let folder: String
    public let changes: [ToolkitChange]

    public init(folder: String, changes: [ToolkitChange]) {
        self.folder = folder
        self.changes = changes
    }

    private enum CodingKeys: String, CodingKey {
        case folder
        case changes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folder = try container.decode(String.self, forKey: .folder)
        changes = try container.decodeIfPresent([ToolkitChange].self, forKey: .changes) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(folder, forKey: .folder)
        try container.encode(changes, forKey: .changes)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitPreviewInfo: what a merge would do, nothing written (`toolkit.mergePreview`).
public struct ToolkitPreviewInfo: WireModel {
    public let conflicts: [ToolkitConflictInfo]
    public let changes: [ToolkitFolderChanges]
    /// The folders left out, each with why.
    public let unread: [ToolkitFolderInfo]

    public init(conflicts: [ToolkitConflictInfo] = [], changes: [ToolkitFolderChanges] = [],
                unread: [ToolkitFolderInfo] = []) {
        self.conflicts = conflicts
        self.changes = changes
        self.unread = unread
    }

    private enum CodingKeys: String, CodingKey {
        case conflicts
        case changes
        case unread
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        conflicts = try container.decodeIfPresent([ToolkitConflictInfo].self, forKey: .conflicts) ?? []
        changes = try container.decodeIfPresent([ToolkitFolderChanges].self, forKey: .changes) ?? []
        unread = try container.decodeIfPresent([ToolkitFolderInfo].self, forKey: .unread) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(conflicts, forKey: .conflicts)
        try container.encode(changes, forKey: .changes)
        try container.encode(unread, forKey: .unread)
    }
}

/// AgentsToolkit.Domain.Toolkit.ToolkitMergeResult: what the first merge did (`toolkit.enable`).
public struct ToolkitMergeResult: WireModel {
    /// False when a conflict was left without a choice: nothing was written.
    public let done: Bool
    /// The conflicts still open: on a refusal, the ones to choose for.
    public let conflicts: [ToolkitConflictInfo]
    public let info: ToolkitInfo?

    public init(done: Bool, conflicts: [ToolkitConflictInfo] = [], info: ToolkitInfo? = nil) {
        self.done = done
        self.conflicts = conflicts
        self.info = info
    }

    private enum CodingKeys: String, CodingKey {
        case done
        case conflicts
        case info
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        done = try container.decode(Bool.self, forKey: .done)
        conflicts = try container.decodeIfPresent([ToolkitConflictInfo].self, forKey: .conflicts) ?? []
        info = try container.decodeIfPresent(ToolkitInfo.self, forKey: .info)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(done, forKey: .done)
        try container.encode(conflicts, forKey: .conflicts)
        try container.encodeIfPresent(info, forKey: .info)
    }
}
