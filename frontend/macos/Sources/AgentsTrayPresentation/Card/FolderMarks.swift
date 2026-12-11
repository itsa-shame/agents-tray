import AgentsTrayProtocol
import Foundation

/// What a server session's line says about its folder's copy (the mapping on the session's machine whose copy is the
/// session's working folder): the server out of reach first, then a problem, then a conflict, then what the mapping is
/// doing; nothing while the files are in step or a change is on its way.
public enum FolderMark: Sendable, Hashable, CaseIterable {
    case paused
    case problem
    case conflicts
    case preparing
    case firstPass
    case stopped

    /// A mapping's mark; nil when it is in step or syncing without a problem or a conflict.
    public static func of(_ folder: FolderState) -> FolderMark? {
        if folder.activity == .paused { return .paused }
        if !folder.problems.isEmpty { return .problem }
        if !folder.conflicts.isEmpty { return .conflicts }
        return switch folder.activity {
        case .preparing: .preparing
        case .firstPass: .firstPass
        case .stopped: .stopped
        case .inStep, .syncing, .paused: nil
        }
    }

    /// The mark of a server session in `cwd` on `machineId`: its folder's mapping's; nil for this computer's sessions
    /// and for a folder no mapping holds.
    public static func of(machineId: String?, cwd: String, in folders: [FolderState]) -> FolderMark? {
        guard let machineId, !MachineIds.isLocal(machineId) else { return nil }
        return folders.first { $0.machineId == machineId && $0.serverFolder == cwd }.flatMap { of($0) }
    }
}
