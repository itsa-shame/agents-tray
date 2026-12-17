import AgentsTrayPresentation
import AgentsTrayProtocol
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

    func setSharedToolkit(machineId: String?, id: String, connected: Bool, choices: [String: String]?) async throws -> String? {
        let change = try await backend.api.subscriptions.setSharedToolkit(machineId: machineId, id: id,
                                                                          connected: connected, choices: choices)
        return change.error.map { texts.errorText($0) }
    }
}
