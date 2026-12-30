import AgentsToolkitProtocol
import Foundation
import Observation

/// A row of a server's folders: the local folder (its copy there is in the details), the state in a few words, when its
/// files were last synchronized and from which side.
public struct FolderRow: Sendable, Hashable, Identifiable {
    public let localFolder: String
    public let serverFolder: String
    public let state: String
    public let level: StateLevel
    public let synced: String
    public let isSelected: Bool

    public var id: String { "folder:" + localFolder }
}

/// Settings › Machines › Folder sync (docs/remote-agents/ui.md): the server whose folders show (a select of the stored
/// servers), the table of its mappings (the folder here, its state in a few words, when its files were last
/// synchronized and from which side), "+" to copy another folder there (a folder picker, then the review), "−" to stop
/// keeping the selected one in step, and the selected mapping's details. A session's Resolve and the Machines page's
/// link open the page on their mapping or server. Machines and folders come from the backend's notifications through
/// the settings (the Windows client's FolderSyncViewModel).
@MainActor
@Observable
public final class FolderSyncModel {
    public private(set) var texts: Texts
    /// The stored servers, as the machines list has them.
    public private(set) var servers: [Machine] = []
    /// The selected mapping's details.
    public let details: FolderDetailsModel
    /// Opens the Machines page, where a server is added (set by the settings).
    @ObservationIgnored public var openMachines: () -> Void = {}
    /// Opens a sheet over the settings window (set by the settings).
    @ObservationIgnored public var openSheet: ((any SettingsSheet) -> Void)?

    var mappings: [FolderState] = []
    var selectedId: String?
    var selectedFolder: String?
    /// The moment the shown times ("2m ago") are counted from.
    var now = Date()
    let zone: TimeZone
    let actions: any FoldersActions

    public init(actions: any FoldersActions, texts: Texts, zone: TimeZone = .current) {
        self.actions = actions
        self.texts = texts
        self.zone = zone
        details = FolderDetailsModel(actions: actions, texts: texts)
    }

    /// A server is stored: the page has something to show; without one it says where servers are added.
    public var hasServers: Bool { !servers.isEmpty }

    /// The stored servers by name: the select's options (the value is the machine's id).
    public var machineOptions: [(value: String, text: String)] { servers.map { ($0.id, $0.name) } }

    /// The server whose folders show: the chosen one while it is stored, else the first; nil without servers.
    public var selected: Machine? { servers.first { $0.id == selectedId } ?? servers.first }

    public var selectedMachine: String { selected?.id ?? "" }

    /// The shown server is not connected: "build box is not connected: unreachable" and why; "" otherwise.
    public var machineNote: String { selected.map { MachineStates.note($0, texts, zone: zone) } ?? "" }

    public var rows: [FolderRow] {
        let mine = selectedMappings
        let shown = selectedMapping(of: mine)
        return mine.map { folder in
            let status = FolderStates.status(folder, texts)
            return FolderRow(localFolder: folder.localFolder, serverFolder: folder.serverFolder, state: status.text,
                             level: status.level, synced: FolderTimes.syncedShort(folder, texts, now: now, zone: zone),
                             isSelected: folder.localFolder == shown?.localFolder)
        }
    }

    public var hasNoFolders: Bool { selectedMappings.isEmpty }

    /// A folder can be copied to the shown server now: it is connected.
    public var canMapFolder: Bool { selected?.connection?.isConnected == true }

    /// The machines as `machines.list` / `machines.changed` gave them; the servers among them show.
    public func showMachines(_ machines: [Machine]) {
        servers = machines.filter { !$0.isLocal }
        showDetails()
    }

    /// The mappings as `folders.list` / `folders.changed` gave them.
    public func showFolders(_ folders: [FolderState], now: Date = Date()) {
        mappings = folders
        self.now = now
        showDetails()
    }

    /// The page shows a server's folders (the Machines page's link, the select).
    public func select(_ machineId: String) {
        guard selectedId != machineId else { return }
        selectedId = machineId
        selectedFolder = nil
        showDetails()
    }

    /// The page shows a server's mapping (a session's Resolve was clicked).
    public func showFolder(machineId: String, localFolder: String) {
        selectedId = machineId
        selectedFolder = localFolder
        showDetails()
    }

    public func selectFolder(_ localFolder: String) {
        selectedFolder = localFolder
        showDetails()
    }

    public func showTexts(_ next: Texts) {
        texts = next
        showDetails()
    }

    /// The page is shown again: the times ("2m ago") are counted from now.
    public func refresh(now: Date = Date()) {
        self.now = now
        showDetails()
    }

    public func addFolder() async {
        if canMapFolder, let server = selected { await actions.mapFolder(machineId: server.id) }
    }

    /// −: ends the selected mapping, after the question (keep or delete the copy).
    /// "Own patterns…": the selected folder's patterns in their sheet.
    public func openPatterns() {
        guard let folder = details.folder else { return }
        openSheet?(PatternsSheet(details: details, folder: folder.localFolder))
    }

    public func unmapFolder() async {
        await details.unmap()
    }

    private func showDetails() {
        details.show(selectedMapping(of: selectedMappings), texts: texts, now: now, zone: zone)
    }

    private var selectedMappings: [FolderState] {
        guard let machine = selected?.id else { return [] }
        return mappings.filter { $0.machineId == machine }
    }

    private func selectedMapping(of mine: [FolderState]) -> FolderState? {
        mine.first { $0.localFolder == selectedFolder } ?? mine.first
    }
}
