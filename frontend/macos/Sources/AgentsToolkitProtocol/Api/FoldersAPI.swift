// The folder mappings' methods (docs/protocol/methods.md, Folders), kept in step with C#'s IFoldersApi by hand, beside
// BackendAPI.swift. The methods a local backend asks of a server's backend about its copies are not here: clients never
// call them.

/// AgentsToolkit.Protocol.Api.IFoldersApi: a local folder and its copy on a server, the files kept in step by Mutagen and
/// the history by git; the state comes as `folders.changed` (RemoteBackend.onFoldersChanged).
public struct FoldersAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// folders.list: every mapping, by machine, then local folder
    public func list() async throws -> [FolderState] {
        try await rpc.call(BackendMethod.foldersList, params: nil)
    }

    /// folders.mutagen: Mutagen as this computer has it (its version, whether it is downloaded, its daemon and the
    /// daemon's sessions); nothing is started for the answer
    public func mutagen() async throws -> MutagenInfo {
        try await rpc.call(BackendMethod.foldersMutagen, params: nil)
    }

    /// folders.map: without `answers` the review of a new mapping (nothing stored), or the mapping when there is one;
    /// with them the mapping stored, its copy made and its first pass started
    public func map(machineId: String, folder: String, answers: FolderAnswers? = nil) async throws -> FolderMapOutcome {
        try await rpc.call(BackendMethod.foldersMap,
                           params: FoldersMapParams(machineId: machineId, folder: folder, answers: answers))
    }

    /// folders.unmap: the mapping ended; its copy deleted on the server when `deleteCopy`, the local folder untouched
    public func unmap(machineId: String, folder: String, deleteCopy: Bool) async throws {
        try await rpc.perform(BackendMethod.foldersUnmap,
                              params: FoldersUnmapParams(machineId: machineId, folder: folder, deleteCopy: deleteCopy))
    }

    /// folders.setIgnores: the mapping's own patterns replaced
    public func setIgnores(machineId: String, folder: String, ignores: [String]) async throws -> FolderState {
        try await rpc.call(BackendMethod.foldersSetIgnores,
                           params: FoldersSetIgnoresParams(machineId: machineId, folder: folder, ignores: ignores))
    }

    /// folders.resolve: one conflict or diverged ref resolved, the losing side's version moved aside
    public func resolve(machineId: String, folder: String, resolution: FolderResolution) async throws -> FolderState {
        try await rpc.call(BackendMethod.foldersResolve,
                           params: FoldersResolveParams(machineId: machineId, folder: folder, resolution: resolution))
    }

    /// folders.exchange: the files flushed and the history exchanged now
    public func exchange(machineId: String, folder: String) async throws -> FolderState {
        try await rpc.call(BackendMethod.foldersExchange, params: FolderParams(machineId: machineId, folder: folder))
    }
}

/// A call about one mapping: its server and its local folder.
private struct FolderParams: Encodable, Sendable {
    let machineId: String
    let folder: String

    enum CodingKeys: String, CodingKey {
        case machineId
        case folder
    }
}

/// Without answers (left out) the call asks for the review.
private struct FoldersMapParams: Encodable, Sendable {
    let machineId: String
    let folder: String
    let answers: FolderAnswers?

    enum CodingKeys: String, CodingKey {
        case machineId
        case folder
        case answers
    }
}

private struct FoldersUnmapParams: Encodable, Sendable {
    let machineId: String
    let folder: String
    let deleteCopy: Bool

    enum CodingKeys: String, CodingKey {
        case machineId
        case folder
        case deleteCopy
    }
}

private struct FoldersSetIgnoresParams: Encodable, Sendable {
    let machineId: String
    let folder: String
    let ignores: [String]

    enum CodingKeys: String, CodingKey {
        case machineId
        case folder
        case ignores
    }
}

private struct FoldersResolveParams: Encodable, Sendable {
    let machineId: String
    let folder: String
    let resolution: FolderResolution

    enum CodingKeys: String, CodingKey {
        case machineId
        case folder
        case resolution
    }
}
