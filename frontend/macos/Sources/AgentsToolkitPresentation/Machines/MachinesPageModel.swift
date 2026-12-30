import AgentsToolkitProtocol
import Foundation
import Observation

/// A row of the machines table: this computer first, then each server with its address and how its link stands.
public struct MachineRow: Sendable, Hashable, Identifiable {
    public let id: String
    public let name: String
    public let address: String
    public let state: String
    public let level: StateLevel
    public let isSelected: Bool
    public let isEditing: Bool

    public var rowId: String { "machine:" + id }
    public var isLocal: Bool { MachineIds.isLocal(id) }
}

/// Settings › Machines (docs/remote-agents/ui.md), like an IDE's table settings: the machines table (this computer
/// first, each server with its address and state; "+ − ✎" add, remove and rename a server), then the selected server's
/// details — its connection with the problem worded and when it is tried again, address, key and build, Update… (a
/// sheet with the run's steps, UpdateSheet) and Clean…, and links to its subscriptions, agents' CLIs and folders on their pages. Machines
/// come from the backend's notifications through the app (the Windows client's MachinesViewModel).
@MainActor
@Observable
public final class MachinesPageModel {
    public private(set) var texts: Texts
    public private(set) var machines: [Machine] = []
    /// An update of the selected server, its steps under the details.
    public let updateRun: RunModel
    /// The server an update set right in this opening (its name); nil until one ended well.
    var updatedName: String?
    /// The server being renamed in the table, its typed name and why it was refused.
    public internal(set) var renamingId: String?
    public var renameText = ""
    public internal(set) var renameError: String?

    var selectedId: String?
    var updateMachineId: String?
    let actions: any MachinesActions
    /// Opens another settings page with a machine chosen on it (Subscriptions, Installations, Folder sync; set by the
    /// settings).
    @ObservationIgnored public var showPage: (SettingsPage, String?) -> Void = { _, _ in }
    /// Opens a sheet over the settings window (set by the settings).
    @ObservationIgnored public var openSheet: ((any SettingsSheet) -> Void)?

    public init(actions: any MachinesActions, texts: Texts) {
        self.actions = actions
        self.texts = texts
        updateRun = RunModel(texts: texts)
        actions.progress.follow(updateRun)
    }

    /// The machine the details show: the chosen one while it is listed, else this computer.
    public var selected: Machine {
        machines.first { $0.id == selectedId } ?? machines.first ?? Machine(id: MachineIds.local, name: "")
    }

    public var rows: [MachineRow] {
        let shown = selected.id
        return machines.map { machine in
            MachineRow(id: machine.id,
                       name: machine.isLocal ? "\(texts.thisComputer) (\(machine.name))" : machine.name,
                       address: machine.isLocal ? "" : MachineStates.address(machine.endpoint),
                       state: MachineStates.stateText(machine, texts), level: MachineStates.level(machine),
                       isSelected: machine.id == shown, isEditing: machine.id == renamingId)
        }
    }

    public var isServerSelected: Bool { !selected.isLocal }
    public var canRemove: Bool { isServerSelected && !updateRun.isRunning }
    public var canRename: Bool { isServerSelected && renamingId == nil }
    public var connectionText: String { MachineStates.stateText(selected, texts) }
    public var problemText: String? { MachineStates.problemText(selected, texts) }
    public var addressText: String { MachineStates.address(selected.endpoint) }
    public var keyText: String { selected.endpoint?.identityFile ?? texts.machineKeyAgent }
    public var buildText: String { selected.knownBuild ?? selected.connection?.build ?? texts.machineBuildUnknown }
    /// The server's part of the shared memory, in a line.
    public var memoryText: String { MachineStates.memoryText(selected, texts) }

    /// The server part is of another build: what Update does about it; "" otherwise.
    public var updateHelp: String {
        guard MachineStates.needsUpdate(selected) else { return "" }
        return Texts.format(texts.updateHelp, selected.connection?.build ?? selected.knownBuild ?? "?", actions.thisBuild)
    }

    /// Update stands out (the accent) while the server part needs it.
    public var updateNeeded: Bool { MachineStates.needsUpdate(selected) }

    /// Update reaches the server with the key: connected, or connected enough to see another build.
    public var canUpdate: Bool {
        isServerSelected && !updateRun.isRunning
            && (selected.connection?.state == .connected || selected.connection?.state == .needsUpdate)
    }

    /// Update… : the update can run, or the selected server's update ran in this opening (the sheet shows it).
    public var canOpenUpdate: Bool { canUpdate || (isServerSelected && showsUpdate) }

    public var canClean: Bool { isServerSelected && !updateRun.isRunning }
    /// The selected server's update ran in this opening: its steps show under the details.
    public var showsUpdate: Bool { updateRun.hasStarted && updateMachineId == selected.id }
    /// "build box is updated."; "" until the update ended well.
    public var updateDoneText: String { updatedName.map { Texts.format(texts.updateDone, $0) } ?? "" }
    public var hasUpdateDone: Bool { !updateDoneText.isEmpty && showsUpdate }
    public var subscriptionsLink: String { Texts.format(texts.machineSubscriptionsLink, selected.name) }
    public var installsLink: String { Texts.format(texts.machineInstallsLink, selected.name) }
    public var foldersLink: String { Texts.format(texts.machineFoldersLink, selected.name) }

    /// The machines as `machines.list` / `machines.changed` gave them, this computer first.
    public func showMachines(_ next: [Machine]) {
        machines = next
        if let renaming = renamingId, !next.contains(where: { $0.id == renaming }) { cancelRename() }
    }

    /// The page shows `machineId` (a tile's or a session's machine, a new server).
    public func select(_ machineId: String) {
        guard selectedId != machineId else { return }
        selectedId = machineId
        cancelRename()
        updatedName = nil
    }

    public func showTexts(_ next: Texts) {
        texts = next
        updateRun.showTexts(next)
    }

    public func add() { actions.openAddMachine() }

    public func remove() async {
        if canRemove { await actions.remove(selected) }
    }

    public func clean() {
        if canClean { actions.openClean(selected) }
    }

    /// Update… : the update's sheet for the selected server.
    public func openUpdate() {
        guard canOpenUpdate else { return }
        openSheet?(UpdateSheet(page: self))
    }

    public func openSubscriptions() { showPage(.subscriptions, selected.id) }

    public func openInstalls() { showPage(.versions, selected.id) }

    public func openFolders() { showPage(.folderSync, selected.id) }

    /// Esc: a rename in progress stops. True when there was one.
    @discardableResult
    public func cancelEditing() -> Bool {
        let editing = renamingId != nil
        cancelRename()
        return editing
    }

    /// Update in its sheet: this tray's build on the server with the key; its steps in the sheet.
    public func update() async {
        guard canUpdate else { return }
        let machine = selected
        let id = "update-" + UUID().uuidString.lowercased()
        updateMachineId = machine.id
        updatedName = nil
        updateRun.start(id: id, planned: RunSteps.update())
        let outcome: MachineRunOutcome
        do {
            outcome = try await actions.update(run: id, machineId: machine.id)
        } catch {
            outcome = MachineRunOutcome(failure: SetupFailure(reason: .failed, detail: error.localizedDescription))
        }
        updateRun.end(outcome.failure)
        if outcome.succeeded { updatedName = outcome.machine?.name ?? machine.name }
    }
}
