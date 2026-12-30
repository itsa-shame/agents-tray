import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Launch › Method, laid out like Configurations (the Windows client's Method page): the subscription select
/// ("All subscriptions" first: the default method), then the table of the apps agents start in with the picked one's
/// method checked ("Default (…)" first for a subscription: it follows the default); an IDE's plugin column holds its
/// state or "Install Plugin". OK and Apply wait while a chosen IDE lacks the plugin. Above it, what Stop closes.
struct MethodPage: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.methodsField, isMatch: model.isHit(SettingsKey.methods))
            // Above the table, which grows with the apps found: under it the choice would leave the window.
            HStack {
                Text(texts.stopActionField)
                ChoiceSelect(id: "stop-action", options: model.stopOptions.map { (wireName($0.action.rawValue), $0.text) },
                             selected: wireName(model.shownStopAction.rawValue)) { value in
                    if let option = model.stopOptions.first(where: { wireName($0.action.rawValue) == value }) {
                        model.chooseStopAction(option.action)
                    }
                }
                .help(texts.stopActionHelp)
            }
            HStack {
                Text(texts.methodScopeField)
                ChoiceSelect(id: "method-scope", options: model.methodScopeOptions.map { ($0.value, $0.text) },
                             selected: model.shownMethodScope) { model.chooseMethodScope($0) }
            }
            MethodTable(model: model)
            HelpText(id: "method-help", text: model.methodTableHelp)
            if !model.methodNotes.isEmpty {
                HelpText(id: "plugin-note", text: model.methodNotes, color: .primary)
            }
            if !model.methodBlockedText.isEmpty {
                HelpText(id: "method-blocked", text: model.methodBlockedText, color: .red)
            }
        }
    }
}
