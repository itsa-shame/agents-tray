// The shared memory's types (docs/protocol/types.md: MemoryInfo, MachineMemory, the import's), kept in step with C#'s
// AgentsToolkit.Domain.Memory by hand.

import Foundation

/// AgentsToolkit.Domain.Memory.MemoryState: where the shared memory's store stands on this computer.
public enum MemoryState: String, WireEnum {
    /// Shared memory is not enabled; nothing runs.
    case off
    /// The store's pinned build is being downloaded.
    case downloading
    /// The build is in place; its data folder is prepared and the store is starting.
    case starting
    /// The store runs and answers.
    case running
    /// Enabled, but not running: the problem says why.
    case failed
}

/// AgentsToolkit.Domain.Memory.MemoryProblem: why the shared memory's store is not running; the client words each.
public enum MemoryProblem: String, WireEnum {
    /// The store publishes no build for this system.
    case unsupported
    /// The download failed or was cut short (the part kept goes on at the next try).
    case download
    /// What came is not the pinned archive: it was thrown away.
    case hashMismatch
    /// The archive could not be unpacked into the install folder.
    case install
    /// The store's data folder could not be made or configured.
    case setup
    /// The store did not start, does not answer, or stopped by itself.
    case start
}

/// AgentsToolkit.Domain.Memory.MemoryInfo: the shared memory's store as this computer has it (`memory.info`,
/// `memory.setEnabled`, `memory.changed`): one store for every connected subscription, downloaded when shared memory
/// is first enabled and run by the backend in the tray's own data folder.
public struct MemoryInfo: WireModel {
    /// The store's version the tray uses.
    public let version: String
    /// The setting: shared memory is wanted on this computer.
    public let enabled: Bool
    public let state: MemoryState
    /// Whether that version is downloaded and unpacked here.
    public let installed: Bool
    /// Where its program is (or will be); empty where the store has no build for this system.
    public let executable: String
    /// Its data folder: the pages, the index, the token.
    public let dataFolder: String
    /// The store's address on this computer while it runs (loopback only).
    public let url: String?
    /// The download's bytes so far, while downloading.
    public let downloadedBytes: Int?
    /// The download's size, while downloading.
    public let downloadBytes: Int?
    /// The data folder's size; only `memory.info` measures it.
    public let dataBytes: Int?
    /// Why it is `failed`.
    public let problem: MemoryProblem?
    /// The store's or the system's own words for the failure.
    public let error: String?

    public init(version: String, enabled: Bool = false, state: MemoryState = .off, installed: Bool = false,
                executable: String = "", dataFolder: String = "", url: String? = nil, downloadedBytes: Int? = nil,
                downloadBytes: Int? = nil, dataBytes: Int? = nil, problem: MemoryProblem? = nil, error: String? = nil) {
        self.version = version
        self.enabled = enabled
        self.state = state
        self.installed = installed
        self.executable = executable
        self.dataFolder = dataFolder
        self.url = url
        self.downloadedBytes = downloadedBytes
        self.downloadBytes = downloadBytes
        self.dataBytes = dataBytes
        self.problem = problem
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case version
        case enabled
        case state
        case installed
        case executable
        case dataFolder
        case url
        case downloadedBytes
        case downloadBytes
        case dataBytes
        case problem
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        version = try container.decode(String.self, forKey: .version)
        enabled = try container.decodeIfPresent(Bool.self, forKey: .enabled) ?? false
        state = try container.decodeIfPresent(MemoryState.self, forKey: .state) ?? .off
        installed = try container.decodeIfPresent(Bool.self, forKey: .installed) ?? false
        executable = try container.decodeIfPresent(String.self, forKey: .executable) ?? ""
        dataFolder = try container.decodeIfPresent(String.self, forKey: .dataFolder) ?? ""
        url = try container.decodeIfPresent(String.self, forKey: .url)
        downloadedBytes = try container.decodeIfPresent(Int.self, forKey: .downloadedBytes)
        downloadBytes = try container.decodeIfPresent(Int.self, forKey: .downloadBytes)
        dataBytes = try container.decodeIfPresent(Int.self, forKey: .dataBytes)
        problem = try container.decodeIfPresent(MemoryProblem.self, forKey: .problem)
        error = try container.decodeIfPresent(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(version, forKey: .version)
        try container.encode(enabled, forKey: .enabled)
        try container.encode(state, forKey: .state)
        try container.encode(installed, forKey: .installed)
        try container.encode(executable, forKey: .executable)
        try container.encode(dataFolder, forKey: .dataFolder)
        try container.encodeIfPresent(url, forKey: .url)
        try container.encodeIfPresent(downloadedBytes, forKey: .downloadedBytes)
        try container.encodeIfPresent(downloadBytes, forKey: .downloadBytes)
        try container.encodeIfPresent(dataBytes, forKey: .dataBytes)
        try container.encodeIfPresent(problem, forKey: .problem)
        try container.encodeIfPresent(error, forKey: .error)
    }
}

/// AgentsToolkit.Domain.Memory.MachineMemory: what a server has of the shared memory: the store's build its agents run
/// as a client, whether it holds the link to this computer's store, and whether that store answers there now.
public struct MachineMemory: WireModel {
    /// The build unpacked on the machine; nil for none.
    public let version: String?
    /// The machine holds the store's address and its own key.
    public let connected: Bool
    /// The store answered through the link's port when asked.
    public let reachable: Bool
    /// The release archive the machine's build comes from, by its file name; nil where the store publishes none.
    public let archive: String?
    /// Why the last step for this machine failed (an upload, a key, the link); nil when none did.
    public let error: String?

