import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The Subscriptions page: the machine, the agent type, the table with its toolbar (+ − ✎, the master's buttons, Copy
/// to…). "+" opens the Add subscription window; ✎, a double click, the sync and the copy open sheets.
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
                ToolbarButton(id: "subscriptions-add", symbol: "plus", tip: model.addTip) { model.addRow() }
                ToolbarButton(id: "subscriptions-remove", symbol: "minus", tip: texts.removeAccount,
                              enabled: model.canRemoveRow) { model.removeRow() }
                ToolbarButton(id: "subscriptions-rename", symbol: "pencil", tip: texts.editSubscription,
                              enabled: model.canEditRow) { model.editRow() }
                Divider().frame(height: 14).padding(.horizontal, 4)
                LinkButton(id: "subscriptions-make-master", text: texts.makeMaster, enabled: model.canMakeMaster) {
                    model.makeMaster()
                }
                LinkButton(id: "subscriptions-take-from-master", text: texts.takeFromMaster, enabled: model.canSync) {
                    model.takeFromMaster()
                }
                LinkButton(id: "subscriptions-give-to-master", text: texts.giveToMaster, enabled: model.canSync) {
                    model.giveToMaster()
                }
                // Skills, rules, MCP servers and the instructions into a subscription of another agent.
                LinkButton(id: "subscriptions-transfer", text: texts.transferButton, enabled: model.canTransfer) {
                    model.startTransfer()
                }
            }
            table
            if let error = model.subscriptionsError { HelpText(id: "subscriptions-error", text: error, color: .red) }
            HelpText(id: "subscriptions-help", text: texts.subscriptionsHelp)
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
}

/// A toolbar's text button (the master's): a link-styled action that can be greyed.
private struct LinkButton: View {
    let id: String
    let text: String
    var enabled = true
    let action: @MainActor () -> Void

    var body: some View {
        Button(text, action: action).buttonStyle(.link).disabled(!enabled)
            .control(id, text: text, enabled: enabled, actions: ControlActions(click: action))
    }
}

/// A subscription's row: the default's radio, the name (a click selects, two open its sheet), the master's mark, the
/// plan.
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
            Text(row.name).fontWeight(row.isSelected ? .semibold : .regular)
                .frame(maxWidth: .infinity, alignment: .leading)
                .contentShape(Rectangle())
                .onTapGesture(count: 2) { model.openSubscription(row.id) }
                .onTapGesture { model.selectRow(row.id) }
                .control("name", text: row.name,
                         actions: ControlActions(click: { model.selectRow(row.id) },
                                                 doubleClick: { model.openSubscription(row.id) }))
            if row.isMaster {
                Text(model.texts.masterBadge).font(.caption).foregroundStyle(.secondary)
                    .control("master", text: model.texts.masterBadge)
            }
            Text(row.plan).foregroundStyle(.secondary).frame(width: 140, alignment: .leading)
                .control("plan", text: row.plan)
        }
        .padding(.horizontal, 6).padding(.vertical, 3)
        .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
        .control("subscription:\(row.id)", text: row.name,
                 model: ["Name": .string(row.name), "Plan": .string(row.plan), "IsDefault": .bool(row.isDefault),
                         "IsSelected": .bool(row.isSelected)])
    }
}
