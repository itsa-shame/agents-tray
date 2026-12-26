// The memory browser's methods (docs/protocol/methods.md, memory.pages and the three after it), kept in step with C#'s
// IMemoryApi by hand.

extension MemoryAPI {
    /// memory.pages: the pages of every project, the last changed first; with a query those that have every word of it
    public func pages(query: String?) async throws -> [MemoryPageInfo] {
        try await rpc.call(BackendMethod.memoryPages, params: MemoryPagesParams(query: query))
    }

    /// memory.page: a page's text and versions; refused when the page is there no more
    public func page(workspace: String, project: String, path: String) async throws -> MemoryPageText {
        try await rpc.call(BackendMethod.memoryPage,
                           params: MemoryPageParams(workspace: workspace, project: project, path: path))
    }

    /// memory.pageDiff: what a version changed against the one before it; empty for the first
    public func pageDiff(workspace: String, project: String, path: String, versionId: String) async throws
        -> [MemoryDiffLine]
    {
        try await rpc.call(BackendMethod.memoryPageDiff,
                           params: MemoryPageParams(workspace: workspace, project: project, path: path,
                                                    versionId: versionId))
    }

    /// memory.savePage: a page's edited text over the version it was made from; one changed since is left as it is
    public func savePage(workspace: String, project: String, path: String, versionId: String, body: String) async throws
        -> MemorySaveOutcome
    {
        try await rpc.call(BackendMethod.memorySavePage,
                           params: MemoryPageParams(workspace: workspace, project: project, path: path,
                                                    versionId: versionId, body: body))
    }
}

private struct MemoryPagesParams: Encodable, Sendable {
    let query: String?
}

private struct MemoryPageParams: Encodable, Sendable {
    let workspace: String
    let project: String
    let path: String
    var versionId: String?
    var body: String?
}
