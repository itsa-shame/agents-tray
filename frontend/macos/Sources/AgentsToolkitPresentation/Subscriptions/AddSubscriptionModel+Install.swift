import AgentsToolkitProtocol
import Foundation

/// The agent's install, where the chosen machine lacks it: the methods (its own installer first, as Settings ›
/// Installations offers them), the command the picked one runs, Install (a terminal there), then a wait until the scan
/// finds the agent, which goes on to the subscription. Install can be pressed again (a closed terminal, another method).
extension AddSubscriptionModel {
    /// "Codex is not installed on build box. …"
    public var installIntro: String { Texts.format(texts.installAgentIntro, agentName, place(target)) }

    public var methodOptions: [InstallMethodOption] {
        let pick = self.pick
        return pick.options.map { InstallMethodOption(method: $0.method, text: $0.text, isChecked: $0.method == pick.method) }
    }

    /// The command the picked method runs in the terminal, or why it cannot.
    public var installHelp: String { pick.help }

    public var canInstall: Bool { isAgentStep && pick.canInstall }

    public func chooseMethod(_ chosen: InstallMethod) {
        method = chosen
        askPlan(chosen)
    }

    public func install() {
        guard canInstall, let chosen = pick.method else { return }
        let machine = target
        installStarted = true
        Task {
            do {
                let outcome = try await api.launch.install(machineId: machine, agent: agent, method: chosen)
                if let detail = Self.failureDetail(outcome) { showInstallFailure(detail) }
            } catch {
                showInstallFailure(error.localizedDescription)
            }
        }
    }

    func enterInstall() {
        methods = nil
        method = nil
        plans = [:]
        planning = []
        installStarted = false
        page = .agent
        let machine = target
        Task { await loadMethods(machine) }
    }

    /// The scan finds the agent there (installed by the terminal, or by anyone): on to the subscription.
    func followInstall() {
        if WizardMachines.isInstalled(facts, target, agent) == true { enterSubscription() }
    }

    var installBusyText: String {
        if installStarted { return Texts.format(texts.waitingForInstall, agentName, place(target)) }
        return methods == nil && error == nil ? Texts.format(texts.readingInstallMethods, agentName) : ""
    }

    /// The methods with the picked one and the line under them, from the plans the backend made so far.
    private var pick: InstallPick {
        InstallPicks.pick(methods, choice: method, plan: { [plans] in plans[$0] }, texts: texts)
    }

    private func loadMethods(_ machine: String?) async {
        var found: [InstallMethod] = []
        do {
            found = try await api.installations.installMethods(machineId: machine, agent: agent)
        } catch {
            self.error = Texts.format(texts.installMethodsFailed, agentName)
            errorDetail = error.localizedDescription
        }
        // The person went back meanwhile, or to another machine.
        guard isAgentStep, machine == target else { return }
        methods = found
        if found.isEmpty, self.error == nil { self.error = Texts.format(texts.installNoMethod, agentName, place(machine)) }
        if let first = found.first { askPlan(method ?? first) }
    }

    /// The method's plan, asked for once.
    private func askPlan(_ chosen: InstallMethod) {
        guard plans[chosen] == nil, !planning.contains(chosen) else { return }
        planning.insert(chosen)
        let machine = target
        Task {
            let plan: SwitchPlan
            do {
                plan = try await api.installations.planInstall(machineId: machine, agent: agent, method: chosen)
            } catch {
                // A plan the backend cannot make shows as one that cannot run (as on the Installations page).
                plan = .unsupported(SwitchPlan.Unsupported(reason: .unknownInstall, tool: nil))
            }
            planning.remove(chosen)
            guard isAgentStep, machine == target else { return }
            plans[chosen] = plan
        }
    }

    /// Why a launch did not start (the Installations page words it the same way); nil when it started.
    private static func failureDetail(_ outcome: LaunchOutcome) -> String? {
        switch outcome {
        case .started: nil
        case .agentNotFound(let missing): missing.command
        case .folderMissing(let missing): missing.folder
        case .cliMissing(let missing): missing.path
        case .appMissing(let missing): missing.appId
        case .helperMissing(let missing): missing.name
        case .failed(let failed): failed.error
        case .folderNotMapped(let missing): missing.review.localFolder
        case .accessNotGiven(let missing): missing.offer.machineId
        }
    }

    private func showInstallFailure(_ detail: String) {
        installStarted = false
        error = texts.launchError
        errorDetail = detail
    }
}
