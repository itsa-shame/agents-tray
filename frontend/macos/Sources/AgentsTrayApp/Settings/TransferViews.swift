import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The copy to another agent under the subscriptions table (docs/shared-memory/PLAN.md, T1 to T6): the target, the
/// kinds to tick, what they would write with what the target agent will not honour of each, Copy, then what it did.
struct TransferFormView: View {
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        let form = model.transfer
        VStack(alignment: .leading, spacing: 8) {
            Text(form.title).font(.headline).control("transfer-form-title", text: form.title)
            HStack {
                Text(texts.transferTargetField)
                ChoiceSelect(id: "transfer-form-target", options: form.targets, selected: form.selectedTarget) {
                    model.chooseTransferTarget($0)
                }
            }
            if !form.help.isEmpty {
                Text(form.help).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
            }
            if !form.kinds.isEmpty {
                Text(texts.transferKindsField)
                ForEach(form.kinds) { choice in
                    CheckChoice(id: choice.id, text: choice.text, isChecked: choice.isChecked) {
                        form.toggleKind(choice.kind)
                    }
                }
            }
            if form.hasChanges {
                Text(texts.syncChangesField)
                Text(form.changesText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                    .fixedSize(horizontal: false, vertical: true)
                    .control("transfer-form-changes", text: form.changesText)
            }
            if form.showsNothing { HelpText(id: "transfer-form-nothing", text: texts.syncNothing) }
            if let error = form.error { HelpText(id: "transfer-form-error", text: error, color: .red) }
            if !form.done.isEmpty { HelpText(id: "transfer-form-done", text: form.done, color: .green) }
            HStack {
                Spacer()
                Button(form.closeText) { model.cancelTransfer() }
                    .control("transfer-form-cancel", text: form.closeText,
                             actions: ControlActions(click: { model.cancelTransfer() }))
                Button(texts.transferApply) { model.confirmTransfer() }.disabled(!form.canApply)
                    .control("transfer-form-apply", text: texts.transferApply, enabled: form.canApply,
                             actions: ControlActions(click: { model.confirmTransfer() }))
            }
        }
        .padding(10)
        .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 6))
        .control("transfer-form")
    }
}

/// What a new subscription's form has besides the master's items: the machine's subscriptions as sources of skills,
/// rules and MCP servers with what the ticked ones would copy, and Connect to common memory. The settings' form
/// (`folder-form`) and the Add subscription window (`add-subscription`) share it.
struct NewFolderExtrasView: View {
    let prefix: String
    let extras: NewFolderExtras
    let texts: Texts

    var body: some View {
        if extras.hasSources {
            VStack(alignment: .leading, spacing: 4) {
                Text(texts.addSourcesField)
                ForEach(extras.sources) { source in
                    CheckChoice(id: source.controlId, text: source.text, isChecked: source.isChecked) {
                        extras.toggleSource(source.id)
                    }
                }
                Text(texts.addSourcesHelp).font(.callout).foregroundStyle(.secondary)
                    .fixedSize(horizontal: false, vertical: true)
                if extras.hasPreview {
                    Text(texts.addSourcesPreviewField)
                    Text(extras.previewText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                        .fixedSize(horizontal: false, vertical: true)
                        .control("\(prefix)-sources-preview", text: extras.previewText)
                }
                if extras.showsNothing { HelpText(id: "\(prefix)-sources-nothing", text: texts.addSourcesNothing) }
            }
            .control("\(prefix)-sources")
        }
        if extras.showsMemory {
            CheckChoice(id: "\(prefix)-memory", text: texts.memoryConnect, isChecked: extras.connectMemory) {
                extras.toggleMemory()
            }
        }
    }
}
