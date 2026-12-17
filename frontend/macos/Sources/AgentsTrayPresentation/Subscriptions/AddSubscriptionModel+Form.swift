import AgentsTrayProtocol
import Foundation

/// The subscription on the chosen machine: a subscription with a folder of its own, what it copies from the agent's
/// master ticked (skills and rules at first), then its sign-in in a terminal (Claude's `claude auth login`). Codex or
/// Antigravity not signed in there gets the main subscription's sign-in first, then a wait until the scan sees it. A server that is still
/// connecting (right after its setup) is waited for first. A subscription added closes the window; the card shows its
/// tile.
extension AddSubscriptionModel {
    public var showFolderForm: Bool { form == .folder }
    public var showSignIn: Bool { form == .signIn }
    /// The step's Add: the folder's form; Done after it, on the browser profile's.
    public var showAddButton: Bool { form == .folder || form == .browser }

    /// "Codex is not signed in on build box yet: …"
    public var signInIntro: String { Texts.format(texts.signInIntro, agentName, place(target)) }

    public var doneText: String { signedIn ? Texts.format(texts.signedInDone, agentName, place(target)) : "" }

    /// The step's action: Add and sign in; Done on the browser profile's form.
    public var addText: String { form == .browser ? texts.browserStepDone : texts.codexAddButton }

    public var canAdd: Bool {
        switch form {
        case .folder: !addBusy && seedsRead
        case .browser: !creatingBrowserProfile
        default: false
        }
    }

    public var canSignIn: Bool { showSignIn && !signedIn }

    /// The name of the agent's master on the chosen machine, which a new folder copies from.
    public var masterName: String {
        facts.accounts?.master(on: target, agent: agent).map(texts.accountName) ?? ""
    }

    /// "Copy from Main, the master Claude subscription:"
    public var copyField: String {
        let format = switch agent {
        case .claude: texts.claudeCopyField
        case .antigravity: texts.agyCopyField
        default: texts.codexCopyField
        }
        return Texts.format(format, masterName)
    }

    public func toggleSeed(_ key: String) {
        seeds = seeds.map { $0.item.key == key ? ($0.item, $0.text, !$0.chosen) : $0 }
    }

    public func add() {
        guard canAdd else { return }
        if form == .browser { return finishBrowserForm() }
        addBusy = true
        let machine = target
        Task {
            await addFolder(machine)
            addBusy = false
        }
    }

    /// What the name field shows while it is empty: the name a main subscription starts with.
    public var signInNameHint: String { "Main" }

    /// The name first, when one is typed (a refusal stops here, shown under the field), then the sign-in's terminal.
    public func signIn() {
        guard canSignIn else { return }
        let name = signInName.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !name.isEmpty else { return startMainSignIn() }
        let machine = target
        Task { await nameThenSignIn(name, machine) }
    }

    func nameThenSignIn(_ name: String, _ machine: String?) async {
        do {
            let change = try await api.subscriptions.rename(machineId: machine, id: AppIds.main(agent), name: name)
            signInError = change.error.map(texts.errorText)
        } catch {
            signInError = "\(texts.actionError): \(error.localizedDescription)"
        }
        // Refused, or the step was left while the backend saved it.
        guard signInError == nil, machine == target, canSignIn else { return }
        startMainSignIn()
    }

    private func startMainSignIn() {
        actions.signIn(agent, machineId: target)
        signInStarted = true
    }

    func enterSubscription() {
        folderName = ""
        folderError = nil
        seeds = []
        seedsRead = false
        extras.reset(agent: agent)
        signInStarted = false
        signedIn = false
        signInName = ""
        signInError = nil
        page = .subscription
        form = .waiting
        followForm()
    }

    /// The form once the machine can be asked; a sign-in seen; a login made meanwhile elsewhere.
    func followForm() {
        guard WizardMachines.isReady(facts, target) else { return }
        let loggedIn = WizardMachines.isSignedIn(facts, target, agent)
        switch form {
        case .waiting where agent == .claude: startFolderForm()
        case .waiting where loggedIn: startFolderForm()
        case .signIn where loggedIn && !signInStarted: startFolderForm()
        case .waiting: form = .signIn
        case .signIn where loggedIn: signedIn = true
        default: break
        }
    }

