import AgentsToolkitProtocol
import Foundation

/// The folder mappings as the app knows them (docs/protocol/methods.md, Folders): `folders.list` once connected and
/// after a reconnect, each `folders.changed` replacing them whole. A list asked before a change came is older than that
/// change, so its answer is dropped.
public struct FolderMappings: Sendable, Equatable {
    public static let none = FolderMappings(folders: [], changes: 0)

    public let folders: [FolderState]
    /// How many `folders.changed` came: what a list asks with, to tell whether its answer is still the latest.
    public let changes: Int

    private init(folders: [FolderState], changes: Int) {
        self.folders = folders
        self.changes = changes
    }

    /// `folders.changed`: every mapping as the backend has them now.
    public func changed(_ folders: [FolderState]) -> FolderMappings {
        FolderMappings(folders: folders, changes: changes + 1)
    }

    /// `folders.list`'s answer to a call made when `askedAt` changes had come: kept unless a change came since.
    public func listed(_ folders: [FolderState], askedAt: Int) -> FolderMappings {
        askedAt == changes ? FolderMappings(folders: folders, changes: changes) : self
    }
}
