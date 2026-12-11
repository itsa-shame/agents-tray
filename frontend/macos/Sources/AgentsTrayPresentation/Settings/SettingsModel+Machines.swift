import AgentsTrayProtocol
import Foundation

/// The settings' machines (docs/remote-agents/ui.md): the Machines page (`machinesPage`), and the machine select the
/// Subscriptions and Installations pages show once a server is stored ("This computer (host)", then each server by its
/// name). A server's subscriptions and installs live there (decision 4): those pages ask the backend about the machine
/// shown; while it is not connected they say why (the Windows client's SettingsViewModel.Machines).
extension SettingsModel {
    /// The stored servers.
    public var servers: [Machine] { allMachines.filter { !$0.isLocal } }

    /// A server is stored: the Subscriptions and Installations pages show the machine select.
    public var hasServers: Bool { !servers.isEmpty }

    /// This computer, then each server: the machine select's options (the value is the machine's id).
    public var machineOptions: [(value: String, text: String)] {
        allMachines.map { machine in
            (machine.id, machine.isLocal ? Texts.format(texts.thisComputerOption, machine.name) : machine.name)
        }
    }

    /// The machines as `machines.list` / `machines.changed` gave them, this computer first.
    public func showMachines(_ machines: [Machine]) {
        allMachines = machines
        machinesPage.showMachines(machines)
        updateSubscriptions()
        if selectedPage == .versions { refreshVersions(force: false) }
        updateVersions()
    }

    /// The folder mappings as `folders.list` / `folders.changed` gave them.
    public func showFolders(_ folders: [FolderState]) {
        machinesPage.showFolders(folders)
    }

    /// The settings open on `page` with `machineId` chosen there: the Subscriptions or Installations page shows that
    /// machine, the Machines page selects it.
    public func showPage(_ page: SettingsPage, machineId: String?) {
        switch page {
        case .subscriptions: chooseSubscriptionsMachine(machineId ?? MachineIds.local)
        case .versions: chooseVersionMachine(machineId ?? MachineIds.local)
        case .machines: if let machineId { machinesPage.select(machineId) }
        default: break
        }
        select(page)
    }

    /// The Machines page on one of a server's folders (a session's Resolve).
    public func showFolder(machineId: String, localFolder: String) {
        machinesPage.showFolder(machineId: machineId, localFolder: localFolder)
        select(.machines)
    }

    /// A server that is not connected: "build box is not connected: unreachable" and why; "" otherwise.
    func machineNote(_ machineId: String?) -> String {
        guard let machineId, let server = servers.first(where: { $0.id == machineId }),
              !MachineStates.isAvailable(server)
        else { return "" }
        let note = MachineStates.unavailableText(server, texts)
        return MachineStates.problemText(server, texts).map { "\(note). \($0)" } ?? note
    }

    /// A stored server's id, nil for this computer or a server no longer stored.
    func storedServer(_ machineId: String?) -> String? {
        guard let machineId, servers.contains(where: { $0.id == machineId }) else { return nil }
        return machineId
    }

    /// A server's drafted installs and freezes (its own settings, decision 4): the install the tray runs and the version
    /// a freeze keeps are saved there; a freeze written there. A failure is told; the rest goes on.
    func applyServerVersions(_ machineId: String, _ choices: VersionChoices) async {
        for (agent, executable) in choices.installs ?? [:] {
            let saved = state?.versions(on: machineId)[agent] ?? AgentVersionPref()
            await saveServerPref(machineId, agent, AgentVersionPref(install: executable, pinned: saved.pinned))
        }
        for (agent, frozen) in choices.freezes ?? [:] {
            do {
                let installs = try await api.installations.setFreeze(machineId: machineId, agent: agent, frozen: frozen)
                let saved = state?.versions(on: machineId)[agent] ?? AgentVersionPref()
                let tray = installs.find(saved.install) ?? installs.defaultInstall
                await saveServerPref(machineId, agent,
                                     AgentVersionPref(install: saved.install, pinned: frozen ? tray?.version : nil))
                ClientLog.shared.information("versions: \(agent.rawValue) updates on \(machineId) "
                    + (frozen ? "frozen" : "thawed"))
            } catch {
                ClientLog.shared.error("versions: could not \(frozen ? "freeze" : "thaw") \(agent.rawValue) on "
                    + "\(machineId): \(error.localizedDescription)")
                await actions?.alert(texts.actionError, error.localizedDescription)
            }
        }
        if storedServer(versionMachine) == machineId { rescanVersionsNow() }
    }

    private func saveServerPref(_ machineId: String, _ agent: AgentKind, _ pref: AgentVersionPref) async {
        do {
            try await api.settings.setVersionPref(machineId: machineId, agent: agent, pref: pref)
        } catch {
            ClientLog.shared.error("versions: \(agent.rawValue) on \(machineId) not saved: \(error.localizedDescription)")
            await actions?.alert(texts.actionError, error.localizedDescription)
        }
    }
}
