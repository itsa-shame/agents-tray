// The shared toolkit's methods (docs/protocol/methods.md, Toolkit), kept in step with C#'s IToolkitApi by hand,
// beside BackendAPI.swift.

/// AgentsToolkit.Protocol.Api.IToolkitApi: one set of skills, rules, subagents and MCP servers kept in step across the
/// connected subscriptions; its state comes as `toolkit.changed` (RemoteBackend.onToolkitChanged).
public struct ToolkitAPI: Sendable {
    private let rpc: any RpcCalling

    public init(rpc: any RpcCalling) {
        self.rpc = rpc
    }

    /// toolkit.info: the toolkit as the last pass left it
    public func info() async throws -> ToolkitInfo {
        try await rpc.call(BackendMethod.toolkitInfo, params: nil)
    }

    /// toolkit.mergePreview: what a merge would do, nothing written: the first one (no `joining`), or a subscription
    /// (`machineId`, `joining`) joining the enabled toolkit; with `choices`, the changes after them
    public func mergePreview(machineId: String? = nil, joining: String? = nil,
                             choices: [String: String]? = nil) async throws -> ToolkitPreviewInfo {
        try await rpc.call(BackendMethod.toolkitMergePreview,
                           params: ToolkitPreviewParams(machineId: machineId, joining: joining, choices: choices))
    }

    /// toolkit.enable: the first merge with a variant for each conflict, then the setting; refused (`done` false,
    /// nothing written) while a conflict has no choice
    public func enable(choices: [String: String]) async throws -> ToolkitMergeResult {
        try await rpc.call(BackendMethod.toolkitEnable, params: ToolkitChoicesParams(choices: choices))
    }

    /// toolkit.disable: the setting off; every folder keeps what it holds
    public func disable() async throws -> ToolkitInfo {
        try await rpc.call(BackendMethod.toolkitDisable, params: nil)
    }

    /// toolkit.resolve: the open conflicts settled with the chosen variants
    public func resolve(choices: [String: String]) async throws -> ToolkitInfo {
        try await rpc.call(BackendMethod.toolkitResolve, params: ToolkitChoicesParams(choices: choices))
    }

    /// toolkit.history: a page of the history (docs/toolkit-history/PLAN.md), the newest change first: the changes
    /// older than `before`, only those of `key` (`kind/name`) when it is given
    public func history(before: String? = nil, limit: Int, key: String? = nil) async throws -> ToolkitHistoryPageInfo {
        try await rpc.call(BackendMethod.toolkitHistory, params: ToolkitHistoryParams(before: before, limit: limit, key: key))
    }

    /// toolkit.change: one change with the diff of each entry
    public func change(id: String) async throws -> ToolkitChangeInfo {
        try await rpc.call(BackendMethod.toolkitChange, params: ToolkitRecordParams(id: id, key: nil))
    }

    /// toolkit.restore: the entry's value after the change back into every connected folder
    public func restore(id: String, key: String) async throws -> ToolkitInfo {
        try await rpc.call(BackendMethod.toolkitRestore, params: ToolkitRecordParams(id: id, key: key))
    }

    /// toolkit.undo: the values before the change back where nothing changed them since
    public func undo(id: String) async throws -> ToolkitUndoResult {
        try await rpc.call(BackendMethod.toolkitUndo, params: ToolkitRecordParams(id: id, key: nil))
    }

    /// toolkit.clearHistory: every record forgotten; the history starts again from the present set
    public func clearHistory() async throws -> ToolkitInfo {
        try await rpc.call(BackendMethod.toolkitClearHistory, params: nil)
    }
}

private struct ToolkitHistoryParams: Encodable, Sendable {
    let before: String?
    let limit: Int
    let key: String?

    enum CodingKeys: String, CodingKey {
        case before
        case limit
        case key
    }
}

private struct ToolkitRecordParams: Encodable, Sendable {
    let id: String
    let key: String?

    enum CodingKeys: String, CodingKey {
        case id
        case key
    }
}

private struct ToolkitPreviewParams: Encodable, Sendable {
    let machineId: String?
    let joining: String?
    let choices: [String: String]?

    enum CodingKeys: String, CodingKey {
        case machineId
        case joining
        case choices
    }
}

private struct ToolkitChoicesParams: Encodable, Sendable {
    let choices: [String: String]

    enum CodingKeys: String, CodingKey {
        case choices
    }
}
