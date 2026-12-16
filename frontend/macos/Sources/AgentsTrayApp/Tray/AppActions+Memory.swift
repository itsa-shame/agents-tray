import AgentsTrayPresentation
import AgentsTrayProtocol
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
}
