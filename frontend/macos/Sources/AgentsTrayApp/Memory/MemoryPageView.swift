import AgentsTrayPresentation
import AgentsTrayProtocol
import SwiftUI

/// Settings › Agents › Memory (docs/shared-memory/PLAN.md): the help, the switch of the shared memory, what keeps its
/// store from running (with Try again), the store's facts (its state with the download's bar, its version, program,
/// data folder with its size, its address while it runs) and, while it runs, the import of the agents' own notes in
/// a sheet (MemoryImportSheetView).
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
            if model.showsImport { importSection }
        }
    }

    /// The import's title, what it does and "Scan for built-in memories…", which opens its sheet.
    private var importSection: some View {
        let texts = model.texts
        return VStack(alignment: .leading, spacing: 6) {
            Text(texts.memoryImportTitle).font(.headline)
            HelpText(id: "memory-import-help", text: texts.memoryImportHelp)
            Button(texts.memoryImportFind) { model.openImport() }
                .control("memory-import-find", text: texts.memoryImportFind,
                         actions: ControlActions(click: { model.openImport() }))
        }
        .padding(.top, 8)
        .control("memory-import")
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