    public init(version: String? = nil, connected: Bool = false, reachable: Bool = false, archive: String? = nil,
                error: String? = nil) {
        self.version = version
        self.connected = connected
        self.reachable = reachable
        self.archive = archive
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case version
        case connected
        case reachable
        case archive
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        version = try container.decodeIfPresent(String.self, forKey: .version)
        connected = try container.decodeIfPresent(Bool.self, forKey: .connected) ?? false
        reachable = try container.decodeIfPresent(Bool.self, forKey: .reachable) ?? false
        archive = try container.decodeIfPresent(String.self, forKey: .archive)
        error = try container.decodeIfPresent(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(version, forKey: .version)
        try container.encode(connected, forKey: .connected)
        try container.encode(reachable, forKey: .reachable)
        try container.encodeIfPresent(archive, forKey: .archive)
        try container.encodeIfPresent(error, forKey: .error)
    }
}

/// AgentsToolkit.Domain.Memory.MemoryImportGroup: notes of an agent's own memory that can be imported into the shared
/// memory (`memory.importPreview`): the notes of one type that one agent keeps for one project, counted.
public struct MemoryImportGroup: WireModel {
    /// The store's own project for what holds in every project: notes that are about no project go there.
    public static let allProjects = "_global"

    /// Whose notes they are.
    public let agent: AgentKind
    /// The store's project the notes would go to; `allProjects` for notes that are about no project.
    public let project: String
    /// The agent's type of the notes. Claude Code: `user`, `feedback`, `project`, `reference`; Codex: `summary`,
    /// `handbook`, `session`; Antigravity: `knowledge`; `other` for notes that name none.
    public let type: String
    /// How many notes there are.
    public let notes: Int
    /// How many of them were not imported yet, or changed since they were.
    public let new: Int

    public init(agent: AgentKind, project: String, type: String, notes: Int, new: Int) {
        self.agent = agent
        self.project = project
        self.type = type
        self.notes = notes
        self.new = new
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case project
        case type
        case notes
        case new
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        project = try container.decode(String.self, forKey: .project)
        type = try container.decode(String.self, forKey: .type)
        notes = try container.decodeIfPresent(Int.self, forKey: .notes) ?? 0
        new = try container.decodeIfPresent(Int.self, forKey: .new) ?? 0
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(project, forKey: .project)
        try container.encode(type, forKey: .type)
        try container.encode(notes, forKey: .notes)
        try container.encode(new, forKey: .new)
    }
}

/// AgentsToolkit.Domain.Memory.MemoryImportChoice: a group chosen for `memory.import`, as MemoryImportGroup names it.
public struct MemoryImportChoice: WireModel {
    public let agent: AgentKind
    public let project: String
    public let type: String

    public init(agent: AgentKind, project: String, type: String) {
        self.agent = agent
        self.project = project
        self.type = type
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case project
        case type
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        project = try container.decode(String.self, forKey: .project)
        type = try container.decode(String.self, forKey: .type)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(project, forKey: .project)
        try container.encode(type, forKey: .type)
    }
}

/// AgentsToolkit.Domain.Memory.MemoryImportResult: what `memory.import` did.
public struct MemoryImportResult: WireModel {
    /// Pages written into the store.
    public let written: Int
    /// Notes left alone: imported before, and the same since.
    public let unchanged: Int
    /// Notes the store did not take.
    public let failed: Int
    /// What the store said about the first note it did not take; nil when it took all.
    public let error: String?

    public init(written: Int, unchanged: Int, failed: Int, error: String? = nil) {
        self.written = written
        self.unchanged = unchanged
        self.failed = failed
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case written
        case unchanged
        case failed
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        written = try container.decodeIfPresent(Int.self, forKey: .written) ?? 0
        unchanged = try container.decodeIfPresent(Int.self, forKey: .unchanged) ?? 0
        failed = try container.decodeIfPresent(Int.self, forKey: .failed) ?? 0
        error = try container.decodeIfPresent(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(written, forKey: .written)
        try container.encode(unchanged, forKey: .unchanged)
        try container.encode(failed, forKey: .failed)
        try container.encodeIfPresent(error, forKey: .error)
    }
}