    var formBusyText: String {
        if form == .waiting { return Texts.format(texts.waitingForMachine, serverName(target ?? "")) }
        return signInStarted && !signedIn ? texts.waitingForSignIn : ""
    }

    /// Another subscription's form, offering what the agent's master there has to copy (skills and rules ticked).
    private func startFolderForm() {
        form = .folder
        seeds = []
        seedsRead = false
        let machine = target
        Task {
            let items = (try? await api.subscriptions.seedChoices(machineId: machine, agent: agent)) ?? []
            guard isSubscriptionStep, machine == target, form == .folder else { return }
            seeds = items.map { (item: $0, text: texts.seedName($0), chosen: SeedRules.tickedAtFirst($0)) }
            extras.reset(agent: agent, sources: sources(on: machine), showsMemory: MachineIds.isLocal(machine))
            seedsRead = true
        }
    }

    /// The machine's subscriptions a new one can take skills, rules and MCP servers from: "Work (Codex)".
    private func sources(on machine: String?) -> [(id: String, text: String)] {
        (facts.accounts?.accounts ?? []).filter { SubscriptionKeys.sameMachine($0.machineId, machine) }
            .map { ($0.id, sourceText($0)) }
    }

    private func sourceText(_ account: Account) -> String {
        Texts.format(texts.addSourceName, texts.accountName(account), account.agent.displayName)
    }

    /// What the ticked sources would copy into the new folder, in lines; nil when the backend refused.
    func previewSources(_ agent: AgentKind, _ sources: [String]) async -> [String]? {
        let machine = target
        guard let report = try? await api.subscriptions.transferPreview(
            machineId: machine, id: nil, agent: agent, sources: sources, kinds: [.skills, .rules, .servers])
        else { return nil }
        let texts = texts
        let accounts = (facts.accounts?.accounts ?? []).filter { SubscriptionKeys.sameMachine($0.machineId, machine) }
        let name: (String) -> String = { id in
            accounts.first { $0.id == id }.map {
                Texts.format(texts.addSourceName, texts.accountName($0), $0.agent.displayName)
            } ?? id
        }
        return report.changes.flatMap {
            texts.transferLines($0, target: agent, sourceName: name, namesSource: sources.count > 1)
        }
    }

    /// A new folder subscription is added, then signed in on its machine at once (as the settings' form does).
    private func addFolder(_ machine: String?) async {
        do {
            let change = try await api.subscriptions.addWithFolder(
                machineId: machine, agent: agent, name: folderName, items: seeds.filter(\.chosen).map(\.item),
                sources: extras.chosenSources, sharedMemory: extras.connectMemory)
            if let refused = change.error {
                folderError = texts.errorText(refused)
                return
            }
            let id = change.value?.accounts.last { SubscriptionKeys.sameMachine($0.machineId, machine) }?.id
                ?? AppIds.main(agent)
            // This computer's subscription goes on to its browser profile; a server's is done.
            if MachineIds.isLocal(machine) {
                startBrowserForm(id: id, name: folderName.trimmingCharacters(in: .whitespacesAndNewlines))
            } else {
                close()
            }
            await startSignIn(id, machine)
        } catch {
            folderError = "\(texts.actionError): \(error.localizedDescription)"
        }
    }

    /// The new subscription's sign-in in a terminal; a launch that does not start is told (the window is closed then).
    private func startSignIn(_ id: String, _ machine: String?) async {
        do {
            _ = try await api.launch.launch(request: LaunchRequest(folder: defaultFolder(), accountId: id, agent: agent,
                                                                   signIn: true, machineId: machine))
        } catch {
            ClientLog.shared.error("subscriptions: the sign-in of \(id) did not start: \(error.localizedDescription)")
            await actions.alert(texts.launchError, error.localizedDescription)
        }
    }
}
