import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The Subscriptions page: the agent type, the table with its toolbar, Claude's or the folder subscription's form.
struct SubscriptionsPage: View {
    @Bindable var model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.subscriptions, isMatch: model.isHit(SettingsKey.subscriptions))
            MachineSelect(id: "subscriptions-machine", noteId: "subscriptions-machine-note", model: model,
                          selected: model.selectedSubscriptionsMachine, note: model.subscriptionsMachineNote) {
                model.chooseSubscriptionsMachine($0)
            }
            HStack {
                Text(texts.agentField)
                ChoiceSelect(id: "subscriptions-agent",
                             options: model.agentTypes.map { (wireName($0.rawValue), $0.displayName) },
                             selected: wireName(model.shownAgentType.rawValue)) { value in
                    if let agent = AgentKind(rawValue: value.lowercased()) { model.chooseAgentType(agent) }
                }
            }
            HStack(spacing: 2) {
                ToolbarButton(id: "subscriptions-add", symbol: "plus", tip: model.addTip, enabled: model.canAddRow) { model.addRow() }
                ToolbarButton(id: "subscriptions-remove", symbol: "minus", tip: texts.removeAccount,
                              enabled: model.canRemoveRow) { model.removeRow() }
                ToolbarButton(id: "subscriptions-rename", symbol: "pencil", tip: texts.renameAccount,
                              enabled: model.canRenameRow) { model.renameRow() }
            }
            table
            HelpText(id: "subscriptions-help", text: texts.subscriptionsHelp)
            if model.showClaudeForm { claudeForm }
            if model.showFolderForm { folderForm }
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnDefault).frame(width: 60, alignment: .leading)
                Text(texts.columnName).frame(maxWidth: .infinity, alignment: .leading)
                Text(texts.columnPlan).frame(width: 140, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            if model.subscriptionRows.isEmpty {
                Text(model.emptyText).foregroundStyle(.secondary).padding(8)
                    .control("subscriptions-empty", text: model.emptyText)
            }
            ForEach(model.subscriptionRows) { row in SubscriptionLine(row: row, model: model) }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("subscriptions-rows")
    }

    private var claudeForm: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 8) {
            Text(texts.addTitle).font(.headline)
            Text(texts.addHelp).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            FillField(id: "claude-form-name", placeholder: texts.addName, text: $model.claudeName)
            FillField(id: "claude-form-token", placeholder: texts.addToken, text: $model.claudeToken, secure: true)
            Button(texts.addGetToken) { model.getToken() }.buttonStyle(.link)
                .control("claude-form-get-token", text: texts.addGetToken, actions: ControlActions(click: { model.getToken() }))
            if let error = model.claudeError { HelpText(id: "claude-form-error", text: error, color: .red) }
            HStack {
                Spacer()
                Button(texts.cancel) { model.cancelAddClaude() }
                    .control("claude-form-cancel", text: texts.cancel, actions: ControlActions(click: { model.cancelAddClaude() }))
                Button(texts.addButton) { model.confirmAddClaude() }.disabled(model.addBusy)
                    .control("claude-form-confirm", text: texts.addButton, enabled: !model.addBusy,
                             actions: ControlActions(click: { model.confirmAddClaude() }))
            }
        }
        .padding(10)
        .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 6))
    }

    private var folderForm: some View {
        let texts = model.texts
        let agent = model.folderForm ?? .codex
        let isAgy = agent == .antigravity
        return VStack(alignment: .leading, spacing: 8) {
            Text(isAgy ? texts.agyAddTitle : texts.codexAddTitle).font(.headline)
            Text(isAgy ? texts.agyAddHelp : texts.codexAddHelp).font(.callout).foregroundStyle(.secondary)
                .fixedSize(horizontal: false, vertical: true)
            if isAgy { HelpText(id: "folder-form-warning", text: texts.agyAddWarning, color: .orange) }
            FillField(id: "folder-form-name", placeholder: texts.addName, text: $model.folderName)
            Text(isAgy ? texts.agyCopyField : texts.codexCopyField)
            if model.seeds.isEmpty {
                Text(isAgy ? texts.agySeedNothing : texts.codexSeedNothing).foregroundStyle(.secondary)
            }
            ForEach(model.seeds, id: \.item.key) { seed in
                CheckChoice(id: "seed:\(seed.item.key)", text: seed.text, isChecked: seed.chosen) {
                    model.toggleSeed(seed.item.key)
                }
            }
            if let error = model.folderError { HelpText(id: "folder-form-error", text: error, color: .red) }
            HStack {
                Spacer()
                Button(texts.cancel) { model.cancelAddFolder() }
                    .control("folder-form-cancel", text: texts.cancel, actions: ControlActions(click: { model.cancelAddFolder() }))
                Button(texts.codexAddButton) { model.confirmAddFolder() }.disabled(model.addBusy)
                    .control("folder-form-confirm", text: texts.codexAddButton, enabled: !model.addBusy,
                             actions: ControlActions(click: { model.confirmAddFolder() }))
            }
        }
        .padding(10)
        .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 6))
    }
}

/// A subscription's row: the default's radio, the name (a click selects, two rename), the plan.
private struct SubscriptionLine: View {
    let row: SubscriptionRow
    @Bindable var model: SettingsModel

    var body: some View {
        HStack {
            Button { model.chooseDefault(row.id) } label: {
                Image(systemName: row.isDefault ? "largecircle.fill.circle" : "circle")
                    .foregroundStyle(row.isDefault ? Color.accentColor : .secondary)
            }
            .buttonStyle(.plain)
            .frame(width: 60, alignment: .leading)
            .control("default", state: ["isChecked": .bool(row.isDefault)],
                     actions: ControlActions(click: { model.chooseDefault(row.id) }))
            if row.isEditing {
                FillField(id: "rename-box", placeholder: "", text: $model.renameText) { model.saveRename() }
                Button(model.texts.saveButton) { model.saveRename() }
                    .control("rename-save", text: model.texts.saveButton, actions: ControlActions(click: { model.saveRename() }))
                Button(model.texts.cancel) { model.cancelRename() }
                    .control("rename-cancel", text: model.texts.cancel, actions: ControlActions(click: { model.cancelRename() }))
            } else {
                Text(row.name).fontWeight(row.isSelected ? .semibold : .regular)
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .contentShape(Rectangle())
                    .onTapGesture(count: 2) { model.startRename(row.id) }
                    .onTapGesture { model.selectRow(row.id) }
                    .control("name", text: row.name,
                             actions: ControlActions(click: { model.selectRow(row.id) },
                                                     doubleClick: { model.startRename(row.id) }))
            }
            Text(row.plan).foregroundStyle(.secondary).frame(width: 140, alignment: .leading)
                .control("plan", text: row.plan)
        }
        .padding(.horizontal, 6).padding(.vertical, 3)
        .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
        .control("subscription:\(row.id)", text: row.name,
                 model: ["Name": .string(row.name), "Plan": .string(row.plan), "IsDefault": .bool(row.isDefault),
                         "IsSelected": .bool(row.isSelected), "IsEditing": .bool(row.isEditing)])
    }
}
