import AgentsToolkitPresentation
import AgentsToolkitProtocol
import Foundation

/// The shared toolkit (docs/shared-toolkit/PLAN.md): Settings › Agents › Shared toolkit and its sheet over the
/// backend's `toolkit.*` and `subscriptions.setSharedToolkit`. A refusal goes back to the page or the sheet, which
/// word it (the Windows client's AgentActions.Toolkit).
extension AppActions: ToolkitActions {
    func toolkitInfo() async throws -> ToolkitInfo {
        try await backend.api.toolkit.info()
    }

    func toolkitPreview(machineId: String?, joining: String?, choices: [String: String]?) async throws -> ToolkitPreviewInfo {
        try await backend.api.toolkit.mergePreview(machineId: machineId, joining: joining, choices: choices)
    }

    func enableToolkit(choices: [String: String]) async throws -> ToolkitMergeResult {
        try await backend.api.toolkit.enable(choices: choices)
    }

    func disableToolkit() async throws -> ToolkitInfo {
        try await backend.api.toolkit.disable()
    }

    func resolveToolkit(choices: [String: String]) async throws -> ToolkitInfo {
        try await backend.api.toolkit.resolve(choices: choices)
    }

    func toolkitHistory(before: String?, limit: Int, key: String?) async throws -> ToolkitHistoryPageInfo {
        try await backend.api.toolkit.history(before: before, limit: limit, key: key)
    }

    func toolkitChange(id: String) async throws -> ToolkitChangeInfo {
        try await backend.api.toolkit.change(id: id)
    }

    func restoreToolkit(id: String, key: String) async throws -> ToolkitInfo {
        try await backend.api.toolkit.restore(id: id, key: key)
    }

    func undoToolkit(id: String) async throws -> ToolkitUndoResult {
        try await backend.api.toolkit.undo(id: id)
    }

    func clearToolkitHistory() async throws -> ToolkitInfo {
        try await backend.api.toolkit.clearHistory()
    }

    func setSharedToolkit(machineId: String?, id: String, connected: Bool, choices: [String: String]?) async throws -> String? {
        let change = try await backend.api.subscriptions.setSharedToolkit(machineId: machineId, id: id,
                                                                          connected: connected, choices: choices)
        return change.error.map { texts.errorText($0) }
    }
}
