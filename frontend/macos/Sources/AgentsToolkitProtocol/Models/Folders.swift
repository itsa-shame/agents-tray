// The folder mappings' state (docs/protocol/types.md), kept in step with C#'s AgentsToolkit.Domain.Folders by hand: a
// mapping as the clients see it, its progress, conflicts and problems, and the notification that carries them all; the
// comment over each names its C# type. Making a mapping (the review, the answers, the outcome) is in FolderMapping.swift.

import Foundation

/// AgentsToolkit.Domain.Folders.FolderState: a folder mapping as the clients see it (`folders.list`, `folders.changed`).
public struct FolderState: WireModel {
    /// The server of the copy.
    public let machineId: String
    /// The folder on this computer, as the mapping keys it.
    public let localFolder: String
    /// The copy on the server (a full POSIX path).
    public let serverFolder: String
    public let activity: FolderActivity
    /// What a `preparing` mapping waits for.
    public let preparing: FolderPreparation?
    /// The download's or the pass's progress, while one goes on.
    public let progress: FolderProgress?
    public let conflicts: [FolderConflict]
    public let problems: [FolderProblem]
    /// What git ignores in the folder, as Mutagen's patterns (read again when a `.gitignore` changes); empty without git.
    public let gitIgnores: [String]
    /// The mapping's own patterns, after git's (additions; exceptions start with `!`).
    public let ignores: [String]
    public let lineEndings: LineEndingChoice
    /// The folder is a git repository: its history is exchanged.
    public let repository: Bool
    /// When the history was last exchanged (checked both ways), whether or not a ref moved.
    public let exchangedAt: Date?
    /// When the files were last brought in step by a pass that moved something.
    public let syncedAt: Date?
    /// Which side that pass's changes came from (a deletion alone is told as this computer's).
    public let syncedFrom: FolderSource?
    /// When an exchange last moved a ref (a commit, a branch, a tag).
    public let historyMovedAt: Date?
    /// Which side's history that exchange brought to the other.
    public let historyMovedFrom: FolderSource?

    public init(machineId: String, localFolder: String, serverFolder: String, activity: FolderActivity,
                preparing: FolderPreparation? = nil, progress: FolderProgress? = nil, conflicts: [FolderConflict] = [],
                problems: [FolderProblem] = [], gitIgnores: [String] = [], ignores: [String] = [],
                lineEndings: LineEndingChoice = LineEndingChoice.none, repository: Bool = false,
                exchangedAt: Date? = nil, syncedAt: Date? = nil, syncedFrom: FolderSource? = nil,
                historyMovedAt: Date? = nil, historyMovedFrom: FolderSource? = nil) {
        self.machineId = machineId
        self.localFolder = localFolder
        self.serverFolder = serverFolder
        self.activity = activity
        self.preparing = preparing
        self.progress = progress
        self.conflicts = conflicts
        self.problems = problems
        self.gitIgnores = gitIgnores
        self.ignores = ignores
        self.lineEndings = lineEndings
        self.repository = repository
        self.exchangedAt = exchangedAt
        self.syncedAt = syncedAt
        self.syncedFrom = syncedFrom
        self.historyMovedAt = historyMovedAt
        self.historyMovedFrom = historyMovedFrom
    }

