// The memory browser's types (docs/protocol/types.md: MemoryPageInfo and the types it names), kept in step with C#'s
// AgentsToolkit.Domain.Memory by hand.

import Foundation

/// AgentsToolkit.Domain.Memory.MemoryWriterKind: who wrote a version of a page, as far as it is known.
public enum MemoryWriterKind: String, WireEnum {
    /// Nobody recorded it.
    case unknown
    case agent
    /// The tray's import of an agent's own notes.
    case `import`
    /// The user, in the tray's memory browser.
    case user
    /// The store itself: its upkeep.
    case store
}

/// AgentsToolkit.Domain.Memory.MemoryWriter: who wrote a version of a page; what is not known is nil.
public struct MemoryWriter: WireModel {
    public let kind: MemoryWriterKind
    /// The agent that wrote it; of an import, the agent whose notes were imported.
    public let agent: AgentKind?
    public let accountId: String?
    public let sessionId: String?
    /// The server the agent ran on; nil for this computer.
    public let machineId: String?

    public init(_ kind: MemoryWriterKind = .unknown, agent: AgentKind? = nil, accountId: String? = nil,
                sessionId: String? = nil, machineId: String? = nil) {
        self.kind = kind
        self.agent = agent
        self.accountId = accountId
        self.sessionId = sessionId
        self.machineId = machineId
    }
}

/// AgentsToolkit.Domain.Memory.MemoryPageInfo: a page of the shared memory in the browser's list (`memory.pages`).
public struct MemoryPageInfo: WireModel {
    public let workspace: String
    public let project: String
    public let path: String
    public let title: String
    public let kind: String
    public let added: Date
    public let addedBy: MemoryWriter
    public let changed: Date
    public let changedBy: MemoryWriter
    public let versions: Int
    /// The text around a search's first match.
    public let snippet: String?

    public init(workspace: String = "default", project: String, path: String, title: String, kind: String, added: Date,
                addedBy: MemoryWriter, changed: Date, changedBy: MemoryWriter, versions: Int = 1,
                snippet: String? = nil) {
        self.workspace = workspace
        self.project = project
        self.path = path
        self.title = title
        self.kind = kind
        self.added = added
        self.addedBy = addedBy
        self.changed = changed
        self.changedBy = changedBy
        self.versions = versions
        self.snippet = snippet
    }

    /// Whether both are readings of one page.
    public func isSamePage(_ other: MemoryPageInfo) -> Bool {
        workspace == other.workspace && project == other.project && path == other.path
    }
}

/// AgentsToolkit.Domain.Memory.MemoryPageVersion: when a version was written, by whom, and how long its text is.
public struct MemoryPageVersion: WireModel {
    public let id: String
    public let time: Date
    public let writer: MemoryWriter
    public let characters: Int

    public init(id: String, time: Date, writer: MemoryWriter, characters: Int = 0) {
        self.id = id
        self.time = time
        self.writer = writer
        self.characters = characters
    }
}

/// AgentsToolkit.Domain.Memory.MemoryPageText: a page opened (`memory.page`), its versions newest first.
public struct MemoryPageText: WireModel {
    public let body: String
    public let versions: [MemoryPageVersion]
    /// The version `body` is of: an edit names it, so it never replaces another one.
    public let versionId: String
    /// False for the store's own reports, which it writes anew every day.
    public let canEdit: Bool

    public init(body: String, versions: [MemoryPageVersion] = [], versionId: String, canEdit: Bool) {
        self.body = body
        self.versions = versions
        self.versionId = versionId
        self.canEdit = canEdit
    }
}

/// AgentsToolkit.Domain.Memory.MemoryDiffLineKind; `gap`: unchanged lines left out between two changes.
public enum MemoryDiffLineKind: String, WireEnum {
    case context
    case added
    case removed
    case gap
}

/// AgentsToolkit.Domain.Memory.MemoryDiffLine: a line of what a version changed (`memory.pageDiff`).
public struct MemoryDiffLine: WireModel {
    public let kind: MemoryDiffLineKind
    public let text: String

    public init(_ kind: MemoryDiffLineKind, _ text: String) {
        self.kind = kind
        self.text = text
    }
}

/// AgentsToolkit.Domain.Memory.MemorySaveOutcome (`memory.savePage`).
public enum MemorySaveOutcome: String, WireEnum {
    case saved
    /// The page was changed or removed since it was read: nothing was written.
    case conflict
}
