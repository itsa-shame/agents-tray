import AgentsToolkitPresentation
import AgentsToolkitProtocol
import Foundation

/// The shared memory (docs/shared-memory/PLAN.md): Settings › Agents › Memory reads the store's facts, switches it and
/// imports Claude Code's notes over the backend's `memory.*`. A refusal goes back to the page, which words it (the
/// Windows client's AgentActions.Memory).
extension AppActions: MemoryActions {
    func memoryInfo() async throws -> MemoryInfo {
        try await backend.api.memory.info()
    }

    func setMemoryEnabled(_ enabled: Bool) async throws -> MemoryInfo {
        try await backend.api.memory.setEnabled(enabled)
    }

    func cleanMemory() async throws -> MemoryInfo? {
        let texts = texts
        guard await Dialogs.shared.confirm(texts.memoryCleanTitle, texts.memoryCleanText,
                                           accept: texts.memoryCleanAccept, cancel: texts.cancel, destructive: true)
        else { return nil }
        return try await backend.api.memory.clear()
    }

    func memoryImportPreview() async throws -> [MemoryImportGroup] {
        try await backend.api.memory.importPreview()
    }

    func importMemory(_ choices: [MemoryImportChoice]) async throws -> MemoryImportResult {
        try await backend.api.memory.importNotes(choices: choices)
    }

    func openMemoryBrowser() {
        openMemoryWindow?()
    }
}

/// The memory browser (docs/memory-browser/PLAN.md): the pages over the backend's `memory.*` and the names of who wrote
/// them. A refusal goes back to the window, which words it.
extension AppActions: MemoryBrowserActions {
    func memoryPages(_ query: String) async throws -> [MemoryPageInfo] {
        try await backend.api.memory.pages(query: query)
    }

    func memoryPage(_ page: MemoryPageInfo) async throws -> MemoryPageText {
        try await backend.api.memory.page(workspace: page.workspace, project: page.project, path: page.path)
    }

    func memoryPageDiff(_ page: MemoryPageInfo, versionId: String) async throws -> [MemoryDiffLine] {
        try await backend.api.memory.pageDiff(workspace: page.workspace, project: page.project, path: page.path,
                                              versionId: versionId)
    }

    func saveMemoryPage(_ page: MemoryPageInfo, versionId: String, body: String) async throws -> MemorySaveOutcome {
        try await backend.api.memory.savePage(workspace: page.workspace, project: page.project, path: page.path,
                                              versionId: versionId, body: body)
    }

    func dropMemoryEdit() async -> Bool {
        let texts = texts
        return await Dialogs.shared.confirm(texts.memoryDropTitle, texts.memoryDropText, accept: texts.memoryDropAccept,
                                            cancel: texts.cancel, destructive: true)
    }

    func memoryWriterName(_ writer: MemoryWriter) -> String {
        let texts = texts
        let accounts = backend.state.accounts.accounts
        return texts.memoryWriter(
            writer,
            account: { id in accounts.first { $0.machineId == nil && $0.id == id }.map(texts.accountName) },
            machine: { id in machines?().first { $0.id == id }?.name ?? id })
    }
}
