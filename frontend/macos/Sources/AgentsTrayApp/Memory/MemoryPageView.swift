import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// Settings › Agents › Memory (docs/shared-memory/PLAN.md): the help, the switch of the shared memory, what keeps its
/// store from running (with Try again), the store's facts (its state with the download's bar, its version, program,
/// data folder with its size, its address while it runs) and, while it runs, the import of the agents' own notes.
struct MemoryPageView: View {
    private static let labelWidth: CGFloat = 130

    let model: MemoryModel

    var body: some View {
        let texts = model.texts
        let toggle = asyncAction { await model.setEnabled(!model.isEnabled) }
        let retry = asyncAction { await model.setEnabled(true) }
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: texts.settingsMemory)
            HelpText(id: "memory-help", text: texts.memoryHelp)
            CheckChoice(id: "memory-enable", text: texts.memoryEnable, isChecked: model.isEnabled,
                        enabled: model.canToggle, toggle: toggle)
            if let error = model.error { HelpText(id: "memory-error", text: error, color: .orange) }
            if model.canRetry {
                Button(texts.memoryRetry, action: retry).buttonStyle(.link)
                    .control("memory-retry", text: texts.memoryRetry, actions: ControlActions(click: retry))
            }
            if model.hasInfo { facts }
            if model.showsClean {
                let clean = asyncAction { await model.clean() }
                Button(texts.memoryClean, action: clean).disabled(!model.canClean)
                    .control("memory-clean", text: texts.memoryClean, enabled: model.canClean,
                             actions: ControlActions(click: clean))
            }
            if let cleaned = model.cleaned { HelpText(id: "memory-cleaned", text: cleaned, color: .green) }
            if model.showsImport { MemoryImportView(model: model.importer) }
        }
    }

    private var facts: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 6) {
            fact(texts.memoryStateField, model.stateText, id: "memory-state", color: stateColor(model.stateLevel))
            if model.isDownloading {
                ProgressView(value: model.progress).progressViewStyle(.linear).frame(maxWidth: 320)
                    .padding(.leading, Self.labelWidth + 8)
                    .control("memory-progress", state: ["value": .string(String(Int(model.progress * 100)))])
            }
            fact(texts.memoryVersionField, model.versionText, id: "memory-version")
            fact(texts.memoryProgramField, model.programText, id: "memory-program")
            fact(texts.memoryDataField, model.dataFolderText, id: "memory-data")
            fact(texts.memorySizeField, model.sizeText, id: "memory-size")
            if model.hasAddress { fact(texts.memoryAddressField, model.addressText, id: "memory-address") }
        }
        .control("memory-facts")
    }

    private func fact(_ label: String, _ value: String, id: String, color: Color = .primary) -> some View {
        HStack(alignment: .firstTextBaseline, spacing: 8) {
            Text(label).foregroundStyle(.secondary).frame(width: Self.labelWidth, alignment: .leading)
            Text(value).foregroundStyle(color).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                .control(id, text: value)
        }
    }
}

/// The Memory page's import of the agents' own notes: Scan for built-in memories, a check box per agent, project and type (none
/// ticked), Import, and the line that says what was written.
struct MemoryImportView: View {
    @Bindable var model: MemoryImportModel

    /// The rows' box: about seven rows high, scrolling on its own so the page keeps its length.
    private static let listHeight: CGFloat = 200

    var body: some View {
        let texts = model.texts
        let find = asyncAction { await model.find() }
        let run = asyncAction { await model.importTicked() }
        VStack(alignment: .leading, spacing: 8) {
            Text(texts.memoryImportTitle).font(.headline)
            HelpText(id: "memory-import-help", text: texts.memoryImportHelp)
            Button(texts.memoryImportFind, action: find).disabled(!model.canFind)
                .control("memory-import-find", text: texts.memoryImportFind, enabled: model.canFind,
                         actions: ControlActions(click: find))
            if model.hasRows {
                let selectAll: @MainActor @Sendable () -> Void = { model.selectAll() }
                HStack(spacing: 8) {
                    TextField(texts.memoryImportFilter, text: $model.filter).textFieldStyle(.roundedBorder)
                        .control("memory-import-filter", text: model.filter,
                                 actions: ControlActions(fill: { model.filter = $0 }))
                    Button(model.selectAllText, action: selectAll).disabled(!model.canSelectAll)
                        .control("memory-import-select-all", text: model.selectAllText, enabled: model.canSelectAll,
                                 actions: ControlActions(click: selectAll))
                }
                ScrollView {
                    VStack(alignment: .leading, spacing: 4) {
                        ForEach(model.visibleRows) { row in
                            CheckChoice(id: row.id, text: row.text, isChecked: row.isChecked) { model.toggle(row.id) }
                        }
                        if model.showsNoMatch {
                            HelpText(id: "memory-import-no-match", text: texts.memoryImportNoMatch)
                        }
                    }
                    .frame(maxWidth: .infinity, alignment: .leading)
                    .padding(8)
                }
                .frame(height: Self.listHeight)
                .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
                .control("memory-import-rows")
                HelpText(id: "memory-import-ticked", text: model.ticked)
            }
            if let working = model.working {
                HStack(spacing: 8) {
                    ProgressView().controlSize(.small)
                    Text(working).font(.caption).foregroundStyle(.secondary)
                }
                .control("memory-import-working", text: working)
            }
            if model.showsNone { HelpText(id: "memory-import-none", text: texts.memoryImportNone) }
            if let error = model.error { HelpText(id: "memory-import-error", text: error, color: .orange) }
            if let done = model.done { HelpText(id: "memory-import-done", text: done, color: .green) }
            if model.hasRows {
                Button(texts.memoryImportRun, action: run).buttonStyle(.borderedProminent).disabled(!model.canImport)
                    .control("memory-import-run", text: texts.memoryImportRun, enabled: model.canImport,
                             state: ["kind": .string("Accent")], actions: ControlActions(click: run))
            }
        }
        .padding(.top, 8)
        .control("memory-import")
    }
}
