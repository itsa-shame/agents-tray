import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// A folder's own patterns in their sheet (PatternsSheet): the patterns one a line with how they read, the refusal of
/// a save, and git's rules for a repository.
struct PatternsSheetView: View {
    private static let rulesHeight: CGFloat = 90

    let sheet: PatternsSheet

    var body: some View {
        PatternsEditor(model: sheet.details, rulesHeight: Self.rulesHeight)
    }
}

private struct PatternsEditor: View {
    @Bindable var model: FolderDetailsModel
    let rulesHeight: CGFloat

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 6) {
            HelpText(id: "folder-patterns-help", text: texts.ignoresHelp)
            TextEditor(text: $model.ignores).font(.system(.body, design: .monospaced))
                .frame(maxHeight: .infinity)
                .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
                .control("folder-patterns", text: model.ignores, actions: ControlActions(fill: { model.ignores = $0 }))
            if let error = model.ignoresError { HelpText(id: "folder-patterns-error", text: error, color: .red) }
            if model.hasGitRules {
                Text(texts.gitRulesField).font(.headline)
                ScrollView {
                    Text(model.gitRulesText).font(.system(.caption, design: .monospaced)).textSelection(.enabled)
                        .frame(maxWidth: .infinity, alignment: .leading).padding(6)
                }
                .frame(height: rulesHeight)
                .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 4))
                .control("folder-git-rules", text: model.gitRulesText)
            }
        }
    }
}
