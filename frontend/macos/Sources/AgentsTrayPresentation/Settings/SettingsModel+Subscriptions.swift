import AgentsTrayProtocol
import Foundation

/// A subscription's row of the table; `id` is its subscription key (its id here, `machine/id` on a server).
public struct SubscriptionRow: Sendable, Hashable, Identifiable {
    public let id: String
    public let name: String
    public let plan: String
    /// Its agent's master on the machine: marked after the name.
    public let isMaster: Bool
    public let isDefault: Bool
    public let isSelected: Bool
    public let isMatch: Bool
    public let isEditing: Bool
}

/// The Subscriptions page: a select picks the machine (shown once a server is added: this computer or a server,
/// decision 4: a server has its own subscriptions), a select the agent type (the ones installed there), the table lists
/// its subscriptions there (the default's radio drafts a subscription key, rename, add, remove: at once, on the machine
/// shown), Claude's form (name, setup token) and Codex's or Antigravity's (name, what the new folder starts with). A
/// search hit on another type's or machine's row switches the selects. A server that is not connected shows its last
/// subscriptions with a note; a change there is refused by the backend and told.
extension SettingsModel {
    static let agentOrder: [AgentKind] = [.claude, .codex, .antigravity]

    /// The server the page shows while it is stored; nil for this computer.
    public var shownSubscriptionsMachine: String? { storedServer(subsMachine) }

    /// The machine select's value: `local`, or a server's id.
    public var selectedSubscriptionsMachine: String { shownSubscriptionsMachine ?? MachineIds.local }

    /// The machine shown is a server that is not connected: why, and that changes wait for it.
    public var subscriptionsMachineNote: String { machineNote(shownSubscriptionsMachine) }

    /// The agent types the select offers: installed on the machine shown, or with a subscription saved there.
    public var agentTypes: [AgentKind] {
        let machine = shownSubscriptionsMachine
        let here = machine == nil ? installed : scan?.installed(on: machine) ?? []
        return Self.agentOrder.filter { agent in
            here.contains(agent) || shownTiles.contains { $0.agent == agent }
        }
    }

    public var shownAgentType: AgentKind {
        let types = agentTypes
        if let agentType, types.contains(agentType) { return agentType }
        if let saved = shownTiles.first(where: { $0.key == savedDefaultId })?.agent, types.contains(saved) { return saved }
        return types.first ?? .claude
    }

    public var subscriptionRows: [SubscriptionRow] {
        let agent = shownAgentType
        return shownTiles.filter { $0.agent == agent }.map { tile in
            SubscriptionRow(id: tile.key, name: tile.name, plan: planText(tile), isMaster: tile.isMaster,
                            isDefault: tile.key == shownDefaultId, isSelected: tile.key == selectedRowId,
                            isMatch: isHit(SettingsKey.agent(tile.key)), isEditing: tile.key == renamingId)
        }
    }

    public var emptyText: String { isSignedIn(shownAgentType) ? texts.nothingToShow : texts.notSignedIn }

    public var canAddRow: Bool {
        !isSignedIn(shownAgentType) || (folderForm != shownAgentType && !addingClaude)
    }

    /// Claude's folder form: the link to its setup-token form.
    public var canUseToken: Bool { showFolderForm && folderForm == .claude }

    /// "Copy from Main, the master Codex subscription:"
    public var folderCopyField: String {
        let agent = folderForm ?? shownAgentType
        let format = switch agent {
        case .claude: texts.claudeCopyField
        case .antigravity: texts.agyCopyField
        default: texts.codexCopyField
        }
        return Texts.format(format, masterName(shownSubscriptionsMachine, agent))
    }

    public var addTip: String {
        switch shownAgentType {
        case .claude: texts.addClaudeSubscription
        case let agent where !isSignedIn(agent): texts.signIn
        case .antigravity: texts.addAntigravitySubscription
        default: texts.addCodexSubscription
        }
    }

