import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The review before a folder's first copy (`folder-review`; U16): what the folder is, git's rules and the paths git
/// ignores now (read-only), the own patterns (editable), the CRLF question with Switch to LF recommended, then Copy and
/// start (a launch) or Copy (the settings), and Cancel.
struct FolderReviewView: View {
    static let size = NSSize(width: 640, height: 780)
    private static let listHeight: CGFloat = 72

    var instance = "folder-review"
    @Bindable var model: FolderReviewModel

    var body: some View {
        let texts = model.texts
        VStack(spacing: 0) {
            ScrollView {
                VStack(alignment: .leading, spacing: 10) {
                    HelpText(id: "review-intro", text: model.intro, color: .primary)
                    HelpText(id: "review-kind", text: model.kindText)
                    if model.hasGitRules {
                        section(texts.gitRulesField, model.gitRulesText, id: "review-git-rules")
                    }
                    if model.hasIgnoredNow {
                        section(texts.reviewIgnoredNow, model.ignoredNowText, id: "review-ignored-now")
                    }
                    patterns
                    if model.hasCrlf { crlf }
                    if model.forLaunch { HelpText(id: "review-first-pass", text: texts.reviewFirstPassNote) }
                    if let error = model.error { HelpText(id: "review-error", text: error, color: .red) }
                }
                .frame(maxWidth: .infinity, alignment: .leading)
                .padding(16)
            }
            Divider()
            buttons.padding(12)
        }
        .frame(minWidth: Self.size.width, minHeight: Self.size.height)
        .controlWindow("folder-review", instance: instance)
    }

    private func section(_ title: String, _ text: String, id: String) -> some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(title).fontWeight(.semibold)
            ScrollView {
                Text(text).font(.system(.caption, design: .monospaced)).textSelection(.enabled)
                    .frame(maxWidth: .infinity, alignment: .leading).padding(6)
            }
            .frame(height: Self.listHeight)
            .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 4))
            .control(id, text: text)
        }
    }

    private var patterns: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 4) {
            Text(texts.ignoresField).fontWeight(.semibold)
            TextEditor(text: $model.ownPatterns).font(.system(.body, design: .monospaced))
                .frame(height: Self.listHeight)
                .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
                .control("review-patterns", text: model.ownPatterns, actions: ControlActions(fill: { model.ownPatterns = $0 }))
            HelpText(id: "review-patterns-help", text: texts.ignoresHelp)
            HelpText(id: "review-own-help", text: texts.reviewOwnHelp)
        }
    }

    private var crlf: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 6) {
            Text(texts.reviewCrlfTitle).fontWeight(.semibold)
            Text(model.crlfText).fixedSize(horizontal: false, vertical: true)
            RadioChoice(id: "review-crlf:Lf", text: texts.reviewCrlfLf, detail: texts.reviewCrlfLfDetail,
                        isChecked: model.switchToLf, enabled: !model.lfBlocked, detailLines: nil) { model.chooseLf() }
            RadioChoice(id: "review-crlf:Crlf", text: texts.reviewCrlfKeep, detail: texts.reviewCrlfKeepDetail,
                        isChecked: model.keepCrlf, detailLines: nil) { model.chooseCrlf() }
            if model.lfBlocked {
                HelpText(id: "review-crlf-uncommitted", text: texts.reviewCrlfUncommitted, color: .orange)
            }
        }
        .padding(10)
        .background(Color.orange.opacity(0.1), in: RoundedRectangle(cornerRadius: 6))
        .control("review-crlf", text: texts.reviewCrlfTitle, texts: [texts.reviewCrlfTitle, model.crlfText])
    }

    private var buttons: some View {
        let texts = model.texts
        return HStack {
            Spacer()
            Button(texts.cancel) { model.cancel() }.keyboardShortcut(.cancelAction)
                .control("review-cancel", text: texts.cancel, actions: ControlActions(click: { model.cancel() }))
            Button(model.confirmText) { model.confirm() }.buttonStyle(.borderedProminent)
                .keyboardShortcut(.defaultAction).disabled(model.isBusy)
                .control("review-confirm", text: model.confirmText, enabled: !model.isBusy,
                         actions: ControlActions(click: { model.confirm() }))
        }
    }
}
