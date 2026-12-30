import AgentsToolkitPresentation
import SwiftUI

/// Settings › Agents › MCP server (docs/open-session/PLAN.md): what agents may do with other agents through the tray's
/// own MCP server. The user's tokens for it get their place here (docs/server-access/PLAN.md, step 3).
struct McpPage: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 10) {
            HelpText(id: "mcp-help", text: texts.mcpHelp)
            PageHeading(text: texts.agentSessionsField, isMatch: model.isHit(SettingsKey.mcp))
            CheckChoice(id: "agents-open-sessions", text: texts.agentsOpenSessions,
                        isChecked: model.agentsOpenSessions) { model.toggleAgentsOpenSessions() }
            CheckChoice(id: "agents-run-headless", text: texts.agentsRunHeadless,
                        isChecked: model.agentsRunHeadless) { model.toggleAgentsRunHeadless() }
            HelpText(id: "agent-sessions-help", text: texts.agentSessionsHelp)
        }
    }
}
