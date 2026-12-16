// Skills, rules, MCP servers and instructions copied between subscriptions of different agents
// (docs/protocol/types.md: TransferReport), kept in step with C#'s AgentsTray.Domain.Transfer by hand.

import Foundation

/// AgentsTray.Domain.Transfer.TransferKind: what a subscription's folder can take from a subscription of another
/// agent; each is read into a form no agent owns and written in the target agent's own.
public enum TransferKind: String, WireEnum {
    /// Skills: a folder with a `SKILL.md` each, the same format for the three agents.
    case skills
    /// Rules: Claude Code's and Antigravity's rule files, a block of Codex's `AGENTS.md`.
    case rules
    /// MCP servers, but for the tray's own (the shared memory's).
    case servers
    /// The agent's instructions file: `CLAUDE.md`, `AGENTS.md`, `GEMINI.md`.
    case instructions
}

/// AgentsTray.Domain.Transfer.TransferNoteKind: what a preview tells about an entry that will not be the same under
/// the target agent; the client words each.
public enum TransferNoteKind: String, WireEnum {
    /// The skill's frontmatter has fields only its own agent reads (the detail: their names).
    case agentOnlyFields
    /// The skill runs a shell command as it loads; another agent shows the text.
    case shellInjection
    /// The skill takes arguments Claude Code's way.
    case agentVariables
    /// The skill carries Codex's own `agents/openai.yaml`.
    case codexMetadata
    /// The rule will be read more often than where it comes from.
    case scopeLost
    /// Larger than the target agent reads (the detail: the limit in bytes).
    case tooLarge
    /// An earlier source has an entry of the same name: that one is taken (the detail: its subscription).
    case shadowed
    /// The target agent cannot have it: left out.
    case unsupported
    /// The target has an entry of that name that is not the copy's to replace: left out.
    case protected
}

/// AgentsTray.Domain.Transfer.TransferNote: one thing a preview tells about an entry, with its own detail.
public struct TransferNote: WireModel {
    public let kind: TransferNoteKind
    public let detail: String?

    public init(kind: TransferNoteKind, detail: String? = nil) {
        self.kind = kind
        self.detail = detail
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case detail
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(TransferNoteKind.self, forKey: .kind)
        detail = try container.decodeIfPresent(String.self, forKey: .detail)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encodeIfPresent(detail, forKey: .detail)
    }
}

/// AgentsTray.Domain.Transfer.TransferChange: one entry a transfer writes into the target folder (a skill, a rule, an
/// MCP server or the instructions), by its name there, from one of the sources.
public struct TransferChange: WireModel {
    public let kind: TransferKind
    /// The skill's or rule's name, the server's name; empty for the instructions.
    public let name: String
    /// Added, or replacing the target's entry of that name.
    public let change: SyncChangeKind
    /// The subscription it comes from.
    public let sourceId: String
    /// Not written: the notes say why.
    public let skipped: Bool
    public let notes: [TransferNote]

    public init(kind: TransferKind, name: String, change: SyncChangeKind, sourceId: String, skipped: Bool = false,
                notes: [TransferNote] = []) {
        self.kind = kind
        self.name = name
        self.change = change
        self.sourceId = sourceId
        self.skipped = skipped
        self.notes = notes
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case name
        case change
        case sourceId
        case skipped
        case notes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(TransferKind.self, forKey: .kind)
        name = try container.decodeIfPresent(String.self, forKey: .name) ?? ""
        change = try container.decode(SyncChangeKind.self, forKey: .change)
        sourceId = try container.decodeIfPresent(String.self, forKey: .sourceId) ?? ""
        skipped = try container.decodeIfPresent(Bool.self, forKey: .skipped) ?? false
        notes = try container.decodeIfPresent([TransferNote].self, forKey: .notes) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(change, forKey: .change)
        try container.encode(sourceId, forKey: .sourceId)
        try container.encode(skipped, forKey: .skipped)
        try container.encode(notes, forKey: .notes)
    }
}

/// AgentsTray.Domain.Transfer.TransferReport: what a transfer between subscriptions would write (a preview) or wrote:
/// every entry by kind, then name, and where what it replaced was copied first.
public struct TransferReport: WireModel {
    public let changes: [TransferChange]
    /// The folder holding what was replaced; nil for a preview and when nothing was.
    public let backupFolder: String?

    public init(changes: [TransferChange] = [], backupFolder: String? = nil) {
        self.changes = changes
        self.backupFolder = backupFolder
    }

    private enum CodingKeys: String, CodingKey {
        case changes
        case backupFolder
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        changes = try container.decodeIfPresent([TransferChange].self, forKey: .changes) ?? []
        backupFolder = try container.decodeIfPresent(String.self, forKey: .backupFolder)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(changes, forKey: .changes)
        try container.encodeIfPresent(backupFolder, forKey: .backupFolder)
    }
}
