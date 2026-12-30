import AgentsToolkitProtocol
import Foundation

/// The texts of the folder mappings: a server session's mark for its folder's copy, and a mapping a launch could not
/// make.
extension Texts {
    public var filesPaused: String { text("FilesPaused") }
    public var filesProblem: String { text("FilesProblem") }
    public var filesConflicts: String { text("FilesConflicts") }
    public var filesPreparing: String { text("FilesPreparing") }
    public var filesFirstPass: String { text("FilesFirstPass") }
    public var filesStopped: String { text("FilesStopped") }
    /// `{0}`: the refusal's detail (the pattern, git's message).
    public var folderMapRefused: String { text("FolderMapRefused") }

    /// What a session's line says about its folder's copy ("files: copying").
    public func folderMark(_ mark: FolderMark) -> String {
        switch mark {
        case .paused: filesPaused
        case .problem: filesProblem
        case .conflicts: filesConflicts
        case .preparing: filesPreparing
        case .firstPass: filesFirstPass
        case .stopped: filesStopped
        }
    }
}
