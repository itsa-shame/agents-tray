import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The machine select of the Subscriptions and Installations pages (U2), shown once a server is stored: "This computer
/// (host)", then each server (the options' values are machine ids, `local` first); under it a server that is not
/// connected says why (its last data shows, its calls are refused).
struct MachineSelect: View {
    let id: String
    let noteId: String
    let model: SettingsModel
    let selected: String
    let note: String
    let choose: @MainActor (String) -> Void

    var body: some View {
        if model.hasServers {
            HStack {
                Text(model.texts.machineSelectField)
                ChoiceSelect(id: id, options: model.machineOptions, selected: selected, choose: choose)
            }
            if !note.isEmpty { HelpText(id: noteId, text: note, color: .orange) }
        }
    }
}
