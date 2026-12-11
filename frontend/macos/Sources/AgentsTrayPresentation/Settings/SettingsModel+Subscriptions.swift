import AgentsTrayProtocol
import Foundation

/// A subscription's row of the table.
public struct SubscriptionRow: Sendable, Hashable, Identifiable {
    public let id: String
    public let name: String
    public let plan: String
    public let isDefault: Bool
    public let isSelected: Bool
    public let isMatch: Bool
    public let isEditing: Bool
}

/// The Subscriptions page: an agent type, its subscriptions' table (the default's radio, rename, add, remove), Claude's
/// form (name, setup token) and Codex's or Antigravity's (name, what the new folder starts with).
extension SettingsModel {
    static let agentOrder: [AgentKind] = [.claude, .codex, .antigravity]

    public var agentTypes: [AgentKind] {
        Self.agentOrder.filter { agent in installed.contains(agent) || tiles.contains { $0.agent == agent } }
    }

    public var shownAgentType: AgentKind {
        let types = agentTypes
        if let agentType, types.contains(agentType) { return agentType }
        if let saved = tiles.first(where: { $0.id == savedDefaultId })?.agent, types.contains(saved) { return saved }
        return types.first ?? .claude
    }

    public var subscriptionRows: [SubscriptionRow] {
        let agent = shownAgentType
        return tiles.filter { $0.agent == agent }.map { tile in
            SubscriptionRow(id: tile.id, name: tile.name, plan: tile.planName.isEmpty ? texts.signedIn : tile.planName,
                            isDefault: tile.id == shownDefaultId, isSelected: tile.id == selectedRowId,
                            isMatch: isHit(SettingsKey.agent(tile.id)), isEditing: tile.id == renamingId)
        }
    }

    public var emptyText: String { isSignedIn(shownAgentType) ? texts.nothingToShow : texts.notSignedIn }

    public var canAddRow: Bool {
        shownAgentType == .claude ? !addingClaude : !isSignedIn(shownAgentType) || folderForm != shownAgentType
    }

    public var addTip: String {
        switch shownAgentType {
        case .claude: texts.addClaudeSubscription
        case let agent where !isSignedIn(agent): texts.signIn
        case .antigravity: texts.addAntigravitySubscription
        default: texts.addCodexSubscription
        }
    }

    var selectedSubscription: AccountRow? {
        selectedRowId.flatMap { id in tiles.first { $0.id == id && $0.agent == shownAgentType } }
    }

    public var canRemoveRow: Bool { selectedSubscription?.canRemove ?? false }
    public var canRenameRow: Bool { selectedSubscription != nil }
    public var showClaudeForm: Bool { addingClaude && shownAgentType == .claude }
    public var showFolderForm: Bool { folderForm != nil && folderForm == shownAgentType }

    public func chooseAgentType(_ agent: AgentKind) {
        agentType = agent
        selectedRowId = nil
        cancelEditing()
    }

    public func selectRow(_ id: String) {
        selectedRowId = id
    }

    /// The default's radio: drafted.
    public func chooseDefault(_ id: String) {
        guard let tile = tiles.first(where: { $0.id == id }) else { return }
        selectedRowId = id
        change { $0.with(defaultChoice: DefaultChoice(id: tile.id, agent: tile.agent)) }
    }

    public func addRow() {
        let agent = shownAgentType
        if agent == .claude {
            startAddClaude()
        } else if !isSignedIn(agent) {
            actions?.signIn(agent)
        } else {
            beginAddFolder(agent)
        }
    }

    public func removeRow() {
        guard let tile = selectedSubscription, tile.canRemove else { return }
        Task { await remove(tile) }
    }

    public func renameRow() {
        if let tile = selectedSubscription { startRename(tile.id) }
    }

    public func startRename(_ id: String) {
        guard let tile = tiles.first(where: { $0.id == id }) else { return }
        cancelAddClaude()
        cancelAddFolder()
        selectedRowId = id
        renamingId = id
        renameText = tile.name
        renameError = nil
    }

    public func saveRename() {
        guard let id = renamingId else { return }
        let name = renameText
        Task {
            let error = await subscriptionChange { try await self.api.subscriptions.rename(id: id, name: name) }
            guard renamingId == id else { return }
            renameError = error
            if error == nil { cancelRename() }
        }
    }

    public func cancelRename() {
        renamingId = nil
        renameError = nil
    }

    public func startAddClaude() {
        cancelRename()
        cancelAddFolder()
        claudeName = ""
        claudeToken = ""
        claudeError = nil
        addingClaude = true
    }

    public func confirmAddClaude() {
        guard !addBusy, let actions else { return }
        addBusy = true
        Task {
            claudeError = await actions.addClaude(name: claudeName, token: claudeToken)
            addBusy = false
            if claudeError == nil { cancelAddClaude() }
        }
    }

    public func cancelAddClaude() {
        addingClaude = false
        claudeName = ""
        claudeToken = ""
        claudeError = nil
    }

