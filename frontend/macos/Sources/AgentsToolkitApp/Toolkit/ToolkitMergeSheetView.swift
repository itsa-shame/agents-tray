import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The toolkit's sheet (ToolkitMergeSheet): on Conflicts, each conflict with a radio button per variant and the chosen
/// one's text under them (or that nothing differs); on Changes, what each folder gets, as text; the refusal or the
/// note that the folders changed meanwhile under both.
struct ToolkitMergeSheetView: View {
    let sheet: ToolkitMergeSheet
    let texts: Texts

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            if sheet.isConflictsStep {
                if sheet.hasConflicts { HelpText(id: "toolkit-merge-help", text: texts.toolkitChooseHelp) }
                if sheet.showsNoConflicts { HelpText(id: "toolkit-merge-no-conflicts", text: texts.toolkitNoConflicts) }
            }
            ScrollView {
                VStack(alignment: .leading, spacing: 12) {
                    if sheet.isConflictsStep {
                        ForEach(sheet.conflicts) { conflict in ConflictView(sheet: sheet, conflict: conflict) }
                    } else if sheet.showsNoChanges {
                        HelpText(id: "toolkit-merge-no-changes", text: texts.toolkitNoChanges)
                    } else {
                        Text(sheet.changesText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                            .fixedSize(horizontal: false, vertical: true)
                            .control("toolkit-merge-changes", text: sheet.changesText)
                    }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(8)
            }
            .frame(maxHeight: .infinity)
            .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
            if let error = sheet.error { HelpText(id: "toolkit-merge-error", text: error, color: .orange) }
        }
        .control("toolkit-merge")
    }
}

/// One conflict: its title, a radio button per variant, the chosen one's text to read.
private struct ConflictView: View {
    let sheet: ToolkitMergeSheet
    let conflict: ToolkitConflictRow

    var body: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(conflict.title).font(.headline)
            ForEach(conflict.variants) { variant in
                RadioChoice(id: variant.id, text: variant.label, isChecked: conflict.chosen == variant.variantId) {
                    sheet.choose(conflict.conflictId, variant.variantId)
                }
            }
            if !conflict.chosenText.isEmpty {
                Text(conflict.chosenText).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                    .fixedSize(horizontal: false, vertical: true).padding(.leading, 22)
            }
        }
        .control(conflict.id, text: conflict.title)
    }
}
