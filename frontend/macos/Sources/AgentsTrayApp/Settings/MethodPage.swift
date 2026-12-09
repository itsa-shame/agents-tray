import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// Settings › Launch › Method: the apps agents start in (the default one checked; an IDE with its plugin's state and
/// "Install Plugin"), then each subscription's own. OK and Apply wait while a chosen IDE lacks the plugin.
struct MethodPage: View {
    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.methodDefaultTitle, isMatch: model.isHit(SettingsKey.methods))
            HelpText(id: "method-help", text: model.texts.methodHelp)
            if model.isSearchingApps {
                Text(model.texts.methodSearching).foregroundStyle(.secondary)
            }
            VStack(alignment: .leading, spacing: 6) {
                ForEach(model.methodRows) { row in MethodRowView(model: model, row: row) }
            }
            .control("method-apps")
            if !model.methodBlockedText.isEmpty {
                HelpText(id: "method-blocked", text: model.methodBlockedText, color: .red)
            }
            if !model.subscriptionMethodRows.isEmpty {
                Divider().padding(.vertical, 4)
                subscriptions
            }
            Divider().padding(.vertical, 4)
            stopAction
        }
    }

    /// What Stop closes besides the agent: its tab, or the whole window (an IDE's).
    private var stopAction: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.stopActionField).font(.headline)
            RadioChoice(id: "stop-close-tab", text: model.texts.stopCloseTab, isChecked: model.stopClosesTab) {
                model.chooseStopAction(.closeTab)
            }
            RadioChoice(id: "stop-close-window", text: model.texts.stopCloseWindow,
                        isChecked: model.stopClosesWindow) {
                model.chooseStopAction(.closeWindow)
            }
            HelpText(id: "stop-action-help", text: model.texts.stopActionHelp)
        }
    }

    private var subscriptions: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.subscriptionsField).font(.headline)
            ForEach(model.subscriptionMethodRows) { row in
                HStack {
                    Text(row.name).frame(width: 180, alignment: .leading)
                    ChoiceSelect(id: "choice", options: row.options.map { ($0.value, $0.text) },
                                 selected: row.selected) { model.chooseSubscriptionMethod(row, $0) }
                }
                .control("subscription-method:\(row.key)", text: row.name)
            }
            HelpText(id: "method-subscriptions-help", text: model.texts.methodSubscriptionsHelp)
        }
        .control("method-subscriptions")
    }
}

/// An app's row: its icon, the radio of the default method with where it is, the plugin's state and button.
private struct MethodRowView: View {
    let model: SettingsModel
    let row: MethodRow

    var body: some View {
        HStack(alignment: .center, spacing: 8) {
            AppIconView(app: row.app, size: 20)
            VStack(alignment: .leading, spacing: 2) {
                RadioChoice(id: "choose", text: row.name, detail: row.detail, isChecked: row.isDefault) {
                    model.chooseDefaultMethod(row.id)
                }
                if !row.helperText.isEmpty {
                    Text(row.helperText).font(.caption).foregroundStyle(.secondary).control("plugin-state", text: row.helperText)
                }
                if !row.note.isEmpty {
                    HelpText(id: "plugin-note", text: row.note)
                }
            }
            Spacer()
            if row.showInstall {
                Button(row.installText) { model.installHelper(row.id) }
                    .disabled(!row.canInstall)
                    .control("install-plugin", text: row.installText, enabled: row.canInstall,
                             actions: ControlActions(click: { model.installHelper(row.id) }))
            }
        }
        .control("method:\(row.id)", text: row.name,
                 model: ["Id": .string(row.id), "Name": .string(row.name), "Detail": .string(row.detail),
                         "IsDefault": .bool(row.isDefault), "ShowInstall": .bool(row.showInstall),
                         "IsInstalling": .bool(row.isInstalling),
                         "Helper": .string(wireName(row.app.helper.rawValue))])
    }
}
