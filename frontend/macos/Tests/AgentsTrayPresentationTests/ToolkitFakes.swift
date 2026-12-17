import AgentsTrayProtocol
import Foundation

@testable import AgentsTrayPresentation

/// The Toolkit page's calls for the models' tests: what was asked is kept, the answers are set.
@MainActor
final class FakeToolkitActions: ToolkitActions {
    /// What `toolkitInfo` answers; nil: the backend refuses.
    var info: ToolkitInfo? = ToolkitInfo()
    /// The previews answered in turn; nil in the queue: the backend refuses.
    var previews: [ToolkitPreviewInfo?] = []
    var merged = ToolkitMergeResult(done: true, info: ToolkitInfo(enabled: true))
    /// What `setSharedToolkit` answers: the refusal's words, or nil.
    var setError: String?

    private(set) var previewed: [(machine: String?, joining: String?, choices: [String: String]?)] = []
    private(set) var enabled: [[String: String]] = []
    private(set) var resolved: [[String: String]] = []
    private(set) var disables = 0
    private(set) var sets: [(machine: String?, id: String, connected: Bool, choices: [String: String]?)] = []

    func toolkitInfo() async throws -> ToolkitInfo {
        guard let info else { throw BackendError(.unavailable, "the toolkit cannot be read") }
        return info
    }

    func toolkitPreview(machineId: String?, joining: String?, choices: [String: String]?) async throws -> ToolkitPreviewInfo {
        previewed.append((machineId, joining, choices))
        guard !previews.isEmpty, let next = previews.removeFirst() else {
            throw BackendError(.unavailable, "the toolkit cannot be read")
        }
        return next
    }

    func enableToolkit(choices: [String: String]) async throws -> ToolkitMergeResult {
        enabled.append(choices)
        return merged
    }

    func disableToolkit() async throws -> ToolkitInfo {
        disables += 1
        return ToolkitInfo()
    }

    func resolveToolkit(choices: [String: String]) async throws -> ToolkitInfo {
        resolved.append(choices)
        return ToolkitInfo(enabled: true)
    }

    func setSharedToolkit(machineId: String?, id: String, connected: Bool, choices: [String: String]?) async throws -> String? {
        sets.append((machineId, id, connected, choices))
        return setError
    }
}
