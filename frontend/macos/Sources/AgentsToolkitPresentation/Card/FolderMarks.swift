import AgentsToolkitProtocol
import Foundation

/// What a server session's line says about its folder's copy (the mapping on the session's machine whose copy is the
/// session's working folder): the server out of reach first, then a problem, then something to resolve (a conflict, or
/// a branch that moved on both sides: it is resolved the same way, R7), then what the mapping is doing; nothing while
/// the files are in step or a change is on its way.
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
        if folder.problems.contains(where: { !isDiverged($0) }) { return .problem }
        if needsResolving(folder) { return .conflicts }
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
        mapping(machineId: machineId, serverFolder: cwd, in: folders).flatMap { of($0) }
    }

    /// The mapping whose copy on `machineId` is `serverFolder` (a server's session or recent session); nil for this
    /// computer and for a folder no mapping holds.
    public static func mapping(machineId: String?, serverFolder: String, in folders: [FolderState]) -> FolderState? {
        guard let machineId, !MachineIds.isLocal(machineId) else { return nil }
        return folders.first { $0.machineId == machineId && $0.serverFolder == serverFolder }
    }

    /// The folder has conflicts or a branch that moved on both sides: something for the user to resolve.
    public static func needsResolving(_ folder: FolderState?) -> Bool {
        guard let folder else { return false }
        return !folder.conflicts.isEmpty || folder.problems.contains(where: isDiverged)
    }

    /// How many things to resolve: the conflicts and the branches that moved on both sides.
    public static func toResolve(_ folder: FolderState) -> Int {
        folder.conflicts.count + folder.problems.filter(isDiverged).count
    }

    /// A branch or tag that moved on both sides: resolved like a conflict, not a problem of the synchronization.
    public static func isDiverged(_ problem: FolderProblem) -> Bool {
        problem.kind == .diverged
    }
}
