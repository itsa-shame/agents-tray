import AgentsTrayProtocol
import Foundation

/// A row of a server's folders: the local folder, its copy there, the state in a few words.
public struct FolderRow: Sendable, Hashable, Identifiable {
    public let localFolder: String
    public let serverFolder: String
    public let state: String
    public let level: StateLevel
    public let isSelected: Bool

    public var id: String { "folder:" + localFolder }
}

/// The table's rename (U13: inline, as subscriptions are renamed; checked 1–40, one line, here and by
/// `machines.rename`), and the selected server's folders: a table of its mappings, "+" to copy another folder there (a
/// folder picker, then the review), and the selected mapping's details. A card's Resolve opens the page on its mapping.
extension MachinesPageModel {
    public var folderRows: [FolderRow] {
        let mine = selectedMappings
        let shown = selectedMapping(of: mine)
        return mine.map { folder in
            let status = FolderStates.status(folder, texts)
            return FolderRow(localFolder: folder.localFolder, serverFolder: folder.serverFolder, state: status.text,
                             level: status.level, isSelected: folder.localFolder == shown?.localFolder)
        }
    }

    public var hasNoFolders: Bool { selectedMappings.isEmpty }

    /// A folder can be copied to the selected server now: it is connected.
    public var canMapFolder: Bool { isServerSelected && selected.connection?.isConnected == true }

    /// The mappings as `folders.list` / `folders.changed` gave them.
    public func showFolders(_ folders: [FolderState], now: Date = Date()) {
        mappings = folders
        showFolderDetails(now: now)
    }

    /// The page shows a server's mapping (a session's Resolve was clicked).
    public func showFolder(machineId: String, localFolder: String) {
        select(machineId)
        selectedFolder = localFolder
        showFolderDetails()
    }

    public func selectFolder(_ localFolder: String) {
        selectedFolder = localFolder
        showFolderDetails()
    }

    public func addFolder() async {
        if isServerSelected { await folderActions.mapFolder(machineId: selected.id) }
    }

    /// −: ends the selected mapping, after the question (keep or delete the copy).
    public func unmapFolder() async {
        await folderDetails.unmap()
    }

    // The rename.

    public func startRename(_ machineId: String? = nil) {
        let id = machineId ?? selected.id
        guard let machine = machines.first(where: { $0.id == id }), !machine.isLocal else { return }
        selectedId = id
        renamingId = id
        renameText = machine.name
        renameError = nil
    }

    public func saveRename() async {
        guard let id = renamingId else { return }
        guard Machine.checkedName(renameText) != nil else {
            renameError = texts.machineNameInvalid
            return
        }
        let error = await actions.rename(machineId: id, name: renameText)
        // Left (Esc, another row) while the backend saved it.
        guard renamingId == id else { return }
        renameError = error
        if error == nil { cancelRename() }
    }

    public func cancelRename() {
        renamingId = nil
        renameError = nil
    }

    func showFolderDetails(now: Date = Date()) {
        folderDetails.show(selectedMapping(of: selectedMappings), texts: texts, now: now)
    }

    private var selectedMappings: [FolderState] {
        let machine = selected.id
        return mappings.filter { $0.machineId == machine }
    }

    private func selectedMapping(of mine: [FolderState]) -> FolderState? {
        mine.first { $0.localFolder == selectedFolder } ?? mine.first
    }
}
