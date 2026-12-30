import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The page open in the memory browser (docs/memory-browser/PLAN.md): its facts, its versions, what can be done with its
/// text, and the text: as Markdown, as written, in a box while it is edited, or what the chosen version changed.
struct OpenMemoryPageView: View {
    private static let versionsMaxHeight: CGFloat = 132
    private static let labelWidth: CGFloat = 76

    @Bindable var model: MemoryPageModel
    /// The versions' own height: the list takes it, up to `versionsMaxHeight`.
    @State private var versionsHeight: CGFloat = 0

    var body: some View {
        let texts = model.texts
        if let page = model.page {
            VStack(alignment: .leading, spacing: 8) {
                Text(page.title).font(.title3.weight(.semibold)).lineLimit(2).textSelection(.enabled)
                    .control("memory-page-title", text: page.title)
                facts(page)
                if let error = model.error { HelpText(id: "memory-page-error", text: error, color: .orange) }
                if model.showsVersions { versions }
                actions
                content
                    .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
                    .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
            }
        } else {
            HelpText(id: "memory-browser-choose", text: texts.memoryBrowserChoose)
        }
    }

    private func facts(_ page: MemoryPageInfo) -> some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 2) {
            fact(texts.memoryPageAdded, model.addedText, id: "memory-page-added")
            fact(texts.memoryPageChanged, model.changedText, id: "memory-page-changed")
            fact(texts.memoryPageProject, texts.memoryProject(page.project), id: "memory-page-project", isSmall: true)
            fact(texts.memoryPageKind, texts.memoryKind(page.kind), id: "memory-page-kind", isSmall: true)
            fact(texts.memoryPagePath, page.path, id: "memory-page-path", isSmall: true)
            fact(texts.memoryPageSession, model.sessionText, id: "memory-page-session", isSmall: true)
        }
    }

    @ViewBuilder private func fact(_ label: String, _ value: String, id: String, isSmall: Bool = false) -> some View {
        if !value.isEmpty {
            HStack(alignment: .firstTextBaseline, spacing: 8) {
                Text(label).font(.caption).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
                Text(value).font(isSmall ? .caption : .body).foregroundStyle(isSmall ? .secondary : .primary)
                    .lineLimit(1).truncationMode(.middle).textSelection(.enabled)
                    .control(id, text: value)
            }
        }
    }

    /// A click shows what a version changed, the first row the text again.
    private var versions: some View {
        VStack(alignment: .leading, spacing: 4) {
            Text(model.texts.memoryPageVersions).font(.headline)
            ScrollView {
                VStack(alignment: .leading, spacing: 0) {
                    ForEach(model.versions) { row in version(row) }
                }
                .padding(2)
                .control("memory-page-versions")
                .onGeometryChange(for: CGFloat.self) { $0.size.height } action: { versionsHeight = $0 }
            }
            .frame(height: min(versionsHeight, Self.versionsMaxHeight))
            .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
        }
    }

    private func version(_ row: MemoryVersionRow) -> some View {
        let isSelected = row.versionId == model.version
        let choose = asyncAction { await model.showVersion(row.versionId) }
        return Button(action: choose) {
            Text(row.text).font(.callout).lineLimit(1)
                .frame(maxWidth: .infinity, alignment: .leading).contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(.horizontal, 6).padding(.vertical, 4)
        .background(isSelected ? Color.accentColor.opacity(0.18) : Color.clear, in: RoundedRectangle(cornerRadius: 4))
        .control(row.id, text: row.text, state: ["isChecked": .bool(isSelected)], actions: ControlActions(click: choose))
    }

    /// Edit and how the text is shown, or Save and Cancel while it is edited.
    private var actions: some View {
        let texts = model.texts
        return HStack(spacing: 8) {
            if model.canEdit { button(texts.memoryEdit, "memory-page-edit") { model.edit() } }
            if model.showsBody { button(model.modeText, "memory-page-mode") { model.toggleMode() } }
            if model.isReadOnly { HelpText(id: "memory-page-read-only", text: texts.memoryReadOnly) }
            if model.isEditing {
                let save = asyncAction { await model.save() }
                Button(texts.memorySave, action: save).buttonStyle(.borderedProminent).disabled(!model.canSave)
                    .control("memory-page-save", text: texts.memorySave, enabled: model.canSave,
                             actions: ControlActions(click: model.canSave ? save : nil))
                if model.isConflict {
                    button(texts.memorySaveOver, "memory-page-save-over", asyncAction { await model.saveOver() })
                }
                button(texts.cancel, "memory-page-cancel") { model.endEdit() }
                if model.showsSessionNote { HelpText(id: "memory-page-session-note", text: texts.memorySessionNote) }
            }
        }
    }

    private func button(_ text: String, _ id: String, _ action: @escaping @MainActor () -> Void) -> some View {
        Button(text, action: action).control(id, text: text, actions: ControlActions(click: action))
    }

    @ViewBuilder private var content: some View {
        if model.isEditing {
            TextEditor(text: $model.draft).font(.system(.body, design: .monospaced))
                .scrollContentBackground(.hidden).padding(4)
                .control("memory-page-editor", text: model.draft, actions: ControlActions(fill: { model.draft = $0 }))
        } else if model.isDiffEmpty {
            HelpText(id: "memory-page-same", text: model.texts.memoryVersionSame).padding(8)
        } else if model.showsDiff {
            diff
        } else if model.isMarkdown {
            ScrollView {
                MarkdownText(blocks: Markdown.parse(model.body))
                    .frame(maxWidth: .infinity, alignment: .leading).padding(8)
                    .control("memory-page-markdown", text: model.body)
            }
            .id(model.page?.path)
        } else {
            ScrollView {
                Text(model.body).font(.system(.callout, design: .monospaced)).textSelection(.enabled)
                    .frame(maxWidth: .infinity, alignment: .leading).padding(8)
                    .control("memory-page-body", text: model.body)
            }
            .id(model.page?.path)
        }
    }

    private var diff: some View {
        ScrollView {
            LazyVStack(alignment: .leading, spacing: 0) {
                ForEach(model.diff) { line in
                    Text(line.text).font(.system(.callout, design: .monospaced))
                        .foregroundStyle(line.isAdded ? Color.green : line.isRemoved ? Color.red : Color.secondary)
                        .frame(maxWidth: .infinity, alignment: .leading)
                }
            }
            .textSelection(.enabled)
            .padding(8)
            .control("memory-page-diff")
        }
    }
}
