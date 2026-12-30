// Mutagen's facts for the settings page (docs/protocol/types.md: MutagenInfo, MutagenSessionInfo), kept in step with
// C#'s AgentsToolkit.Domain.Folders by hand.

import Foundation

/// AgentsToolkit.Domain.Folders.MutagenInfo: Mutagen as this computer has it (`folders.mutagen`): the tool the folder
/// mappings' files are kept in step with. The tray downloads its pinned version on first use and runs its daemon in
/// its own data folder.
public struct MutagenInfo: WireModel {
    /// The version the tray uses.
    public let version: String
    /// Whether that version is downloaded and unpacked here.
    public let installed: Bool
    /// Where its program is (or will be).
    public let executable: String
    /// Its data folder: the daemon's lock and channel, the sessions, what a side receives.
    public let dataFolder: String
    /// Whether the tray's daemon runs now (it runs while a mapping exists).
    public let daemonRunning: Bool
    /// The daemon's sessions as Mutagen lists them; empty without a daemon.
    public let sessions: [MutagenSessionInfo]
    /// Why the sessions could not be read; nil when they were, or no daemon runs.
    public let error: String?

    public init(version: String, installed: Bool = false, executable: String = "", dataFolder: String = "",
                daemonRunning: Bool = false, sessions: [MutagenSessionInfo] = [], error: String? = nil) {
        self.version = version
        self.installed = installed
        self.executable = executable
        self.dataFolder = dataFolder
        self.daemonRunning = daemonRunning
        self.sessions = sessions
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case version
        case installed
        case executable
        case dataFolder
        case daemonRunning
        case sessions
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        version = try container.decode(String.self, forKey: .version)
        installed = try container.decodeIfPresent(Bool.self, forKey: .installed) ?? false
        executable = try container.decodeIfPresent(String.self, forKey: .executable) ?? ""
        dataFolder = try container.decodeIfPresent(String.self, forKey: .dataFolder) ?? ""
        daemonRunning = try container.decodeIfPresent(Bool.self, forKey: .daemonRunning) ?? false
        sessions = try container.decodeIfPresent([MutagenSessionInfo].self, forKey: .sessions) ?? []
        error = try container.decodeIfPresent(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(version, forKey: .version)
        try container.encode(installed, forKey: .installed)
        try container.encode(executable, forKey: .executable)
        try container.encode(dataFolder, forKey: .dataFolder)
        try container.encode(daemonRunning, forKey: .daemonRunning)
        try container.encode(sessions, forKey: .sessions)
        try container.encodeIfPresent(error, forKey: .error)
    }
}

/// AgentsToolkit.Domain.Folders.MutagenSessionInfo: one of the daemon's sessions in Mutagen's own words, with the mapping
/// it keeps in step (none for a session no mapping owns).
public struct MutagenSessionInfo: WireModel {
    public let name: String
    /// Mutagen's id of it (`sync_…`).
    public let identifier: String
    /// Its status as Mutagen names it (`watching`, `scanning`, `staging-beta`…); shown as it is.
    public let status: String
    /// The mapping's machine; nil for a session no mapping owns (it is ended at the next round).
    public let machineId: String?
    /// The mapping's folder on this computer.
    public let localFolder: String?
    public let paused: Bool
    /// Whether Mutagen's side on the server is connected.
    public let serverConnected: Bool
    /// The synchronization cycles that ended well since the session was made.
    public let successfulCycles: Int
    public let conflicts: Int
    /// What this computer's side counted at its last scan.
    public let localFiles: Int
    public let localBytes: Int
    /// What the server's side counted at its last scan.
    public let serverFiles: Int
    public let serverBytes: Int
    /// The last error Mutagen reports for the session.
    public let lastError: String?

    public init(name: String, identifier: String, status: String, machineId: String? = nil, localFolder: String? = nil,
                paused: Bool = false, serverConnected: Bool = false, successfulCycles: Int = 0, conflicts: Int = 0,
                localFiles: Int = 0, localBytes: Int = 0, serverFiles: Int = 0, serverBytes: Int = 0,
                lastError: String? = nil) {
        self.name = name
        self.identifier = identifier
        self.status = status
        self.machineId = machineId
        self.localFolder = localFolder
        self.paused = paused
        self.serverConnected = serverConnected
        self.successfulCycles = successfulCycles
        self.conflicts = conflicts
        self.localFiles = localFiles
        self.localBytes = localBytes
        self.serverFiles = serverFiles
        self.serverBytes = serverBytes
        self.lastError = lastError
    }

    private enum CodingKeys: String, CodingKey {
        case name
        case identifier
        case status
        case machineId
        case localFolder
        case paused
        case serverConnected
        case successfulCycles
        case conflicts
        case localFiles
        case localBytes
        case serverFiles
        case serverBytes
        case lastError
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        name = try container.decode(String.self, forKey: .name)
        identifier = try container.decode(String.self, forKey: .identifier)
        status = try container.decode(String.self, forKey: .status)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
        localFolder = try container.decodeIfPresent(String.self, forKey: .localFolder)
        paused = try container.decodeIfPresent(Bool.self, forKey: .paused) ?? false
        serverConnected = try container.decodeIfPresent(Bool.self, forKey: .serverConnected) ?? false
        successfulCycles = try container.decodeIfPresent(Int.self, forKey: .successfulCycles) ?? 0
        conflicts = try container.decodeIfPresent(Int.self, forKey: .conflicts) ?? 0
        localFiles = try container.decodeIfPresent(Int.self, forKey: .localFiles) ?? 0
        localBytes = try container.decodeIfPresent(Int.self, forKey: .localBytes) ?? 0
        serverFiles = try container.decodeIfPresent(Int.self, forKey: .serverFiles) ?? 0
        serverBytes = try container.decodeIfPresent(Int.self, forKey: .serverBytes) ?? 0
        lastError = try container.decodeIfPresent(String.self, forKey: .lastError)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(name, forKey: .name)
        try container.encode(identifier, forKey: .identifier)
        try container.encode(status, forKey: .status)
        try container.encodeIfPresent(machineId, forKey: .machineId)
        try container.encodeIfPresent(localFolder, forKey: .localFolder)
        try container.encode(paused, forKey: .paused)
        try container.encode(serverConnected, forKey: .serverConnected)
        try container.encode(successfulCycles, forKey: .successfulCycles)
        try container.encode(conflicts, forKey: .conflicts)
        try container.encode(localFiles, forKey: .localFiles)
        try container.encode(localBytes, forKey: .localBytes)
        try container.encode(serverFiles, forKey: .serverFiles)
        try container.encode(serverBytes, forKey: .serverBytes)
        try container.encodeIfPresent(lastError, forKey: .lastError)
    }
}
