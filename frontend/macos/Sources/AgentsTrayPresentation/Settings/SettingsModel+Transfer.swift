import AgentsTrayProtocol
import Foundation

/// The Subscriptions page's copy to another agent and a subscription's shared memory switch
/// (docs/shared-memory/PLAN.md; the Windows client's SettingsViewModel.Transfer.cs and SettingsViewModel.SharedMemory.cs):
/// the toolbar opens the copy form for the selected subscription, with the machine's subscriptions of other agents as
/// targets; a new subscription's form lists the machine's subscriptions as sources. The switch under the table says
/// whether the selected subscription of this computer is connected to the common memory; it saves at once.
extension SettingsModel {
    private static let newFolderKinds: [TransferKind] = [.skills, .rules, .servers]

    // MARK: Connect to common memory

    /// The selected subscription is this computer's: it has the switch.
    public var showMemoryConnection: Bool { selectedSubscription?.isLocal == true }

    public var isMemoryConnected: Bool { selectedSubscription?.sharedMemory == true }

    /// What the switch does; that nothing is written while shared memory is off on this computer; for Codex, that the
    /// new hooks wait for a review there.
    public var memoryConnectionHelp: String {
        if config?.sharedMemory != true { return "\(texts.memoryConnectHelp) \(texts.memoryConnectOff)" }
        return isMemoryConnected && selectedSubscription?.agent == .codex
            ? "\(texts.memoryConnectHelp) \(texts.memoryConnectCodex)"
            : texts.memoryConnectHelp
    }

    public func toggleMemoryConnection() {
        guard let tile = selectedSubscription, tile.isLocal else { return }
        Task {
            subscriptionsError = await subscriptionChange {
                try await self.api.subscriptions.setSharedMemory(machineId: tile.machineId, id: tile.id,
                                                                 connected: !tile.sharedMemory)
            }
        }
    }

    // MARK: Copy to another agent

    /// A subscription is selected and its machine has one of another agent to copy into.
    public var canTransfer: Bool {
        guard transferKey == nil, let tile = selectedSubscription else { return false }
        return !transferTargets(tile).isEmpty
    }

    public var showTransferForm: Bool { transferKey != nil }

    public func startTransfer() {
        guard let tile = selectedSubscription else { return }
        let targets = transferTargets(tile)
        guard !targets.isEmpty else { return }
        cancelRename()
        cancelAddFolder()
        cancelSync()
        subscriptionsError = nil
        transferKey = tile.key
        transferTarget = nil
        transfer.open(texts: texts, title: Texts.format(texts.transferTitle, tile.name),
                      targets: targets.map { ($0.key, sourceText($0)) })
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

    // MARK: A new subscription's sources

    /// What the ticked sources would copy into a new folder of the agent on the machine shown, in lines; nil when the
    /// backend refused.
    func previewAddSources(_ agent: AgentKind, _ sources: [String]) async -> [String]? {
        let machine = shownSubscriptionsMachine
        guard let report = try? await api.subscriptions.transferPreview(
            machineId: machine, id: nil, agent: agent, sources: sources, kinds: Self.newFolderKinds)
        else { return nil }
        let texts = texts
        return report.changes.flatMap {
            texts.transferLines($0, target: agent, sourceName: { self.sourceName(machine, $0) },
                                namesSource: sources.count > 1)
        }
    }

    /// The machine's subscriptions a new one can take from, as the form lists them.
    func addSources(_ machine: String?) -> [(id: String, text: String)] {
        tiles.filter { SubscriptionKeys.sameMachine($0.machineId, machine) }.map { ($0.id, sourceText($0)) }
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
