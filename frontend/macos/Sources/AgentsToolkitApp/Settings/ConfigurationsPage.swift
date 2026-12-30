import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The Configurations page, laid out like Launch › Method: the agent, the subscription ("All subscriptions" first: the
/// agent's default), and the table of the agent's configurations with the picked one's checked (+ − ⧉ ✎; a configuration is
/// made and edited in its sheet, ConfigurationSheetView).
struct ConfigurationsPage: View {
    @Bindable var model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.configurationsField, isMatch: model.isHit(SettingsKey.configurations))
            HStack {
                Text(texts.agentField)
                ChoiceSelect(id: "configurations-agent",
                             options: model.launchAgents.map { (wireName($0.rawValue), $0.displayName) },
                             selected: wireName(model.shownLaunchAgent.rawValue)) { value in
                    if let agent = AgentKind(rawValue: value.lowercased()) { model.chooseLaunchAgent(agent) }
                }
            }
            HStack {
                Text(texts.methodScopeField)
                ChoiceSelect(id: "configurations-scope", options: model.configScopeOptions, selected: model.shownConfigScope) {
                    model.chooseConfigScope($0)
                }
            }
            HStack(spacing: 2) {
                ToolbarButton(id: "configurations-add", symbol: "plus", tip: texts.addConfiguration) {
                    model.addConfigInSheet()
                }
                ToolbarButton(id: "configurations-remove", symbol: "minus", tip: texts.removeConfiguration,
                              enabled: model.selectedConfig != nil) { model.removeConfig() }
                ToolbarButton(id: "configurations-copy", symbol: "doc.on.doc", tip: texts.copyConfiguration,
                              enabled: model.selectedConfig != nil) { model.copyConfig() }
                ToolbarButton(id: "configurations-edit", symbol: "pencil", tip: texts.editConfiguration,
                              enabled: model.canEditConfig) { model.editConfig() }
            }
            table
            HelpText(id: "configurations-help", text: model.configTableHelp)
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(model.configChoiceColumn).frame(width: 60, alignment: .leading)
                Text(texts.columnName).frame(width: 160, alignment: .leading)
                Text(texts.argumentsField).frame(maxWidth: .infinity, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).padding(6)
            Divider()
            ForEach(model.configRows) { row in
                HStack {
                    Button { model.chooseConfigDefault(row.configId) } label: {
                        Image(systemName: row.isDefault ? "largecircle.fill.circle" : "circle")
                            .foregroundStyle(row.isDefault ? Color.accentColor : .secondary)
                    }
                    .buttonStyle(.plain).frame(width: 60, alignment: .leading)
                    .control("default", state: ["isChecked": .bool(row.isDefault)],
                             actions: ControlActions(click: { model.chooseConfigDefault(row.configId) }))
                    Text(row.name).fontWeight(row.isSelected ? .semibold : .regular)
                        .frame(width: 160, alignment: .leading).contentShape(Rectangle())
                        .onTapGesture(count: 2) { model.editConfig(row.configId) }
                        .onTapGesture { model.selectConfig(row.configId) }
                        .control("name", text: row.name,
                                 actions: ControlActions(click: { model.selectConfig(row.configId) },
                                                         doubleClick: { model.editConfig(row.configId) }))
                    Text(row.arguments).foregroundStyle(.secondary).lineLimit(1).frame(maxWidth: .infinity, alignment: .leading)
                        .control("arguments", text: row.arguments)
                }
                .padding(.horizontal, 6).padding(.vertical, 3)
                .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
                .control("config:\(row.id)", text: row.name,
                         model: ["Id": .of(row.configId), "Key": .string(row.id), "Name": .string(row.name),
                                 "Arguments": .string(row.arguments), "IsDefault": .bool(row.isDefault),
                                 "IsSelected": .bool(row.isSelected)])
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        .control("configurations-rows")
    }
}
