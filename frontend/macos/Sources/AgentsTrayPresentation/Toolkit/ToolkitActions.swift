import AgentsTrayProtocol
import Foundation

/// What Settings › Agents › Shared toolkit and its sheet ask of the app (its actions over the backend's `toolkit.*`;
/// the Windows client's IToolkitActions). Each throws when the backend refuses; the page and the sheet word it.
@MainActor
public protocol ToolkitActions: AnyObject {
    /// The toolkit as the last pass left it (`toolkit.info`).
    func toolkitInfo() async throws -> ToolkitInfo
    /// What a merge would do: the first one (no `joining`), or a subscription joining (`toolkit.mergePreview`).
    func toolkitPreview(machineId: String?, joining: String?, choices: [String: String]?) async throws -> ToolkitPreviewInfo
    /// The first merge with the choices, then the setting (`toolkit.enable`).
    func enableToolkit(choices: [String: String]) async throws -> ToolkitMergeResult
    /// The setting off; the folders keep what they hold (`toolkit.disable`).
    func disableToolkit() async throws -> ToolkitInfo
    /// The open conflicts settled (`toolkit.resolve`).
    func resolveToolkit(choices: [String: String]) async throws -> ToolkitInfo
    /// A subscription connected (joining as a merge with the choices) or taken off (`subscriptions.setSharedToolkit`);
    /// the refusal in words, or nil.
    func setSharedToolkit(machineId: String?, id: String, connected: Bool, choices: [String: String]?) async throws -> String?
}
