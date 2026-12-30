import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Launch › Method, laid out like Configurations (the Windows client's Method page): the subscription select
/// ("All subscriptions" first: the default method), then the table of the apps agents start in with the picked one's
/// method checked ("Default (…)" first for a subscription: it follows the default); an IDE's plugin column holds its
/// state or "Install Plugin". OK and Apply wait while a chosen IDE lacks the plugin. Under it, what Stop closes.
struct MethodPage: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.methodsField, isMatch: model.isHit(SettingsKey.methods))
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
            Divider().padding(.vertical, 4)
            stopAction
            Divider().padding(.vertical, 4)
            agentSessions
        }
    }

    /// What agents may do with other agents through the tray's MCP server (docs/open-session).
    private var agentSessions: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 6) {
            PageHeading(text: texts.agentSessionsField, isMatch: model.isHit(SettingsKey.methods))
            CheckChoice(id: "agents-open-sessions", text: texts.agentsOpenSessions,
                        isChecked: model.agentsOpenSessions) { model.toggleAgentsOpenSessions() }
            CheckChoice(id: "agents-run-headless", text: texts.agentsRunHeadless,
                        isChecked: model.agentsRunHeadless) { model.toggleAgentsRunHeadless() }
            HelpText(id: "agent-sessions-help", text: texts.agentSessionsHelp)
        }
    }

    /// What Stop closes besides the agent: its tab, or the whole window (an IDE's).
    private var stopAction: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 6) {
            PageHeading(text: texts.stopActionField, isMatch: model.isHit(SettingsKey.methods))
            RadioChoice(id: "stop-close-tab", text: texts.stopCloseTab, isChecked: model.stopClosesTab) {
                model.chooseStopAction(.closeTab)
            }
            RadioChoice(id: "stop-close-window", text: texts.stopCloseWindow, isChecked: model.stopClosesWindow) {
                model.chooseStopAction(.closeWindow)
            }
            HelpText(id: "stop-action-help", text: texts.stopActionHelp)
        }
    }
}
