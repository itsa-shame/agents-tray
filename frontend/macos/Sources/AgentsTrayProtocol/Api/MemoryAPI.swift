// The shared memory's methods (docs/protocol/methods.md, Memory), kept in step with C#'s IMemoryApi by hand, beside
// BackendAPI.swift.

/// AgentsTray.Protocol.Api.IMemoryApi: one store on this computer for every connected subscription and agent; its
/// state comes as `memory.changed` (RemoteBackend.onMemoryChanged).
public struct MemoryAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// memory.info: the store as it stands, with its data folder's size; nothing is started for the answer
    public func info() async throws -> MemoryInfo {
        try await rpc.call(BackendMethod.memoryInfo, params: nil)
    }

    /// memory.setEnabled: the setting saved, then the store started or stopped; the rest follows as `memory.changed`
    public func setEnabled(_ enabled: Bool) async throws -> MemoryInfo {
        try await rpc.call(BackendMethod.memorySetEnabled, params: MemorySetEnabledParams(enabled: enabled))
    }

    /// memory.clear: everything the store holds removed (pages, sessions, observations, the servers' keys) and the
    /// record of what was imported forgotten; the store is stopped for it and started again when enabled
    public func clear() async throws -> MemoryInfo {
        try await rpc.call(BackendMethod.memoryClear, params: nil)
    }

    /// memory.importPreview: what Claude Code's own memory here holds, by project and type; needs the running store
    public func importPreview() async throws -> [MemoryImportGroup] {
        try await rpc.call(BackendMethod.memoryImportPreview, params: nil)
    }

    /// memory.import: the notes of the chosen groups written into the store
    public func importNotes(choices: [MemoryImportChoice]) async throws -> MemoryImportResult {
        try await rpc.call(BackendMethod.memoryImport, params: MemoryImportParams(choices: choices))
    }
}

private struct MemorySetEnabledParams: Encodable, Sendable {
    let enabled: Bool

    enum CodingKeys: String, CodingKey {
        case enabled
    }
}

private struct MemoryImportParams: Encodable, Sendable {
    let choices: [MemoryImportChoice]

    enum CodingKeys: String, CodingKey {
        case choices
    }
}
