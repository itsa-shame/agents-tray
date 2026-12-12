import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// A state's colour: nothing to do in the text colour, a wait in the accent, a look in orange, an action in red.
func stateColor(_ level: StateLevel) -> Color {
    switch level {
    case .normal: .primary
    case .busy: .accentColor
    case .caution: .orange
    case .critical: .red
    }
}

/// Runs a model's async action from a button (the engine's click runs the same).
@MainActor
func asyncAction(_ work: @escaping @MainActor () async -> Void) -> @MainActor () -> Void {
    { Task { await work() } }
}

/// Settings › Machines (docs/remote-agents/ui.md, U1): the help, the machines table with its "+ − ✎", then this
/// computer's note or the selected server's details and its folders.
struct MachinesPageView: View {
    @Bindable var model: MachinesPageModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.settingsMachines)
            HelpText(id: "machines-help", text: texts.machinesHelp)
            HStack(spacing: 2) {
                ToolbarButton(id: "machines-add", symbol: "plus", tip: texts.addMachine) { model.add() }
                ToolbarButton(id: "machines-remove", symbol: "minus", tip: texts.removeMachine,
                              enabled: model.canRemove, action: asyncAction { await model.remove() })
                ToolbarButton(id: "machines-rename", symbol: "pencil", tip: texts.renameMachine,
                              enabled: model.canRename) { model.startRename() }
            }
            table
            if model.isServerSelected {
                MachineDetailsView(model: model)
                Divider().padding(.vertical, 4)
                MachineFoldersView(model: model)
            } else {
                HelpText(id: "machine-this-computer", text: texts.thisComputerHelp)
            }
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnName).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnAddress).frame(width: 240, alignment: .leading)
                Text(texts.columnState).frame(width: 120, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            ForEach(model.rows) { row in MachineLine(row: row, model: model) }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("machines-rows")
    }
}

/// A machine's row: a click selects it, a double click on a server's name renames it in place (Save, Cancel; Return
/// saves, Esc cancels).
private struct MachineLine: View {
    let row: MachineRow
    @Bindable var model: MachinesPageModel

    var body: some View {
        VStack(alignment: .leading, spacing: 2) {
            HStack {
                Image(systemName: row.isLocal ? "laptopcomputer" : "server.rack").foregroundStyle(.secondary)
                    .frame(width: 16)
                if row.isEditing {
                    // The editor takes the address's place too: the name column alone leaves its box too narrow.
                    editor
                } else {
                    name
                    Text(row.address).foregroundStyle(.secondary).lineLimit(1).truncationMode(.middle)
                        .frame(width: 240, alignment: .leading)
                        .control("address", text: row.address)
                }
                Text(row.state).foregroundStyle(stateColor(row.level)).lineLimit(1)
                    .frame(width: 120, alignment: .leading)
                    .control("state", text: row.state)
            }
            if row.isEditing, let error = model.renameError {
                Text(error).font(.callout).foregroundStyle(.red).padding(.leading, 24)
                    .control("machine-name-error", text: error)
            }
        }
        .padding(.horizontal, 6).padding(.vertical, 3)
        .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
        .control(row.rowId, text: row.name,
                 model: ["Id": .string(row.id), "Name": .string(row.name), "Address": .string(row.address),
                         "State": .string(row.state), "Level": .string(row.level.wireName),
                         "IsSelected": .bool(row.isSelected), "IsEditing": .bool(row.isEditing)],
                 actions: ControlActions(click: { model.select(row.id) },
                                         doubleClick: { model.startRename(row.id) }))
    }

    private var name: some View {
        Text(row.name).fontWeight(row.isSelected ? .semibold : .regular).lineLimit(1)
            .frame(maxWidth: .infinity, alignment: .leading)
            .contentShape(Rectangle())
            .onTapGesture(count: 2) { model.startRename(row.id) }
            .onTapGesture { model.select(row.id) }
            .control("name", text: row.name,
                     actions: ControlActions(click: { model.select(row.id) },
                                             doubleClick: { model.startRename(row.id) }))
    }

    private var editor: some View {
        HStack(spacing: 4) {
            FillField(id: "machine-name", placeholder: "", text: $model.renameText, submit: asyncAction { await model.saveRename() })
                .onExitCommand { model.cancelRename() }
            Button(model.texts.saveButton, action: asyncAction { await model.saveRename() })
                .control("machine-name-save", text: model.texts.saveButton,
                         actions: ControlActions(click: asyncAction { await model.saveRename() }))
            Button(model.texts.cancel) { model.cancelRename() }
                .control("machine-name-cancel", text: model.texts.cancel,
                         actions: ControlActions(click: { model.cancelRename() }))
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}
