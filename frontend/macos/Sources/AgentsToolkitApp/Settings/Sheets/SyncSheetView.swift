import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The sync with the master in its sheet (SyncSheet): Choose ticks the items (`seed:<key>`); Review and Done list what
/// the ticked ones change (or that nothing would) and then what the sync did or why it was refused.
struct SyncSheetView: View {
    let sheet: SyncSheet
    let model: SettingsModel

    var body: some View {
        let texts = model.texts
        let lines = model.syncLines.joined(separator: "\n")
        ScrollView {
            VStack(alignment: .leading, spacing: 8) {
                if sheet.step == .choose {
                    Text(model.syncHelp).font(.callout).foregroundStyle(.secondary)
                        .fixedSize(horizontal: false, vertical: true)
                    Text(texts.syncItemsField)
                    ForEach(model.syncChoices, id: \.item.key) { choice in
                        CheckChoice(id: "seed:\(choice.item.key)", text: choice.text, isChecked: choice.chosen) {
                            model.toggleSyncItem(choice.item.key)
                        }
                    }
                } else {
                    if !model.syncLines.isEmpty {
                        Text(texts.syncChangesField)
                        Text(lines).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                            .fixedSize(horizontal: false, vertical: true)
                            .control("sync-form-changes", text: lines)
                    }
                    if model.syncShowsNothing { HelpText(id: "sync-form-nothing", text: texts.syncNothing) }
                    if !model.syncDone.isEmpty { HelpText(id: "sync-form-done", text: model.syncDone, color: .green) }
                }
                if let error = model.syncError { HelpText(id: "sync-form-error", text: error, color: .red) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
        }
        .control("sync-form")
    }
}
