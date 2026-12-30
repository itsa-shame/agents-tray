import AgentsToolkitProtocol
import Foundation

/// A subscription's switch of the common memory (docs/shared-memory/PLAN.md; the Windows client's
/// SettingsViewModel.SharedMemory.cs): the subscription's sheet has it, saved by the sheet's Save.
extension SettingsModel {
    /// What the switch does, with the switch as ticked in the subscription's sheet; that nothing is written while
    /// shared memory is off on this computer; for Codex, that the new hooks wait for a review there.
    func memoryConnectionHelp(_ tile: AccountRow, _ connected: Bool) -> String {
        if config?.sharedMemory != true { return "\(texts.memoryConnectHelp) \(texts.memoryConnectOff)" }
        return connected && tile.agent == .codex
            ? "\(texts.memoryConnectHelp) \(texts.memoryConnectCodex)"
            : texts.memoryConnectHelp
    }
}
