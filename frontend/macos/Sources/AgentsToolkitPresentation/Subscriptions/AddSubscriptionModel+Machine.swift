import AgentsToolkitProtocol
import Foundation

/// The machine step: this computer, each stored server (one that is not connected cannot be chosen and says why), "A new
/// server…"; each says whether the agent is there. Until the person picks one, the first machine that has the agent is
/// chosen, else this computer. Next goes to the agent's install where it is missing, to Add machine's steps for a new
/// server (embedded, with the agent ticked), else to the subscription.
extension AddSubscriptionModel {
    /// "Which machine the Codex subscription is for. …"
    public var machineStepHelp: String { Texts.format(texts.machineStepHelp, agentName) }

    public var machineOptions: [MachineOption] {
        let offers = self.offers
        let chosen = shownChoice(offers)
        return offers.map {
            MachineOption(value: $0.value, text: $0.text, detail: $0.detail, isChecked: $0.value == chosen,
                          isEnabled: $0.isEnabled)
        }
    }

    /// Next: a new server, or a machine that can be asked now and whose agents are known.
    public var canNext: Bool {
        let offers = self.offers
        let chosen = shownChoice(offers)
        guard isMachineStep else { return false }
        if chosen == MachineOption.newServer { return true }
        guard let offer = offers.first(where: { $0.value == chosen }) else { return false }
        return offer.isEnabled && offer.installed != nil
    }

    /// The machine the window was opened for (the Subscriptions page's): chosen as if picked, while it can be.
    public func prefer(_ machineId: String) {
        chooseMachine(machineId)
    }

    public func chooseMachine(_ value: String) {
        guard isMachineStep, offers.first(where: { $0.value == value })?.isEnabled == true else { return }
        choice = value
        chosenByPerson = true
    }

    public func next() {
        guard canNext else { return }
        let chosen = shownChoice(offers)
        if chosen == MachineOption.newServer {
            startServer()
            return
        }
        choice = chosen
        target = MachineIds.isLocal(chosen) ? nil : chosen
        route = routeOf(chosen)
        if route == .install {
            enterInstall()
        } else {
            enterSubscription()
        }
    }

    /// The machine chosen now (the person's, or the default while they have not picked one).
    var currentChoice: String { shownChoice(offers) }

    /// The route the choice would take: a new server, an install, or straight to the subscription.
    func routeOf(_ value: String) -> Route {
        if value == MachineOption.newServer { return .newServer }
        return offers.first { $0.value == value }?.installed == false ? .install : .direct
    }

    /// The choice shown: the person's while it is offered, else the first machine with the agent, else this computer.
    private func shownChoice(_ offers: [MachineOffer]) -> String {
        if chosenByPerson, offers.contains(where: { $0.value == choice }) { return choice }
        return offers.first { $0.isEnabled && $0.installed == true }?.value ?? MachineIds.local
    }

    /// This computer, the stored servers in their order, a new server.
    private var offers: [MachineOffer] {
        let localName = WizardMachines.localName(facts)
        let local = MachineOffer(value: MachineIds.local,
                                 text: localName.isEmpty ? texts.thisComputer : Texts.format(texts.thisComputerOption, localName),
                                 detail: agentDetail(MachineIds.local), isEnabled: true,
                                 installed: WizardMachines.isInstalled(facts, MachineIds.local, agent))
        let servers = facts.machines.filter { !$0.isLocal }.map(serverOffer)
        let created = MachineOffer(value: MachineOption.newServer, text: texts.newServerOption,
                                   detail: Texts.format(texts.newServerNote, agentName), isEnabled: true, installed: nil)
        return [local] + servers + [created]
    }

    private func serverOffer(_ server: Machine) -> MachineOffer {
        let address = MachineStates.address(server.endpoint)
        guard MachineStates.isAvailable(server) else {
            return MachineOffer(value: server.id, text: server.name,
                                detail: "\(address) · \(MachineStates.unavailableText(server, texts))", isEnabled: false,
                                installed: nil)
        }
        return MachineOffer(value: server.id, text: server.name, detail: "\(address) · \(agentDetail(server.id))",
                            isEnabled: true, installed: WizardMachines.isInstalled(facts, server.id, agent))
    }

    /// "Codex is installed", "Codex is not installed: the next step installs it", or "Reading…" while unknown.
    private func agentDetail(_ machineId: String) -> String {
        switch WizardMachines.isInstalled(facts, machineId, agent) {
        case true?: Texts.format(texts.agentThere, agentName)
        case false?: Texts.format(texts.agentMissing, agentName)
        case nil: texts.readingMachine
        }
    }

    /// Add machine's steps, kept while the person goes back to the machine step and returns.
    private func startServer() {
        if server == nil {
            server = newServer(AddMachineEmbedding(requiredAgent: agent, leave: { [weak self] in self?.page = .machine },
                                                   goOn: { [weak self] machine in self?.serverReady(machine) }))
            server?.onClose = { [weak self] in self?.close() }
        }
        route = .newServer
        page = .server
    }

    /// The new server is set up (with the agent): the subscription goes there.
    private func serverReady(_ machine: Machine) {
        setUp = machine
        target = machine.id
        choice = machine.id
        chosenByPerson = true
        route = .newServer
        enterSubscription()
    }
}

/// A machine the step offers, with what is known of the agent there (nil: not known yet).
struct MachineOffer {
    let value: String
    let text: String
    let detail: String
    let isEnabled: Bool
    let installed: Bool?
}
