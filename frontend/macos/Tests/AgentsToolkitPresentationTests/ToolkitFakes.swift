import AgentsToolkitProtocol
import Foundation

@testable import AgentsToolkitPresentation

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

    /// The history's pages answered in turn; nil in the queue: the backend refuses; none left: an empty page.
    var pages: [ToolkitHistoryPageInfo?] = []
    /// The changes by id; another id is refused.
    var changes: [String: ToolkitChangeInfo] = [:]
    /// What an undo answers it left as it is.
    var undoLeft: [String] = []
    private(set) var historyAsked: [(before: String?, limit: Int, key: String?)] = []
    private(set) var restored: [(id: String, key: String)] = []
    private(set) var undone: [String] = []
    private(set) var clears = 0

    func toolkitHistory(before: String?, limit: Int, key: String?) async throws -> ToolkitHistoryPageInfo {
        historyAsked.append((before, limit, key))
        guard !pages.isEmpty else { return ToolkitHistoryPageInfo(records: []) }
        guard let page = pages.removeFirst() else { throw BackendError(.unavailable, "the history cannot be read") }
        return page
    }

    func toolkitChange(id: String) async throws -> ToolkitChangeInfo {
        guard let change = changes[id] else { throw BackendError(.unavailable, "the history cannot be read") }
        return change
    }

    func restoreToolkit(id: String, key: String) async throws -> ToolkitInfo {
        restored.append((id, key))
        return ToolkitInfo(enabled: true, lastChange: "restored")
    }

    func undoToolkit(id: String) async throws -> ToolkitUndoResult {
        undone.append(id)
        return ToolkitUndoResult(info: ToolkitInfo(enabled: true), left: undoLeft)
    }

    func clearToolkitHistory() async throws -> ToolkitInfo {
        clears += 1
        return ToolkitInfo(enabled: true, lastChange: "cleared")
    }
}