    /// The subscriptions of the machine shown.
    var shownTiles: [AccountRow] {
        let machine = shownSubscriptionsMachine
        return tiles.filter { SubscriptionKeys.sameMachine($0.machineId, machine) }
    }

    var selectedSubscription: AccountRow? {
        selectedRowId.flatMap { key in shownTiles.first { $0.key == key && $0.agent == shownAgentType } }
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

    /// The machine select: another machine's agents and subscriptions.
    public func chooseSubscriptionsMachine(_ machineId: String) {
        subsMachine = MachineIds.isLocal(machineId) ? nil : machineId
        agentType = nil
        selectedRowId = nil
        cancelEditing()
    }

    public func selectRow(_ key: String) {
        selectedRowId = key
    }

    /// The default's radio: drafted, as the subscription's key.
    public func chooseDefault(_ key: String) {
        guard let tile = tiles.first(where: { $0.key == key }) else { return }
        selectedRowId = key
        change { $0.with(defaultChoice: DefaultChoice(id: tile.key, agent: tile.agent)) }
    }

    public func addRow() {
        let agent = shownAgentType
        if !isSignedIn(agent) {
            actions?.signIn(agent, machineId: shownSubscriptionsMachine)
        } else {
            startAddFolder(agent)
        }
    }

    /// From Claude's folder form to its setup-token form.
    public func useToken() {
        guard canUseToken else { return }
        startAddClaude()
    }

    public func removeRow() {
        guard let tile = selectedSubscription, tile.canRemove else { return }
        Task { await remove(tile) }
    }

    public func renameRow() {
        if let tile = selectedSubscription { startRename(tile.key) }
    }

    public func startRename(_ key: String) {
        guard let tile = tiles.first(where: { $0.key == key }) else { return }
        cancelAddClaude()
        cancelAddFolder()
        cancelSync()
        selectedRowId = key
        renamingId = key
        renameText = tile.name
        renameError = nil
    }

    public func saveRename() {
        guard let key = renamingId, let tile = tiles.first(where: { $0.key == key }) else { return }
        let name = renameText
        Task {
            let error = await subscriptionChange {
                try await self.api.subscriptions.rename(machineId: tile.machineId, id: tile.id, name: name)
            }
            guard renamingId == key else { return }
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
        cancelSync()
        claudeName = ""
        claudeToken = ""
        claudeError = nil
        addingClaude = true
    }

    public func confirmAddClaude() {
        guard !addBusy, let actions else { return }
        addBusy = true
        let machine = shownSubscriptionsMachine
        Task {
            claudeError = await actions.addClaude(name: claudeName, token: claudeToken, machineId: machine)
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

    public func getToken() { actions?.openSetupToken(machineId: shownSubscriptionsMachine) }

    public func toggleSeed(_ key: String) {
        seeds = seeds.map { $0.item.key == key ? ($0.item, $0.text, !$0.chosen) : $0 }
    }

    public func confirmAddFolder() {
        guard let agent = folderForm, !addBusy else { return }
        addBusy = true
        let name = folderName
        let items = seeds.filter(\.chosen).map(\.item)
        let machine = shownSubscriptionsMachine
        Task {
            do {
                let change = try await api.subscriptions.addWithFolder(machineId: machine, agent: agent, name: name,
                                                                       items: items)
                if let error = change.error {
                    folderError = texts.errorText(error)
                } else {
                    await signInAdded(change, agent: agent, machine: machine)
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
        cancelSync()
    }

    func updateSubscriptions() {
        if let renaming = renamingId, !tiles.contains(where: { $0.key == renaming }) { renamingId = nil }
        if let syncing = syncKey, !tiles.contains(where: { $0.key == syncing }) { cancelSync() }
        if let selected = selectedRowId,
           shownTiles.first(where: { $0.key == selected })?.agent != shownAgentType
        {
            selectedRowId = nil
        }
    }

    /// A search that finds rows only under another agent type or machine shows that one.
    func followSearchToSubscription() {
        let found = tiles.filter { isHit(SettingsKey.agent($0.key)) }
        guard let first = found.first, !found.contains(where: {
            $0.agent == shownAgentType && SubscriptionKeys.sameMachine($0.machineId, shownSubscriptionsMachine)
        }) else { return }
        subsMachine = MachineIds.isLocal(first.machineId) ? nil : first.machineId
        agentType = first.agent
    }

    /// Opens the agent's form on the machine shown, offering what its main folder there has to copy.
    private func startAddFolder(_ agent: AgentKind) {
        agentType = agent
        selectedRowId = nil
        let machine = shownSubscriptionsMachine
        Task {
            let items = (try? await api.subscriptions.seedChoices(machineId: machine, agent: agent)) ?? []
            cancelRename()
            cancelAddClaude()
            cancelSync()
            seeds = items.map { (item: $0, text: texts.seedName($0), chosen: SeedRules.tickedAtFirst($0)) }
            folderName = ""
            folderError = nil
            folderForm = agent
        }
    }

    /// A new folder subscription is signed in on its machine at once.
    private func signInAdded(_ change: AccountsChange, agent: AgentKind, machine: String?) async {
        let id = change.value?.accounts.last { SubscriptionKeys.sameMachine($0.machineId, machine) }?.id
            ?? AppIds.main(agent)
        let folder = config?.defaultFolder ?? ""
        do {
            _ = try await api.launch.launch(request: LaunchRequest(folder: folder, accountId: id, agent: agent,
                                                                   signIn: true, machineId: machine))
        } catch {
            ClientLog.shared.error("subscriptions: the sign-in of \(id) did not start: \(error.localizedDescription)")
            await actions?.alert(texts.launchError, error.localizedDescription)
        }
    }

    /// The agent's own login on the machine shown: Claude always. On this computer, the main Codex or Antigravity
    /// subscription (not the others, which have folders of their own) or the scan's sign-in. On a server only its scan:
    /// a server's accounts always carry each agent's main one, signed in or not.
    func isSignedIn(_ agent: AgentKind) -> Bool {
        guard agent != .claude else { return true }
        guard let machine = shownSubscriptionsMachine else {
            return signedIn.contains(agent) || shownTiles.contains { $0.agent == agent && $0.id == AppIds.main(agent) }
        }
        return scan?.signedIn(on: machine).contains(agent) ?? false
    }

    /// The table's plan column: the plan, else "Signed in"; a server's main Codex or Antigravity subscription that
    /// its scan does not report signed in says so.
    private func planText(_ tile: AccountRow) -> String {
        if !tile.isLocal, tile.agent != .claude, tile.id == AppIds.main(tile.agent), !isSignedIn(tile.agent) {
            return texts.notSignedIn
        }
        return tile.planName.isEmpty ? texts.signedIn : tile.planName
    }

    /// Removes a subscription after a question: a Claude one is removed; a Codex or Antigravity one keeps or deletes
    /// its folder.
    private func remove(_ tile: AccountRow) async {
        guard let actions else { return }
        if !tile.hasFolder {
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
    func subscriptionChange(_ work: @escaping () async throws -> AccountsChange) async -> String? {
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

/// What a copy list ticks at first.
public enum SeedRules {
    /// Skills and rules; Antigravity has neither, so its few items (settings, MCP servers) all are.
    public static func tickedAtFirst(_ item: SeedItem) -> Bool {
        item.key.hasSuffix("-skills") || item.key.hasSuffix("-rules") || item.key.hasPrefix("agy-")
    }
}

extension Texts {
    /// A check box of a copy list (a new subscription's form, a sync with the master).
    public func seedName(_ item: SeedItem) -> String {
        switch item.key {
        case "claude-settings": claudeSeedSettings
        case "claude-instructions": claudeSeedInstructions
        case "claude-rules": claudeSeedRules
        case "claude-skills": claudeSeedSkills
        case "claude-agents": claudeSeedAgents
        case "claude-commands": claudeSeedCommands
        case "claude-output-styles": claudeSeedOutputStyles
        case "claude-mcp": claudeSeedMcp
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
