import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A launch configuration's sheet (ConfigurationSheet): Start (a new one's start, `config-start:<empty | preset id>`,
/// then the name), Flags (`flag:<flag>`, the agent's known flags from a select, "other flag…"), Variables
/// (`env:<name>`), Check (the command line it adds, its problems, the variables the tray sets itself). The editors are
/// the settings' own: every change is drafted at once.
struct ConfigurationSheetView: View {
    let sheet: ConfigurationSheet
    @Bindable var model: SettingsModel

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 8) {
                switch sheet.step {
                case .start: start
                case .flags: flags
                case .variables: variables
                case .check: check
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    @ViewBuilder private var start: some View {
        let texts = model.texts
        if sheet.isNew {
            Text(texts.configStartField)
            VStack(alignment: .leading, spacing: 4) {
                ForEach(sheet.startRows) { row in
                    RadioChoice(id: row.id, text: row.text, isChecked: row.isChecked) { sheet.chooseStart(row.value) }
                }
            }
            .control("config-starts")
        }
        Text(texts.columnName).padding(.top, sheet.isNew ? 6 : 0)
        FillField(id: "config-name", placeholder: texts.columnName, text: $model.configName) { sheet.primary() }
    }

    @ViewBuilder private var flags: some View {
        let texts = model.texts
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
    }

    @ViewBuilder private var variables: some View {
        let texts = model.texts
        Text(texts.environmentField).font(.headline)
        ForEach(model.envRows) { row in
            HStack {
                TextField("NAME", text: Binding(get: { row.name }, set: { model.setVariable(row.id, name: $0) }))
                    .textFieldStyle(.roundedBorder).frame(width: 200)
                TextField("", text: Binding(get: { row.value }, set: { model.setVariable(row.id, value: $0) }))
                    .textFieldStyle(.roundedBorder)
                    .control("value", text: row.value,
                             actions: ControlActions(fill: { model.setVariable(row.id, value: $0) }))
            }
            .padding(2)
            .background(row.isSelected ? Color.accentColor.opacity(0.12) : .clear)
            .onTapGesture { model.selectVariable(row.id) }
            .control("env:\(row.name)", text: row.name, actions: ControlActions(click: { model.selectVariable(row.id) }))
        }
        HStack {
            MenuSelect(id: "config-add-variable", title: texts.addVariable, options: model.envOptions) {
                model.addVariable($0)
            }
            ToolbarButton(id: "config-remove-variable", symbol: "minus", tip: texts.removeRow,
                          enabled: model.canRemoveVariable) { model.removeVariable() }
        }
    }

    @ViewBuilder private var check: some View {
        let texts = model.texts
        HelpText(id: "config-preview", text: model.configPreview)
        if !model.configProblems.isEmpty { HelpText(id: "config-problems", text: model.configProblems, color: .red) }
        Text(texts.trayVariablesField).font(.headline).padding(.top, 6)
        VStack(alignment: .leading, spacing: 4) {
            ForEach(model.trayVariableRows, id: \.name) { row in
                HStack(alignment: .firstTextBaseline) {
                    Text(row.name).font(.body.monospaced()).frame(width: 240, alignment: .leading)
                    Text(row.value).foregroundStyle(.secondary).lineLimit(1).truncationMode(.middle)
                    Text(texts.sessionOnlyTag).font(.caption).foregroundStyle(.secondary)
                }
                .help(row.help)
            }
        }
        .control("configurations-tray-variables")
    }
}