    private enum CodingKeys: String, CodingKey {
        case machineId
        case localFolder
        case serverFolder
        case activity
        case preparing
        case progress
        case conflicts
        case problems
        case gitIgnores
        case ignores
        case lineEndings
        case repository
        case exchangedAt
        case syncedAt
        case syncedFrom
        case historyMovedAt
        case historyMovedFrom
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machineId = try container.decode(String.self, forKey: .machineId)
        localFolder = try container.decode(String.self, forKey: .localFolder)
        serverFolder = try container.decode(String.self, forKey: .serverFolder)
        activity = try container.decode(FolderActivity.self, forKey: .activity)
        preparing = try container.decodeIfPresent(FolderPreparation.self, forKey: .preparing)
        progress = try container.decodeIfPresent(FolderProgress.self, forKey: .progress)
        conflicts = try container.decodeIfPresent([FolderConflict].self, forKey: .conflicts) ?? []
        problems = try container.decodeIfPresent([FolderProblem].self, forKey: .problems) ?? []
        gitIgnores = try container.decodeIfPresent([String].self, forKey: .gitIgnores) ?? []
        ignores = try container.decodeIfPresent([String].self, forKey: .ignores) ?? []
        lineEndings = try container.decode(LineEndingChoice.self, forKey: .lineEndings)
        repository = try container.decode(Bool.self, forKey: .repository)
        exchangedAt = try container.decodeIfPresent(Date.self, forKey: .exchangedAt)
        syncedAt = try container.decodeIfPresent(Date.self, forKey: .syncedAt)
        syncedFrom = try container.decodeIfPresent(FolderSource.self, forKey: .syncedFrom)
        historyMovedAt = try container.decodeIfPresent(Date.self, forKey: .historyMovedAt)
        historyMovedFrom = try container.decodeIfPresent(FolderSource.self, forKey: .historyMovedFrom)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(machineId, forKey: .machineId)
        try container.encode(localFolder, forKey: .localFolder)
        try container.encode(serverFolder, forKey: .serverFolder)
        try container.encode(activity, forKey: .activity)
        try container.encodeIfPresent(preparing, forKey: .preparing)
        try container.encodeIfPresent(progress, forKey: .progress)
        try container.encode(conflicts, forKey: .conflicts)
        try container.encode(problems, forKey: .problems)
        try container.encode(gitIgnores, forKey: .gitIgnores)
        try container.encode(ignores, forKey: .ignores)
        try container.encode(lineEndings, forKey: .lineEndings)
        try container.encode(repository, forKey: .repository)
        try container.encodeIfPresent(exchangedAt, forKey: .exchangedAt)
        try container.encodeIfPresent(syncedAt, forKey: .syncedAt)
        try container.encodeIfPresent(syncedFrom, forKey: .syncedFrom)
        try container.encodeIfPresent(historyMovedAt, forKey: .historyMovedAt)
        try container.encodeIfPresent(historyMovedFrom, forKey: .historyMovedFrom)
    }
}

/// AgentsToolkit.Domain.Folders.FolderActivity: what a mapping's synchronization is doing. A client words a mapping by its
/// problems first, then its conflicts, then this.
public enum FolderActivity: String, WireEnum {
    /// Not synchronizing yet: `preparing` says what it waits for.
    case preparing
    /// The copy is being filled (`progress`); a launch there waits for it.
    case firstPass
    /// Both sides hold the same files, but the ignored ones and the conflicts.
    case inStep
    /// A change on its way after the first pass.
    case syncing
    /// The server cannot be reached: changes wait on each side.
    case paused
    /// Nothing runs for this mapping; a problem says why.
    case stopped
}

/// AgentsToolkit.Domain.Folders.FolderPreparation: what a `preparing` mapping waits for.
public enum FolderPreparation: String, WireEnum {
    /// Mutagen being downloaded, once per tray install (`progress` has the bytes).
    case download
    /// The synchronization session being made.
    case connecting
    /// Git being set up in the copy and the history sent there.
    case history
}

/// AgentsToolkit.Domain.Folders.FolderProgress: how far a download or a pass has come.
public struct FolderProgress: WireModel {
    /// Files so far (0 for a download).
    public let files: Int
    /// Bytes so far.
    public let bytes: Int
    /// Of how many, when known.
    public let totalFiles: Int?
    /// Of how many bytes, when known.
    public let totalBytes: Int?

    public init(files: Int, bytes: Int, totalFiles: Int? = nil, totalBytes: Int? = nil) {
        self.files = files
        self.bytes = bytes
        self.totalFiles = totalFiles
        self.totalBytes = totalBytes
    }

    private enum CodingKeys: String, CodingKey {
        case files
        case bytes
        case totalFiles
        case totalBytes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        files = try container.decode(Int.self, forKey: .files)
        bytes = try container.decode(Int.self, forKey: .bytes)
        totalFiles = try container.decodeIfPresent(Int.self, forKey: .totalFiles)
        totalBytes = try container.decodeIfPresent(Int.self, forKey: .totalBytes)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(files, forKey: .files)
        try container.encode(bytes, forKey: .bytes)
        try container.encodeIfPresent(totalFiles, forKey: .totalFiles)
        try container.encodeIfPresent(totalBytes, forKey: .totalBytes)
    }
}

/// AgentsToolkit.Domain.Folders.FolderConflict: a path the two sides changed in different ways, both kept as they are
/// until it is resolved (`folders.resolve`).
public struct FolderConflict: WireModel {
    /// Relative to the folder, `/` between its parts.
    public let path: String
    public let kind: FolderConflictKind
    /// This computer's side.
    public let local: FolderSide
    /// The server's side.
    public let server: FolderSide

    public init(path: String, kind: FolderConflictKind, local: FolderSide, server: FolderSide) {
        self.path = path
        self.kind = kind
        self.local = local
        self.server = server
    }

