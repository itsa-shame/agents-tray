import AgentsTrayProtocol
import Foundation

/// The Subscriptions page's copy to another agent and a subscription's shared memory switch
/// (docs/shared-memory/PLAN.md; the Windows client's SettingsViewModel.Transfer.cs and SettingsViewModel.SharedMemory.cs):
/// the toolbar opens the copy's sheet for the selected subscription (TransferSheet), with the machine's subscriptions of
/// other agents as targets. A subscription's sheet has its switch of the common memory, saved by the sheet's Save.
extension SettingsModel {
    // MARK: Connect to common memory

    /// What the switch does, with the switch as ticked in the subscription's sheet; that nothing is written while
    /// shared memory is off on this computer; for Codex, that the new hooks wait for a review there.
    func memoryConnectionHelp(_ tile: AccountRow, _ connected: Bool) -> String {
        if config?.sharedMemory != true { return "\(texts.memoryConnectHelp) \(texts.memoryConnectOff)" }
        return connected && tile.agent == .codex
            ? "\(texts.memoryConnectHelp) \(texts.memoryConnectCodex)"
            : texts.memoryConnectHelp
    }

    // MARK: Copy to another agent

    /// A subscription is selected and its machine has one of another agent to copy into.
    public var canTransfer: Bool {
        guard transferKey == nil, let tile = selectedSubscription else { return false }
        return !transferTargets(tile).isEmpty
    }

    /// Opens the copy from the selected subscription in its sheet; its only possible target is chosen at once.
    public func startTransfer() {
        guard let tile = selectedSubscription else { return }
        let targets = transferTargets(tile)
        guard !targets.isEmpty else { return }
        closeSheet()
        cancelSync()
        subscriptionsError = nil
        transferKey = tile.key
        transferTarget = nil
        transfer.open(texts: texts, title: Texts.format(texts.transferTitle, tile.name),
                      targets: targets.map { ($0.key, sourceText($0)) })
        openSheet(TransferSheet(model: self))
        if targets.count == 1 { chooseTransferTarget(targets[0].key) }
    }

    public func chooseTransferTarget(_ key: String) {
        guard let sourceKey = transferKey, let source = tiles.first(where: { $0.key == sourceKey }),
              let target = tiles.first(where: { $0.key == key })
        else { return }
        transferTarget = key
        transfer.aim(key, help: Texts.format(texts.transferHelp, sourceText(source), sourceText(target),
                                            target.agent.displayName)) {
            texts.transferKindName($0, source: source.agent, target: target.agent)
        }
        transfer.busy = true
        Task {
            defer { transfer.busy = false }
            do {
                let preview = try await api.subscriptions.transferPreview(
                    machineId: target.machineId, id: target.id, agent: target.agent, sources: [source.id],
                    kinds: TransferKind.allCases)
                // The form was closed or another target chosen meanwhile.
                guard transferKey == sourceKey, transferTarget == key else { return }
                let texts = texts
                let name: (String) -> String = { [weak self] id in self?.sourceName(target.machineId, id) ?? id }
                transfer.show(preview) { texts.transferLines($0, target: target.agent, sourceName: name, namesSource: false) }
            } catch {
                guard transferKey == sourceKey, transferTarget == key else { return }
                transfer.fail("\(texts.actionError): \(error.localizedDescription)")
            }
        }
    }

    public func confirmTransfer() {
        guard let sourceKey = transferKey, let targetKey = transferTarget, transfer.canApply,
              let source = tiles.first(where: { $0.key == sourceKey }),
              let target = tiles.first(where: { $0.key == targetKey })
        else { return }
        let kinds = transfer.chosen
        transfer.busy = true
        Task {
            defer { transfer.busy = false }
            do {
                let report = try await api.subscriptions.transfer(machineId: target.machineId, id: target.id,
                                                                  sources: [source.id], kinds: kinds)
                guard transferKey == sourceKey, transferTarget == targetKey else { return }
                transfer.finish(report)
            } catch {
                guard transferKey == sourceKey, transferTarget == targetKey else { return }
                transfer.fail("\(texts.actionError): \(error.localizedDescription)")
            }
        }
    }

    public func cancelTransfer() {
        transferKey = nil
        transferTarget = nil
    }

    /// The machine's subscriptions of other agents.
    private func transferTargets(_ source: AccountRow) -> [AccountRow] {
        tiles.filter { SubscriptionKeys.sameMachine($0.machineId, source.machineId) && $0.agent != source.agent }
    }

    /// "Work (Codex)".
    private func sourceText(_ tile: AccountRow) -> String {
        Texts.format(texts.addSourceName, tile.name, tile.agent.displayName)
    }

    /// A source subscription's name by its id on the machine; the id when it is not listed.
    private func sourceName(_ machine: String?, _ id: String) -> String {
        tiles.first { SubscriptionKeys.sameMachine($0.machineId, machine) && $0.id == id }.map(sourceText) ?? id
    }
}
