// The shared toolkit's methods (docs/protocol/methods.md, Toolkit), kept in step with C#'s IToolkitApi by hand,
// beside BackendAPI.swift.

/// AgentsTray.Protocol.Api.IToolkitApi: one set of skills, rules, subagents and MCP servers kept in step across the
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
