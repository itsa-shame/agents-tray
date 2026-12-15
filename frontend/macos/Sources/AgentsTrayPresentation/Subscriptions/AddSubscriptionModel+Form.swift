import AgentsTrayProtocol
import Foundation

/// The subscription on the chosen machine: a subscription with a folder of its own, what it copies from the agent's
/// master ticked (skills and rules at first), then its sign-in in a terminal (Claude's `claude auth login`); for Claude
/// also, by a link, a setup token instead (Get a token… runs `claude setup-token` there). Codex or Antigravity not signed
/// in there gets the main subscription's sign-in first, then a wait until the scan sees it. A server that is still
/// connecting (right after its setup) is waited for first. A subscription added closes the window; the card shows its
/// tile.
extension AddSubscriptionModel {
    public var showTokenForm: Bool { form == .token }
    public var showFolderForm: Bool { form == .folder }
    public var showSignIn: Bool { form == .signIn }
    /// The step's Add: Claude's form, or another folder's.
    public var showAddButton: Bool { form == .token || form == .folder }

    /// Under Claude's form on a server: the token's terminal runs there, the subscription is the server's.
    public var tokenNote: String { target == nil ? "" : Texts.format(texts.tokenOnServerNote, place(target)) }

    /// "Codex is not signed in on build box yet: …"
    public var signInIntro: String { Texts.format(texts.signInIntro, agentName, place(target)) }

    public var doneText: String { signedIn ? Texts.format(texts.signedInDone, agentName, place(target)) : "" }

    /// The step's action: Add (Claude), Add and sign in (another folder).
    public var addText: String { form == .folder ? texts.codexAddButton : texts.addButton }

    public var canAdd: Bool {
        switch form {
        case .token: !addBusy
        case .folder: !addBusy && seedsRead
        default: false
        }
    }

    public var canSignIn: Bool { showSignIn && !signedIn }

    /// Claude's folder form: the link to a setup-token subscription instead.
    public var canUseToken: Bool { form == .folder && agent == .claude }

    /// Claude's token form: the link back to a folder with its own sign-in.
    public var canUseFolder: Bool { form == .token }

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

    /// Claude: a setup-token subscription in place of the folder's form.
    public func useToken() {
        guard canUseToken else { return }
        tokenName = ""
        token = ""
        tokenError = nil
        form = .token
    }

    /// Back from Claude's token form to the folder's.
    public func useFolder() {
        guard canUseFolder else { return }
        startFolderForm()
    }

    public func getToken() {
        actions.openSetupToken(machineId: target)
    }

    public func toggleSeed(_ key: String) {
        seeds = seeds.map { $0.item.key == key ? ($0.item, $0.text, !$0.chosen) : $0 }
    }

    public func add() {
        guard canAdd else { return }
        addBusy = true
        let machine = target
        Task {
            if form == .token {
                await addToken(machine)
            } else {
                await addFolder(machine)
            }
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
        token = ""
        tokenName = ""
        tokenError = nil
        folderName = ""
        folderError = nil
        seeds = []
        seedsRead = false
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
            seedsRead = true
        }
    }

    private func addToken(_ machine: String?) async {
        tokenError = await actions.addClaude(name: tokenName, token: token, machineId: machine)
        guard tokenError == nil else { return }
        token = ""
        close()
    }

    /// A new folder subscription is added, then signed in on its machine at once (as the settings' form does).
    private func addFolder(_ machine: String?) async {
        do {
            let change = try await api.subscriptions.addWithFolder(machineId: machine, agent: agent, name: folderName,
                                                                   items: seeds.filter(\.chosen).map(\.item))
            if let refused = change.error {
                folderError = texts.errorText(refused)
                return
            }
            let id = change.value?.accounts.last { SubscriptionKeys.sameMachine($0.machineId, machine) }?.id
                ?? AppIds.main(agent)
            close()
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
