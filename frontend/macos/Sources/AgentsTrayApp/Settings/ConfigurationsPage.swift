import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The Configurations page: the agent, the table of its configurations, the selected one's editor, the subscriptions'
/// own choices and what the tray sets itself.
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
            HStack(spacing: 2) {
                MenuSelect(id: "configurations-new", title: texts.addConfiguration,
                           options: model.newConfigOptions.map {
                               ($0.value == SettingsModel.emptyOption ? "empty" : $0.value, $0.text)
                           },
                           tip: texts.addConfiguration, symbol: "plus") {
                    model.addConfig(from: $0 == "empty" ? SettingsModel.emptyOption : $0)
                }
                ToolbarButton(id: "configurations-remove", symbol: "minus", tip: texts.removeConfiguration,
                              enabled: model.selectedConfig != nil) { model.removeConfig() }
                ToolbarButton(id: "configurations-copy", symbol: "doc.on.doc", tip: texts.copyConfiguration,
                              enabled: model.selectedConfig != nil) { model.copyConfig() }
            }
            table
            HelpText(id: "configurations-help", text: texts.configurationsHelp)
            if model.selectedConfig != nil { editor }
            subscriptions
            trayVariables
            telemetry
        }
    }

    private var table: some View {
        let texts = model.texts
        return VStack(spacing: 0) {
            HStack {
                Text(texts.columnDefault).frame(width: 60, alignment: .leading)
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
                        .onTapGesture { model.selectConfig(row.configId) }
                        .control("name", text: row.name, actions: ControlActions(click: { model.selectConfig(row.configId) }))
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

    private var editor: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 8) {
            FillField(id: "config-name", placeholder: texts.columnName, text: $model.configName)
            Text(texts.argumentsField).font(.headline)
            ForEach(model.flagRows) { row in
                HStack {
                    TextField("--flag", text: Binding(get: { row.flag }, set: { model.setFlag(row.id, flag: $0) }))
                        .textFieldStyle(.roundedBorder).frame(width: 200)
                    TextField("", text: Binding(get: { row.value }, set: { model.setFlag(row.id, value: $0) }))
                        .textFieldStyle(.roundedBorder)
                        .control("value", text: row.value, actions: ControlActions(fill: { model.setFlag(row.id, value: $0) }))
                }
                .padding(2)
                .background(row.isSelected ? Color.accentColor.opacity(0.12) : .clear)
                .onTapGesture { model.selectFlag(row.id) }
                .control("flag:\(row.flag)", text: row.flag, actions: ControlActions(click: { model.selectFlag(row.id) }))
            }
            HStack {
                MenuSelect(id: "config-add-flag", title: texts.addFlag, options: model.flagOptions) { model.addFlag($0) }
                ToolbarButton(id: "config-remove-flag", symbol: "minus", tip: texts.removeRow,
                              enabled: model.canRemoveFlag) { model.removeFlag() }
            }
            Text(texts.environmentField).font(.headline)
            ForEach(model.envRows) { row in
                HStack {
                    TextField("NAME", text: Binding(get: { row.name }, set: { model.setVariable(row.id, name: $0) }))
                        .textFieldStyle(.roundedBorder).frame(width: 200)
                    TextField("", text: Binding(get: { row.value }, set: { model.setVariable(row.id, value: $0) }))
                        .textFieldStyle(.roundedBorder)
                        .control("value", text: row.value, actions: ControlActions(fill: { model.setVariable(row.id, value: $0) }))
                }
                .padding(2)
                .background(row.isSelected ? Color.accentColor.opacity(0.12) : .clear)
                .onTapGesture { model.selectVariable(row.id) }
                .control("env:\(row.name)", text: row.name, actions: ControlActions(click: { model.selectVariable(row.id) }))
            }
            HStack {
                MenuSelect(id: "config-add-variable", title: texts.addVariable, options: model.envOptions) { model.addVariable($0) }
                ToolbarButton(id: "config-remove-variable", symbol: "minus", tip: texts.removeRow,
                              enabled: model.canRemoveVariable) { model.removeVariable() }
            }
            HelpText(id: "config-preview", text: model.configPreview)
            if !model.configProblems.isEmpty { HelpText(id: "config-problems", text: model.configProblems, color: .red) }
        }
        .padding(10)
        .background(Color.secondary.opacity(0.06), in: RoundedRectangle(cornerRadius: 6))
    }

    private var subscriptions: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.subscriptionsField).font(.headline)
            ForEach(model.subscriptionConfigRows, id: \.id) { row in
                HStack {
                    Text(row.name).frame(width: 160, alignment: .leading)
                    ChoiceSelect(id: "choice", options: row.options, selected: row.selected) {
                        model.chooseSubscriptionConfig(row.id, $0)
                    }
                }
                .control("subscription-config:\(row.id)", text: row.name)
            }
        }
        .control("configurations-subscriptions")
    }

    private var trayVariables: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.trayVariablesField).font(.headline)
            ForEach(model.trayVariableRows, id: \.name) { row in
                HStack(alignment: .firstTextBaseline) {
                    Text(row.name).font(.body.monospaced()).frame(width: 240, alignment: .leading)
                    Text(row.value).foregroundStyle(.secondary).lineLimit(1).truncationMode(.middle)
                    Text(model.texts.sessionOnlyTag).font(.caption).foregroundStyle(.secondary)
                }
                .help(row.help)
            }
        }
        .control("configurations-tray-variables")
    }

    /// The agent's telemetry switches, ticked = off at launch; for the Antigravity CLI a note instead.
    private var telemetry: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.telemetryField).font(.headline)
            if model.telemetryRows.isEmpty {
                HelpText(id: "configurations-telemetry-note", text: model.telemetryNote)
            } else {
                VStack(alignment: .leading, spacing: 6) {
                    ForEach(model.telemetryRows, id: \.id) { row in
                        VStack(alignment: .leading, spacing: 1) {
                            CheckChoice(id: "off", text: row.label, isChecked: row.isOff) { model.toggleTelemetry(row.id) }
                            Text(row.setting).font(.caption.monospaced()).foregroundStyle(.tertiary).padding(.leading, 20)
                        }
                        .control("telemetry:\(row.id)", text: row.label)
                    }
                }
                .control("configurations-telemetry")
                HelpText(id: "configurations-telemetry-help", text: model.texts.telemetryHelp)
            }
        }
    }
}
