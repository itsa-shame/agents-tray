import AgentsToolkitProtocol
import Foundation

/// Where a finished session of a server ran, as Recent and the history show it (U20): the server's name and the local
/// folder its copy is of. A session resumes through that local folder, as a new agent starts there; its server path
/// alone is not a folder on this computer.
public struct RecentPlaces: Sendable, Equatable {
    public static let none = RecentPlaces(folders: [], machines: [])

    public let folders: [FolderState]
    public let machines: [Machine]

    public init(folders: [FolderState], machines: [Machine]) {
        self.folders = folders
        self.machines = machines
    }

    /// The mapping whose server copy is the session's folder; nil for this computer's sessions or none left.
    public func mappingOf(_ session: RecentSession) -> FolderState? {
        FolderMark.mapping(machineId: session.machineId, serverFolder: session.cwd, in: folders)
    }

    /// The server's name; "" for this computer, the id while the machine is not known yet.
    public func machineName(_ machineId: String?) -> String {
        guard let machineId, !MachineIds.isLocal(machineId) else { return "" }
        return machines.first { $0.id == machineId }?.name ?? machineId
    }
}
