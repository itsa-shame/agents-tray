import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// The selected mapping: its state (a bar during a download or the first pass), its facts (the copy's path, when the
/// files and the git history last moved and from which side, the line endings), Sync now and Open folder, the
/// conflicts and diverged refs with Keep this computer's / Keep the server's, the problems worded with their raw
/// detail, the own patterns (checked, saved) and git's rules.
struct FolderDetailsView: View {
    private static let patternsHeight: CGFloat = 90
    private static let rulesHeight: CGFloat = 80
    private static let labelWidth: CGFloat = 130

    @Bindable var model: FolderDetailsModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: 8) {
            Text(model.status.text).fontWeight(.semibold).foregroundStyle(stateColor(model.status.level))
                .control("folder-state", text: model.status.text)
            if let percent = model.percent { ProgressView(value: percent, total: 100).frame(maxWidth: 320) }
            VStack(alignment: .leading, spacing: 4) {
                fact(texts.folderCopyField, model.serverFolder, id: "folder-copy")
                fact(texts.folderFilesField, model.filesText, id: "folder-files")
                fact(texts.folderHistoryField, model.historyText, id: "folder-history")
                if !model.lineEndingsText.isEmpty {
                    fact(texts.folderLineEndingsField, model.lineEndingsText, id: "folder-line-endings")
                }
            }
            .control("folder-facts")
            HStack {
                Button(texts.exchangeNow, action: asyncAction { await model.exchange() })
                    .control("folder-exchange", text: texts.exchangeNow,
                             actions: ControlActions(click: asyncAction { await model.exchange() }))
                Button(texts.openFolder) { model.openLocal() }
                    .control("folder-open", text: texts.openFolder, actions: ControlActions(click: { model.openLocal() }))
            }
            if !model.conflicts.isEmpty { conflicts }
            if !model.problems.isEmpty { problems }
            patterns
            if model.hasGitRules { gitRules }
        }
        .padding(10)
        .background(Color.secondary.opacity(0.06), in: RoundedRectangle(cornerRadius: 6))
        .control("folder-details")
    }

    private func fact(_ label: String, _ value: String, id: String) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 8) {
            Text(label).font(.callout).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
            Text(value).font(.callout).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                .control(id, text: value)
        }
    }

    private var conflicts: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 4) {
            Text(texts.conflictsField).font(.headline)
            HelpText(id: "folder-conflicts-help", text: texts.conflictsHelp)
            ForEach(model.conflicts) { row in
                HStack(alignment: .firstTextBaseline) {
                    VStack(alignment: .leading, spacing: 1) {
                        Text(row.name).font(.system(.body, design: .monospaced)).lineLimit(1).truncationMode(.head)
                        Text(row.text).font(.callout).foregroundStyle(.secondary).fixedSize(horizontal: false, vertical: true)
                    }
                    .frame(maxWidth: .infinity, alignment: .leading)
                    Button(texts.keepLocal, action: asyncAction { await model.keepLocal(row) })
                        .control("keep-local", text: texts.keepLocal,
                                 actions: ControlActions(click: asyncAction { await model.keepLocal(row) }))
                    Button(texts.keepServer, action: asyncAction { await model.keepServer(row) })
                        .control("keep-server", text: texts.keepServer,
                                 actions: ControlActions(click: asyncAction { await model.keepServer(row) }))
                }
                .control(row.id, text: row.name, texts: [row.name, row.text],
                         model: ["Key": .string(row.ref.map { "ref:" + $0 } ?? row.path ?? ""),
                                 "Name": .string(row.name), "Text": .string(row.text), "IsRef": .bool(row.isRef)])
            }
        }
        .control("folder-conflicts")
    }

    private var problems: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.problemsField).font(.headline)
            ForEach(model.problems) { row in
                VStack(alignment: .leading, spacing: 1) {
                    Text(row.text).foregroundStyle(.red).fixedSize(horizontal: false, vertical: true)
                    if row.hasDetail {
                        Text(row.detail).font(.system(.caption, design: .monospaced)).foregroundStyle(.secondary)
                            .textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                    }
                }
                .control(row.id, text: row.text, texts: [row.text, row.detail])
            }
        }
        .control("folder-problems")
    }

    private var patterns: some View {
        let texts = model.texts
        let save = asyncAction { await model.saveIgnores() }
        return VStack(alignment: .leading, spacing: 4) {
            Text(texts.ignoresField).font(.headline)
            HelpText(id: "folder-patterns-help", text: texts.ignoresHelp)
            TextEditor(text: $model.ignores).font(.system(.body, design: .monospaced))
                .frame(height: Self.patternsHeight)
                .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
                .control("folder-patterns", text: model.ignores, actions: ControlActions(fill: { model.ignores = $0 }))
            if let error = model.ignoresError { HelpText(id: "folder-patterns-error", text: error, color: .red) }
            Button(texts.saveIgnores, action: save).disabled(!model.ignoresChanged)
                .control("folder-save-patterns", text: texts.saveIgnores, enabled: model.ignoresChanged,
                         actions: ControlActions(click: save))
        }
    }

    private var gitRules: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.gitRulesField).font(.headline)
            ScrollView {
                Text(model.gitRulesText).font(.system(.caption, design: .monospaced)).textSelection(.enabled)
                    .frame(maxWidth: .infinity, alignment: .leading).padding(6)
            }
            .frame(height: Self.rulesHeight)
            .background(Color.secondary.opacity(0.08), in: RoundedRectangle(cornerRadius: 4))
            .control("folder-git-rules", text: model.gitRulesText)
        }
    }
}
