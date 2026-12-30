import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// Settings › Agents › Telemetry: the agent, then its switches, ticked = off at launch (the default); for the Antigravity
/// CLI, which keeps the choice with the account, a note instead.
struct TelemetryPage: View {
    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            HStack {
                Text(model.texts.agentField)
                ChoiceSelect(id: "telemetry-agent",
                             options: model.launchAgents.map { (wireName($0.rawValue), $0.displayName) },
                             selected: wireName(model.shownLaunchAgent.rawValue)) { value in
                    if let agent = AgentKind(rawValue: value.lowercased()) { model.chooseLaunchAgent(agent) }
                }
            }
            PageHeading(text: model.texts.telemetryField, isMatch: model.isHit(SettingsKey.telemetry))
            if model.telemetryRows.isEmpty {
                HelpText(id: "telemetry-note", text: model.telemetryNote)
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
                .control("telemetry-switches")
                HelpText(id: "telemetry-help", text: model.texts.telemetryHelp)
            }
        }
    }
}
