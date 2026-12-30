import AgentsToolkitPresentation
import SwiftUI

/// The arrow beside "New agent": "New agent in" as a popover of its own (C#'s FolderMenu), since a native menu has no
/// search box and no button in a row. The engine opens it with a click on `card-new-agent-folders`.
struct FolderMenuButton: View {
    let model: CardModel
    @State private var shown = false

    var body: some View {
        Button {
            shown = true
        } label: {
            Image(systemName: "chevron.down")
        }
        .help(model.texts.newAgentIn)
        .control("card-new-agent-folders", state: ["tooltip": .string(model.texts.newAgentIn)],
                 actions: ControlActions(click: { shown = true }))
        .popover(isPresented: $shown, arrowEdge: .bottom) {
            if let menu = model.folderMenuModel() {
                FolderMenuView(menu: menu, present: model.present, close: { shown = false })
            }
        }
    }
}

/// The menu itself: a search box (focused, Enter starts the first folder it leaves), the folders it matches, each with
/// a hide button but the default one (the menu stays open), then the rest of the menu; a submenu opens as a native menu.
struct FolderMenuView: View {
    private static let width: CGFloat = 340
    private static let listHeight: CGFloat = 320

    let menu: FolderMenuModel
    let present: @MainActor ([MenuEntry]) -> Void
    let close: @MainActor () -> Void
    @State private var query = ""
    @State private var hidden = Set<String>()
    @FocusState private var searching: Bool

    var body: some View {
        let rows = menu.matching(query, hidden: hidden)
        VStack(alignment: .leading, spacing: 4) {
            TextField(menu.searchPlaceholder, text: $query)
                .textFieldStyle(.roundedBorder)
                .focused($searching)
                .onSubmit { startFirst() }
                .control("folder-search", text: query,
                         actions: ControlActions(fill: { query = $0 }, submit: { startFirst() }))
            ScrollView {
                VStack(alignment: .leading, spacing: 0) {
                    ForEach(rows) { row in folderRow(row) }
                }
            }
            .frame(maxHeight: Self.listHeight)
            .fixedSize(horizontal: false, vertical: true)
            if rows.isEmpty {
                Text(menu.noMatch).font(.caption).foregroundStyle(.secondary).padding(.horizontal, 6)
            }
            ForEach(Array(menu.rest.enumerated()), id: \.offset) { _, entry in restRow(entry) }
        }
        .padding(8)
        .frame(width: Self.width)
        .onAppear { searching = true }
    }

    private func folderRow(_ row: FolderMenuRow) -> some View {
        HStack(spacing: 4) {
            Button {
                choose(row.start)
            } label: {
                Text(row.folder).fontWeight(row.isDefault ? .semibold : .regular).lineLimit(1).truncationMode(.middle)
                    .frame(maxWidth: .infinity, alignment: .leading).contentShape(Rectangle())
            }
            .buttonStyle(.plain)
            .control("folder:\(row.index)", text: row.folder, actions: ControlActions(click: { choose(row.start) }))
            if let hide = row.hide {
                Button {
                    hideFolder(row, hide)
                } label: {
                    Image(systemName: "eye.slash")
                }
                .buttonStyle(.borderless)
                .help(menu.hideTip)
                .control("folder-hide:\(row.index)", state: ["tooltip": .string(menu.hideTip)],
                         actions: ControlActions(click: { hideFolder(row, hide) }))
            }
        }
        .padding(.vertical, 3).padding(.horizontal, 6)
        .help(row.folder)
    }

    @ViewBuilder
    private func restRow(_ entry: MenuEntry) -> some View {
        switch entry {
        case .separator:
            Divider()
        case .command(let command):
            Button {
                choose(command.run)
            } label: {
                Text(command.text).frame(maxWidth: .infinity, alignment: .leading).contentShape(Rectangle())
            }
            .buttonStyle(.plain)
            .disabled(!command.isEnabled)
            .padding(.vertical, 3).padding(.horizontal, 6)
            .control("menu-item:\(command.id ?? command.text)", text: command.text, enabled: command.isEnabled,
                     actions: ControlActions(click: { choose(command.run) }))
        case .submenu(let title, let children):
            let closing = Self.closing(children, close)
            DataMenuButton(id: "menu-item:\(title)", menu: { closing }, present: present) {
                Text(title)
            }
            .menuStyle(.borderlessButton)
            .padding(.vertical, 3).padding(.horizontal, 6)
        }
    }

    private func startFirst() {
        if let first = menu.matching(query, hidden: hidden).first { choose(first.start) }
    }

    private func hideFolder(_ row: FolderMenuRow, _ hide: @MainActor () -> Void) {
        hidden.insert(row.folder)
        hide()
    }

    private func choose(_ run: @escaping @MainActor () -> Void) {
        close()
        run()
    }

    /// A submenu whose commands close the popover before they run.
    private static func closing(_ entries: [MenuEntry], _ close: @escaping @MainActor () -> Void) -> [MenuEntry] {
        entries.map { entry in
            switch entry {
            case .separator:
                return .separator
            case .submenu(let title, let children):
                return .submenu(title, closing(children, close))
            case .command(let command):
                return .command(command.text, id: command.id, isDefault: command.isDefault,
                                isChecked: command.isChecked, isEnabled: command.isEnabled) {
                    close()
                    command.run()
                }
            }
        }
    }
}
