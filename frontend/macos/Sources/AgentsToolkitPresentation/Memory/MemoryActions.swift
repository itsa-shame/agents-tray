import AgentsToolkitProtocol
import Foundation

/// What Settings › Agents › Memory asks of the app (its actions over the backend's `memory.*`). Each throws when the
/// backend refuses; the page words the refusal.
@MainActor
public protocol MemoryActions: AnyObject {
    /// The shared memory's store as it stands, with its data folder's size (`memory.info`).
    func memoryInfo() async throws -> MemoryInfo
    /// The setting saved and the store started or stopped (`memory.setEnabled`).
    func setMemoryEnabled(_ enabled: Bool) async throws -> MemoryInfo
    /// Asks whether everything in the shared memory may go, and removes it (`memory.clear`); nil when the answer
    /// was no.
    func cleanMemory() async throws -> MemoryInfo?
    /// Opens the memory browser in its window, or brings it forward (docs/memory-browser/PLAN.md).
    func openMemoryBrowser()
    /// What the agents' own memory here holds, by project and type (`memory.importPreview`).
    func memoryImportPreview() async throws -> [MemoryImportGroup]
    /// The notes of the chosen groups written into the store (`memory.import`).
    func importMemory(_ choices: [MemoryImportChoice]) async throws -> MemoryImportResult
}