    private enum CodingKeys: String, CodingKey {
        case path
        case kind
        case local
        case server
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        path = try container.decode(String.self, forKey: .path)
        kind = try container.decode(FolderConflictKind.self, forKey: .kind)
        local = try container.decode(FolderSide.self, forKey: .local)
        server = try container.decode(FolderSide.self, forKey: .server)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(path, forKey: .path)
        try container.encode(kind, forKey: .kind)
        try container.encode(local, forKey: .local)
        try container.encode(server, forKey: .server)
    }
}

/// AgentsToolkit.Domain.Folders.FolderConflictKind: the shape of a conflict.
public enum FolderConflictKind: String, WireEnum {
    case bothChanged
    case bothCreated
    case kindsDiffer
    case other
}

/// AgentsToolkit.Domain.Folders.FolderSide: one side of a conflict, what its path is there now.
public struct FolderSide: WireModel {
    public let kind: FolderEntryKind
    /// A file's content hash (hex).
    public let digest: String?
    /// A file with the executable bit (where the side's file system keeps one).
    public let executable: Bool

    public init(kind: FolderEntryKind, digest: String? = nil, executable: Bool = false) {
        self.kind = kind
        self.digest = digest
        self.executable = executable
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case digest
        case executable
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(FolderEntryKind.self, forKey: .kind)
        digest = try container.decodeIfPresent(String.self, forKey: .digest)
        executable = try container.decode(Bool.self, forKey: .executable)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encodeIfPresent(digest, forKey: .digest)
        try container.encode(executable, forKey: .executable)
    }
}

/// AgentsToolkit.Domain.Folders.FolderEntryKind: what a path is on one side of a conflict (`other`: something the
/// synchronization does not carry).
public enum FolderEntryKind: String, WireEnum {
    case missing
    case file
    case directory
    case symlink
    case other
}

/// AgentsToolkit.Domain.Folders.FolderProblem: a mapping's problem, typed; the detail is raw text, never prose.
public struct FolderProblem: WireModel {
    public let kind: FolderProblemKind
    /// The raw text behind it (Mutagen's or git's).
    public let detail: String
    /// The path a `scan` or `transition` problem is about.
    public let path: String?
    /// The ref a `diverged` problem is about (`HEAD`, `refs/heads/main`…).
    public let ref: String?
    /// A diverged ref's value here (an object id, or `ref:<branch>` for a `HEAD`); nil when it is not there.
    public let local: String?
    /// Its value on the server, the same way.
    public let server: String?

    public init(kind: FolderProblemKind, detail: String, path: String? = nil, ref: String? = nil, local: String? = nil,
                server: String? = nil) {
        self.kind = kind
        self.detail = detail
        self.path = path
        self.ref = ref
        self.local = local
        self.server = server
    }

    private enum CodingKeys: String, CodingKey {
        case kind
        case detail
        case path
        case ref
        case local
        case server
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        kind = try container.decode(FolderProblemKind.self, forKey: .kind)
        detail = try container.decode(String.self, forKey: .detail)
        path = try container.decodeIfPresent(String.self, forKey: .path)
        ref = try container.decodeIfPresent(String.self, forKey: .ref)
        local = try container.decodeIfPresent(String.self, forKey: .local)
        server = try container.decodeIfPresent(String.self, forKey: .server)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(kind, forKey: .kind)
        try container.encode(detail, forKey: .detail)
        try container.encodeIfPresent(path, forKey: .path)
        try container.encodeIfPresent(ref, forKey: .ref)
        try container.encodeIfPresent(local, forKey: .local)
        try container.encodeIfPresent(server, forKey: .server)
    }
}

/// AgentsToolkit.Domain.Folders.FolderProblemKind: why a mapping does not synchronize, or what it could not carry.
public enum FolderProblemKind: String, WireEnum {
    case download
    case unsupported
    case daemon
    case session
    case connection
    case scan
    case transition
    case halted
    case gitMissing
    case history
    case diverged
    case historyWaits
}

/// AgentsToolkit.Domain.Folders.FoldersChange: the mappings changed (`folders.changed`); every mapping as `folders.list`
/// gives them now.
public struct FoldersChange: WireModel {
    public let folders: [FolderState]

    public init(folders: [FolderState]) {
        self.folders = folders
    }

    private enum CodingKeys: String, CodingKey {
        case folders
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folders = try container.decodeIfPresent([FolderState].self, forKey: .folders) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(folders, forKey: .folders)
    }
}
