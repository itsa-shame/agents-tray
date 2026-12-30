// Making a folder mapping and resolving its conflicts (docs/protocol/types.md), kept in step with C#'s
// AgentsToolkit.Domain.Folders by hand: the review `folders.map` gives without answers, the answers, what it came to, a
// resolution; the comment over each names its C# type. A mapping's state is in Folders.swift.

import Foundation

/// AgentsToolkit.Domain.Folders.FolderReview: what a new mapping would do, for the user to confirm before the first pass
/// (`folders.map` without answers; `folderNotMapped` of a launch).
public struct FolderReview: WireModel {
    public let machineId: String
    public let localFolder: String
    /// The folder is a git repository: its history is exchanged too.
    public let repository: Bool
    /// Git's ignore rules as Mutagen's patterns (shown, not edited; empty without git).
    public let gitIgnores: [String]
    /// The proposed own patterns: none for a repository, the default list for a folder without git.
    public let ignores: [String]
    /// The paths git ignores now (folders end with `/`), at most 200.
    public let ignoredNow: [String]
    /// The working tree has CRLF endings git converts: the answers must choose `lf` or `crlf`.
    public let crlf: CrlfFacts?

    public init(machineId: String, localFolder: String, repository: Bool, gitIgnores: [String] = [],
                ignores: [String] = [], ignoredNow: [String] = [], crlf: CrlfFacts? = nil) {
        self.machineId = machineId
        self.localFolder = localFolder
        self.repository = repository
        self.gitIgnores = gitIgnores
        self.ignores = ignores
        self.ignoredNow = ignoredNow
        self.crlf = crlf
    }

    private enum CodingKeys: String, CodingKey {
        case machineId
        case localFolder
        case repository
        case gitIgnores
        case ignores
        case ignoredNow
        case crlf
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machineId = try container.decode(String.self, forKey: .machineId)
        localFolder = try container.decode(String.self, forKey: .localFolder)
        repository = try container.decode(Bool.self, forKey: .repository)
        gitIgnores = try container.decodeIfPresent([String].self, forKey: .gitIgnores) ?? []
        ignores = try container.decodeIfPresent([String].self, forKey: .ignores) ?? []
        ignoredNow = try container.decodeIfPresent([String].self, forKey: .ignoredNow) ?? []
        crlf = try container.decodeIfPresent(CrlfFacts.self, forKey: .crlf)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(machineId, forKey: .machineId)
        try container.encode(localFolder, forKey: .localFolder)
        try container.encode(repository, forKey: .repository)
        try container.encode(gitIgnores, forKey: .gitIgnores)
        try container.encode(ignores, forKey: .ignores)
        try container.encode(ignoredNow, forKey: .ignoredNow)
        try container.encodeIfPresent(crlf, forKey: .crlf)
    }
}

/// AgentsToolkit.Domain.Folders.CrlfFacts: a repository whose working tree has CRLF endings git stores as LF.
public struct CrlfFacts: WireModel {
    /// How many files git converts (`git ls-files --eol`: `i/lf w/crlf`).
    public let files: Int
    /// The tree has uncommitted changes: `lf` is refused until they are committed.
    public let uncommitted: Bool

    public init(files: Int, uncommitted: Bool) {
        self.files = files
        self.uncommitted = uncommitted
    }

    private enum CodingKeys: String, CodingKey {
        case files
        case uncommitted
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        files = try container.decode(Int.self, forKey: .files)
        uncommitted = try container.decode(Bool.self, forKey: .uncommitted)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(files, forKey: .files)
        try container.encode(uncommitted, forKey: .uncommitted)
    }
}

/// AgentsToolkit.Domain.Config.Machines.LineEndingChoice: what a mapping does about a working tree with CRLF endings,
/// asked once. Spelled out as `LineEndingChoice.none` where an optional could take `.none` for its own.
public enum LineEndingChoice: String, WireEnum {
    /// Nothing asked: an LF tree, a folder without git.
    case none
    /// The local repository was switched to LF.
    case lf
    /// The tree keeps CRLF; the server's repository has `core.autocrlf=true`.
    case crlf
}

/// AgentsToolkit.Domain.Folders.FolderAnswers: the user's answers to a review (`folders.map`).
public struct FolderAnswers: WireModel {
    /// The mapping's own patterns.
    public let ignores: [String]
    /// `lf` or `crlf` when the review had `crlf` facts, else `none`.
    public let lineEndings: LineEndingChoice

    public init(ignores: [String], lineEndings: LineEndingChoice) {
        self.ignores = ignores
        self.lineEndings = lineEndings
    }