    public func getToken() { actions?.openSetupToken() }

    /// The settings opened from the card's "+" on Codex or Antigravity: their form.
    public func beginAddFolder(_ agent: AgentKind) {
        select(.subscriptions)
        agentType = agent
        selectedRowId = nil
        Task {
            let items = (try? await api.subscriptions.seedChoices(agent: agent)) ?? []
            cancelRename()
            cancelAddClaude()
            seeds = items.map { (item: $0, text: texts.seedName($0), chosen: true) }
            folderName = ""
            folderError = nil
            folderForm = agent
        }
    }

    public func toggleSeed(_ key: String) {
        seeds = seeds.map { $0.item.key == key ? ($0.item, $0.text, !$0.chosen) : $0 }
    }

    public func confirmAddFolder() {
        guard let agent = folderForm, !addBusy else { return }
        addBusy = true
        let name = folderName
        let items = seeds.filter(\.chosen).map(\.item)
        Task {
            do {
                let change = try await api.subscriptions.addWithFolder(agent: agent, name: name, items: items)
                if let error = change.error {
                    folderError = texts.errorText(error)
                } else {
                    let id = change.value?.accounts.last?.id ?? AppIds.main(agent)
                    let folder = config?.defaultFolder ?? ""
                    _ = try? await api.launch.launch(request: LaunchRequest(folder: folder, accountId: id, agent: agent,
                                                                            signIn: true))
                    cancelAddFolder()
                }
            } catch {
                folderError = "\(texts.actionError): \(error.localizedDescription)"
            }
            addBusy = false
        }
    }

    public func cancelAddFolder() {
        folderForm = nil
        folderName = ""
        folderError = nil
        seeds = []
    }

    func cancelEditing() {
        cancelRename()
        cancelAddClaude()
        cancelAddFolder()
    }

    func updateSubscriptions() {
        if let renaming = renamingId, !tiles.contains(where: { $0.id == renaming }) { renamingId = nil }
        if let selected = selectedRowId, tiles.first(where: { $0.id == selected })?.agent != shownAgentType {
            selectedRowId = nil
        }
    }

    func followSearchToSubscription() {
        let found = tiles.filter { isHit(SettingsKey.agent($0.id)) }.map(\.agent)
        if let first = found.first, !found.contains(shownAgentType) { agentType = first }
    }

    private func isSignedIn(_ agent: AgentKind) -> Bool {
        agent == .claude || signedIn.contains(agent) || tiles.contains { $0.agent == agent && $0.id == AppIds.main(agent) }
    }

    /// Removes a subscription after a question: a Claude one is removed; a Codex or Antigravity one keeps or deletes
    /// its folder.
    private func remove(_ tile: AccountRow) async {
        guard let actions else { return }
        if !tile.agent.hasFolders {
            guard await actions.confirm(texts.removeTitle, Texts.format(texts.removeText, tile.name),
                                        accept: texts.removeAccount, cancel: texts.cancel)
            else { return }
            if let error = await subscriptionChange({
                try await self.api.subscriptions.remove(machineId: tile.machineId, id: tile.id)
            }) {
                await actions.alert(error, "")
            }
            return
        }
        let keep = Texts.format(texts.folderKeep, tile.agent.displayName)
        let choice = await actions.choose(Texts.format(texts.folderRemoveTitle, tile.name), "",
                                          buttons: [texts.folderDelete, keep], cancel: texts.cancel)
        guard let choice else { return }
        if let error = await subscriptionChange({
            try await self.api.subscriptions.remove(machineId: tile.machineId, id: tile.id)
        }) {
            await actions.alert(error, "")
            return
        }
        guard choice == texts.folderDelete else { return }
        do {
            try await api.subscriptions.deleteFolder(machineId: tile.machineId, agent: tile.agent, id: tile.id)
        } catch {
            await actions.alert(texts.actionError, Texts.format(texts.folderNotDeleted, error.localizedDescription))
        }
    }

    /// A change of the subscriptions: the error to show, or nil when done.
    private func subscriptionChange(_ work: @escaping () async throws -> AccountsChange) async -> String? {
        do {
            return try await work().error.map(texts.errorText)
        } catch {
            return "\(texts.actionError): \(error.localizedDescription)"
        }
    }
}

/// The ids of the agents' main subscriptions.
public enum AppIds {
    public static func main(_ agent: AgentKind) -> String {
        switch agent {
        case .codex: "codex"
        case .antigravity: "antigravity"
        default: "main"
        }
    }
}

extension Texts {
    /// A check box of a new subscription's form: what is copied from the agent's main folder.
    public func seedName(_ item: SeedItem) -> String {
        switch item.key {
        case "codex-config": codexSeedConfig
        case "codex-instructions": codexSeedInstructions
        case "codex-skills": codexSeedSkills
        case "codex-prompts": codexSeedPrompts
        case "codex-rules": codexSeedRules
        case "agy-settings": agySeedSettings
        case "agy-mcp": agySeedMcp
        default: item.relativePath
        }
    }
}
