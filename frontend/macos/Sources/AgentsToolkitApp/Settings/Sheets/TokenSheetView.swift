import AgentsToolkitPresentation
import SwiftUI

/// A token's sheet (TokenSheet): its name, what an agent with it may do (sending a prompt under opening a session, which
/// it needs), the skill about it, and the subscriptions that have it, in two columns so that six of them stand in the
/// sheet as it opens; only the help is under them, so the skill is above. Return in the name keeps the token.
struct TokenSheetView: View {
    @Bindable var sheet: TokenSheet
    let texts: Texts

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 12) {
                VStack(alignment: .leading, spacing: 4) {
                    HStack {
                        Text(texts.addName)
                        FillField(id: "token-name", placeholder: "", text: $sheet.name) { sheet.primary() }
                    }
                    if !sheet.problem.isEmpty { HelpText(id: "token-problem", text: sheet.problem, color: .red) }
                }
                VStack(alignment: .leading, spacing: 4) {
                    Text(texts.agentSessionsField)
                    CheckChoice(id: "token-open", text: texts.agentsOpenSessions, isChecked: sheet.allowed.open) {
                        sheet.toggleOpen()
                    }
                    CheckChoice(id: "token-send", text: texts.agentsSendPrompts, isChecked: sheet.allowed.send,
                                enabled: sheet.allowed.open) { sheet.toggleSend() }
                        .padding(.leading, 20)
                    CheckChoice(id: "token-headless", text: texts.agentsRunHeadless, isChecked: sheet.allowed.headless) {
                        sheet.toggleHeadless()
                    }
                }
                CheckChoice(id: "token-skill", text: texts.tokenSkill, isChecked: sheet.skill) { sheet.toggleSkill() }
                VStack(alignment: .leading, spacing: 4) {
                    Text(texts.tokenSubscriptionsField)
                    let rows = sheet.subscriptionRows
                    let half = (rows.count + 1) / 2
                    HStack(alignment: .top) {
                        column(rows.prefix(half))
                        column(rows.dropFirst(half))
                    }
                }
                .control("token-subscriptions")
                HelpText(id: "token-rights-help", text: texts.agentSessionsHelp)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
    }

    private func column(_ rows: ArraySlice<TokenSubscriptionRow>) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            ForEach(rows) { row in
                CheckChoice(id: row.rowId, text: row.text, isChecked: row.isChecked, detail: row.note) {
                    sheet.toggle(subscription: row.id)
                }
            }
        }
        .frame(maxWidth: .infinity, alignment: .leading)
    }
}