    private enum CodingKeys: String, CodingKey {
        case ignores
        case lineEndings
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        ignores = try container.decodeIfPresent([String].self, forKey: .ignores) ?? []
        lineEndings = try container.decode(LineEndingChoice.self, forKey: .lineEndings)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(ignores, forKey: .ignores)
        try container.encode(lineEndings, forKey: .lineEndings)
    }
}

/// AgentsToolkit.Domain.Folders.FolderMapOutcome: what `folders.map` came to.
public enum FolderMapOutcome: WireModel {
    case review(Review)
    case mapped(Mapped)
    case refused(Refused)

    private enum KindKey: String, CodingKey {
        case kind = "kind"
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: KindKey.self)
        let kind = try container.decode(String.self, forKey: .kind)
        switch kind {
        case "review": self = .review(try Review(from: decoder))
        case "mapped": self = .mapped(try Mapped(from: decoder))
        case "refused": self = .refused(try Refused(from: decoder))
        default:
            throw DecodingError.dataCorruptedError(
                forKey: .kind, in: container, debugDescription: "FolderMapOutcome: unknown kind \(kind)")
        }
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: KindKey.self)
        switch self {
        case .review(let value):
            try container.encode("review", forKey: .kind)
            try value.encode(to: encoder)
        case .mapped(let value):
            try container.encode("mapped", forKey: .kind)
            try value.encode(to: encoder)
        case .refused(let value):
            try container.encode("refused", forKey: .kind)
            try value.encode(to: encoder)
        }
    }
}

extension FolderMapOutcome {
    /// Asked without answers: what the mapping would do. Nothing was stored or run.
    public struct Review: WireModel {
        public let folder: FolderReview

        public init(folder: FolderReview) {
            self.folder = folder
        }

        private enum CodingKeys: String, CodingKey {
            case folder
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            folder = try container.decode(FolderReview.self, forKey: .folder)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(folder, forKey: .folder)
        }
    }

    /// The mapping is stored (or was already); its first pass goes on in the background.
    public struct Mapped: WireModel {
        /// Its state now.
        public let folder: FolderState

        public init(folder: FolderState) {
            self.folder = folder
        }

        private enum CodingKeys: String, CodingKey {
            case folder
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            folder = try container.decode(FolderState.self, forKey: .folder)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(folder, forKey: .folder)
        }
    }

    /// No mapping was made and nothing was changed.
    public struct Refused: WireModel {
        public let reason: FolderRefusal
        /// The raw text behind it (the pattern, git's message).
        public let detail: String

        public init(reason: FolderRefusal, detail: String) {
            self.reason = reason
            self.detail = detail
        }

        private enum CodingKeys: String, CodingKey {
            case reason
            case detail
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            reason = try container.decode(FolderRefusal.self, forKey: .reason)
            detail = try container.decode(String.self, forKey: .detail)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(reason, forKey: .reason)
            try container.encode(detail, forKey: .detail)
        }
    }
}

/// AgentsToolkit.Domain.Folders.FolderRefusal: why `folders.map` made no mapping.
public enum FolderRefusal: String, WireEnum {
    case folderMissing
    case lineEndingsNeeded
    case uncommittedChanges
    case invalidIgnore
    case gitFailed
}

/// AgentsToolkit.Domain.Folders.FolderResolution: how one conflict is resolved (`folders.resolve`): a file conflict by its
/// `path`, or a diverged ref by its `ref` (exactly one of the two). The losing side's version is moved aside.
public struct FolderResolution: WireModel {
    public let keep: FolderKeep
    /// A conflict's `path`.
    public let path: String?
    /// A diverged problem's `ref`.
    public let ref: String?

    public init(keep: FolderKeep, path: String? = nil, ref: String? = nil) {
        self.keep = keep
        self.path = path
        self.ref = ref
    }

    private enum CodingKeys: String, CodingKey {
        case keep
        case path
        case ref
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        keep = try container.decode(FolderKeep.self, forKey: .keep)
        path = try container.decodeIfPresent(String.self, forKey: .path)
        ref = try container.decodeIfPresent(String.self, forKey: .ref)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(keep, forKey: .keep)
        try container.encodeIfPresent(path, forKey: .path)
        try container.encodeIfPresent(ref, forKey: .ref)
    }
}

/// AgentsToolkit.Domain.Folders.FolderSource: which side of a folder mapping a synchronized change came from: this
/// computer's folder, the copy on the server, or both in the same pass.
public enum FolderSource: String, WireEnum {
    case local
    case server
    case both
}

/// AgentsToolkit.Domain.Folders.FolderKeep: which side's version a resolution keeps (`local`: this computer's).
public enum FolderKeep: String, WireEnum {
    case local
    case server
}
