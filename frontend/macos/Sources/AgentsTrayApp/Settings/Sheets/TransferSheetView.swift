import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The copy to another agent in its sheet (TransferSheet; docs/shared-memory/PLAN.md, T1 to T6): Target picks the
/// subscription written to with the help, Choose the kinds, Review and Done what they would write with what the target
/// agent will not honour of each, then what the copy did.
struct TransferSheetView: View {
    let sheet: TransferSheet
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        let form = sheet.form
        ScrollView {
            VStack(alignment: .leading, spacing: 8) {
                switch sheet.step {
                case .target:
                    HStack {
                        Text(texts.transferTargetField)
                        ChoiceSelect(id: "transfer-form-target", options: form.targets, selected: form.selectedTarget) {
                            model.chooseTransferTarget($0)
                        }
                    }
                    if !form.help.isEmpty {
                        Text(form.help).font(.callout).foregroundStyle(.secondary)
                            .fixedSize(horizontal: false, vertical: true)
                    }
                case .choose:
                    Text(texts.transferKindsField)
                    ForEach(form.kinds) { choice in
                        CheckChoice(id: choice.id, text: choice.text, isChecked: choice.isChecked) {
                            form.toggleKind(choice.kind)
                        }
                    }
                case .review, .done:
                    if form.hasChanges {
                        Text(texts.syncChangesField)
                        Text(form.changesText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                            .fixedSize(horizontal: false, vertical: true)
                            .control("transfer-form-changes", text: form.changesText)
                    }
                    if form.showsNothing { HelpText(id: "transfer-form-nothing", text: texts.syncNothing) }
                    if !form.done.isEmpty { HelpText(id: "transfer-form-done", text: form.done, color: .green) }
                }
                if let error = form.error { HelpText(id: "transfer-form-error", text: error, color: .red) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
        .control("transfer-form")
    }
}
