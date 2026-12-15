import AgentsTrayProtocol
import Foundation

/// The Subscriptions page's master (SettingsViewModel.Master.cs): each agent's master on the machine shown is marked in
/// the table; the toolbar makes the selected subscription the master, or syncs it with the master either way (Take from
/// / Give to) in the form under the table, which lists what the ticked items change before anything is written. A
/// Claude token has no folder: it is never the master nor synced.
extension SettingsModel {
    /// The selected subscription can be the master and is not: it can become one or be synced with it.
    public var canMakeMaster: Bool {
        guard let tile = selectedSubscription else { return false }
        return tile.canBeMaster && !tile.isMaster && syncKey == nil
    }

    public var canSync: Bool { canMakeMaster }

    public var showSyncForm: Bool { syncKey != nil }

    /// "added · rules/a.md": the changes of the ticked items, or what the sync did.
    public var syncLines: [String] {
        let changes = syncDoneChanges ?? syncAll.filter { change in
            syncChoices.contains { $0.chosen && $0.item.key == change.itemKey }
        }
        return changes.map(syncLine)
    }

    /// The preview came, and the ticked items change nothing.
    public var syncShowsNothing: Bool { syncLoaded && syncLines.isEmpty && syncDone.isEmpty }

    public var canApplySync: Bool { syncLoaded && !syncLines.isEmpty && !syncBusy && syncDone.isEmpty }

    /// Cancel before the sync, Close after it.
    public var syncCloseText: String { syncDone.isEmpty ? texts.cancel : texts.close }

    public func makeMaster() {
        guard canMakeMaster, let tile = selectedSubscription else { return }
        Task {
            subscriptionsError = await subscriptionChange {
                try await self.api.subscriptions.setMaster(machineId: tile.machineId, id: tile.id)
            }
        }
    }

    public func takeFromMaster() { startSync(.fromMaster) }

    public func giveToMaster() { startSync(.toMaster) }

    public func toggleSyncItem(_ key: String) {
        syncChoices = syncChoices.map { $0.item.key == key ? ($0.item, $0.text, !$0.chosen) : $0 }
    }

    public func applySync() {
        guard canApplySync, let key = syncKey, let tile = tiles.first(where: { $0.key == key }) else { return }
        let items = syncChoices.filter(\.chosen).map(\.item)
        let direction = syncDirection
        syncBusy = true
        Task {
            defer { syncBusy = false }
            do {
                let report = try await api.subscriptions.sync(machineId: tile.machineId, id: tile.id,
                                                              direction: direction, items: items)
                guard syncKey == key else { return }
                syncError = nil
                syncDoneChanges = report.changes
                syncDone = report.backupFolder.map { Texts.format(texts.syncDone, "\(report.changes.count)", $0) }
                    ?? Texts.format(texts.syncDoneNoBackup, "\(report.changes.count)")
            } catch {
                guard syncKey == key else { return }
                syncError = "\(texts.actionError): \(error.localizedDescription)"
            }
        }
    }

    public func cancelSync() {
        syncKey = nil
        syncChoices = []
        syncAll = []
        syncLoaded = false
        syncError = nil
        syncDone = ""
        syncDoneChanges = nil
    }

    /// Opens the sync of the selected subscription with its master and asks the backend what it would change.
    private func startSync(_ direction: SyncDirection) {
        guard canSync, let tile = selectedSubscription else { return }
        cancelRename()
        cancelAddClaude()
        cancelAddFolder()
        cancelSync()
        subscriptionsError = nil
        let key = tile.key
        syncKey = key
        syncDirection = direction
        let master = masterName(tile.machineId, tile.agent)
        syncTitle = direction == .fromMaster
            ? Texts.format(texts.syncTitleFrom, master, tile.name)
            : Texts.format(texts.syncTitleTo, tile.name, master)
        syncHelp = direction == .fromMaster
            ? Texts.format(texts.syncHelp, tile.name, master)
            : Texts.format(texts.syncHelp, master, tile.name)
        syncBusy = true
        Task {
            defer { syncBusy = false }
            do {
                let preview = try await api.subscriptions.syncPreview(machineId: tile.machineId, id: tile.id,
                                                                      direction: direction)
                guard syncKey == key else { return }
                syncAll = preview.changes
                syncChoices = preview.items.map {
                    (item: $0, text: texts.seedName($0), chosen: SeedRules.tickedAtFirst($0))
                }
                syncLoaded = true
            } catch {
                guard syncKey == key else { return }
                syncError = "\(texts.actionError): \(error.localizedDescription)"
            }
        }
    }

    /// The name of the agent's master on the machine, as the forms show it.
    func masterName(_ machineId: String?, _ agent: AgentKind) -> String {
        state?.accounts.master(on: machineId, agent: agent).map(texts.accountName) ?? ""
    }

    private func syncLine(_ change: SyncChange) -> String {
        let kind = switch change.kind {
        case .added: texts.syncAdded
        case .replaced: texts.syncReplaced
        case .removed: texts.syncRemoved
        }
        return "\(kind) · \(change.path)"
    }
}
