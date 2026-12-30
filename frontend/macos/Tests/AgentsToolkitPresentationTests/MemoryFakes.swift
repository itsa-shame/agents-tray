import AgentsToolkitProtocol
import Foundation

@testable import AgentsToolkitPresentation

/// The Memory page's calls for the models' tests: what was asked is kept, the answers are set.
@MainActor
final class FakeMemoryActions: MemoryActions {
    /// What `memoryInfo` answers; nil: the backend refuses.
    var info: MemoryInfo? = MemoryInfo(version: "3.7.5")
    /// What `setMemoryEnabled` answers for a value; nil: the backend refuses.
    var answer: (Bool) -> MemoryInfo? = { enabled in
        MemoryInfo(version: "3.7.5", enabled: enabled, state: enabled ? .downloading : .off)
    }
    private(set) var asked: [Bool] = []
    /// What `memoryImportPreview` answers; nil: the backend refuses.
    var groups: [MemoryImportGroup]? = []
    /// What `importMemory` answers; nil: the backend refuses.
    var imported: MemoryImportResult? = MemoryImportResult(written: 0, unchanged: 0, failed: 0)
    private(set) var chosen: [[MemoryImportChoice]] = []

    func memoryInfo() async throws -> MemoryInfo {
        guard let info else { throw BackendError(.unavailable, "no answer") }
        return info
    }

    func setMemoryEnabled(_ enabled: Bool) async throws -> MemoryInfo {
        asked.append(enabled)
        guard let next = answer(enabled) else { throw BackendError(.unavailable, "the disk is full") }
        return next
    }

    /// What `cleanMemory` answers: nil for a no to the question.
    var cleanedInfo: MemoryInfo? = MemoryInfo(version: "3.7.5", enabled: true, state: .running, installed: true,
                                             dataBytes: 0)
    /// Set: the backend refuses the clean.
    var cleanRefused = false
    private(set) var cleans = 0

    func cleanMemory() async throws -> MemoryInfo? {
        cleans += 1
        if cleanRefused { throw BackendError(.unavailable, "the store's data was not removed") }
        return cleanedInfo
    }

    private(set) var browsed = 0

    func openMemoryBrowser() {
        browsed += 1
    }

    func memoryImportPreview() async throws -> [MemoryImportGroup] {
        guard let groups else { throw BackendError(.unavailable, "the folder cannot be read") }
        return groups
    }

    func importMemory(_ choices: [MemoryImportChoice]) async throws -> MemoryImportResult {
        chosen.append(choices)
        guard let imported else { throw BackendError(.unavailable, "the store is off") }
        return imported
    }
}
