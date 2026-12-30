import AgentsToolkitProtocol
import Foundation

/// The table's rename (U13: inline, as subscriptions are renamed; checked 1–40, one line, here and by
/// `machines.rename`).
extension MachinesPageModel {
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
}
