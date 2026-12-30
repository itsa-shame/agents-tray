import AgentsToolkitPresentation
import SwiftUI

/// A data menu as SwiftUI menu content (a `Menu`'s or a `.contextMenu`'s): commands, checked ones with a mark,
/// submenus, separators.
struct MenuEntriesView: View {
    let entries: [MenuEntry]

    var body: some View {
        ForEach(Array(entries.enumerated()), id: \.offset) { _, entry in
            switch entry {
            case .separator:
                Divider()
            case .submenu(let title, let children):
                Menu(title) { MenuEntriesView(entries: children) }
            case .command(let command):
                Button {
                    command.run()
                } label: {
                    if command.isChecked {
                        Label(command.text, systemImage: "checkmark")
                    } else {
                        Text(command.text).fontWeight(command.isDefault ? .semibold : .regular)
                    }
                }
                .disabled(!command.isEnabled)
            }
        }
    }
}

/// A button that opens a data menu: natively on a click, or, while the test engine drives, handed to it.
struct DataMenuButton<Label: View>: View {
    let id: String
    let menu: @MainActor () -> [MenuEntry]
    let present: @MainActor ([MenuEntry]) -> Void
    var help = ""
    @ViewBuilder var label: Label

    var body: some View {
        Menu {
            MenuEntriesView(entries: menu())
        } label: {
            label
        }
        .menuIndicator(.hidden)
        .fixedSize()
        .help(help)
        .control(id, state: ["tooltip": .string(help)], actions: ControlActions(click: { present(menu()) }))
    }
}
