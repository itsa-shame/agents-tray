import AgentsToolkitProtocol
import Foundation

/// What the folder screens ask of the app (its actions over the backend's `folders.*`). A failure is told by the app in
/// an alert, except where a method returns the error text for the screen to show.
@MainActor
public protocol FoldersActions: AnyObject {
    /// Picks a local folder, reviews it in the review window and maps it to the server.
    func mapFolder(machineId: String) async
    /// After a question (keep the copy or delete it), ends the mapping.
    func unmap(_ folder: FolderState) async
    /// The mapping's own patterns replaced; the error text, or nil when they were saved.
    func setIgnores(_ folder: FolderState, _ ignores: [String]) async -> String?
    func resolve(_ folder: FolderState, _ resolution: FolderResolution) async
    /// The files flushed and the history exchanged now.
    func exchange(_ folder: FolderState) async
    /// Mutagen as this computer has it (`folders.mutagen`): its version, its daemon and the daemon's sessions; throws
    /// when the backend could not tell.
    func mutagen() async throws -> MutagenInfo
    /// A local folder in the Finder.
    func openFolder(_ folder: String)
}
