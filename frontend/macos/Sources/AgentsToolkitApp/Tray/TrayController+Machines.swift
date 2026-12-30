import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit

/// Remote agents' data and windows (docs/remote-agents/ui.md): the machines from `machines.list` and
/// `machines.changed` (the card's tiles and sessions, the settings, the history), the runs' progress, the folder
/// mappings handed on to the settings, and the windows of their own (the Windows client's TrayController.Machines).
extension TrayController {
    /// Hooks the machines' notifications, actions and windows; called once from `start`.
    func wireMachines() {
        actions.openAddMachineWindow = { [weak self] in self?.windows.machines.showAddMachine() }
        actions.showAddSubscription = { [weak self] agent, machine in
            self?.windows.machines.showAddSubscription(agent, machine: machine)
            // Its waits end on a scan: the next one comes as for an open card.
            self?.wakeScanner()
        }
        // The Subscriptions page's "+": the window over the settings, the page's machine offered first.
        windows.settings.openAddSubscription = { [weak self] agent, machine in
            self?.actions.showAddSubscription?(agent, machine)
        }
        windows.settings.copySecret = SecretPasteboard.copy
        windows.machines.lastSnapshot = { [weak self] in self?.snapshot }
        actions.openCleanWindow = { [weak self] machine in self?.windows.machines.showClean(machine) }
        actions.reviewFolder = { [weak self] review, forLaunch in
            guard let self else { return nil }
            return await windows.machines.review(review, forLaunch: forLaunch)
        }
        actions.askAccess = { [weak self] offer in await self?.windows.machines.askAccess(offer) }
        actions.machines = { [weak self] in self?.machines ?? [] }
        actions.showMachine = { [weak self] id in self?.windows.showSettings(.machines, machineId: id) }
        actions.showFolder = { [weak self] id, folder in self?.windows.showFolder(machineId: id, localFolder: folder) }
        actions.onLaunchWaiting = { [weak self] id, request in self?.model.launchWaiting(id, request: request) }
        windows.machines.agentsHere = { [weak self] in self?.snapshot?.installed ?? [] }
        windows.machines.onMachineAdded = { [weak self] machine in
            self?.windows.showSettings(.machines, machineId: machine.id)
        }
        backend.onMachinesChanged = { [weak self] change in self?.showMachines(change.machines) }
        backend.onMachinesProgress = { [weak self] progress in self?.actions.progress.report(progress) }
        refreshMachines()
    }

    /// The machines as the backend has them (`machines.list`): at the start and after a reconnect.
    func refreshMachines() {
        Task { [weak self, backend] in
            do {
                let machines = try await backend.api.machines.list()
                self?.showMachines(machines)
            } catch {
                ClientLog.shared.error("machines: the list could not be read: \(error.localizedDescription)")
            }
        }
    }

    /// The folder mappings changed: the settings list them, the card follows a launch's first copy, Recent and the
    /// history name a server's sessions by their local folder.
    func foldersShown(_ folders: [FolderState]) {
        windows.settings.showFolders(folders)
        windows.history.applyPlaces(model.places)
        model.foldersChanged()
    }

    private func showMachines(_ next: [Machine]) {
        machines = next
        model.machines = next
        windows.settings.showMachines(next)
        windows.history.applyPlaces(model.places)
        windows.machines.factsChanged()
        applyLast()
    }
}
