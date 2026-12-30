import AgentsToolkitProtocol
import Foundation

/// Settings › Agents › Shared toolkit: the page's model is `toolkit`; this part names the toolkit's folders for it
/// ("Work (Claude)", on a server "Work (Codex) · build-box") and keeps its rows with the subscriptions.
extension SettingsModel {
    /// The name of a toolkit folder (`<machine>/<subscription>`); the id itself when it is not known.
    func toolkitFolderName(_ folderId: String) -> String {
        let parts = folderId.split(separator: "/", maxSplits: 1).map(String.init)
        guard parts.count == 2 else { return folderId }
        let machineId = parts[0] == MachineIds.local ? nil : parts[0]
        guard let tile = tiles.first(where: { $0.id == parts[1] && $0.machineId == machineId }) else { return folderId }
        let agent = tile.agent.displayName
        guard let machineId else { return Texts.format(texts.toolkitFolderName, tile.name, agent) }
        let server = allMachines.first { $0.id == machineId }?.name ?? machineId
        return Texts.format(texts.toolkitFolderOnServer, tile.name, agent, server)
    }
}
