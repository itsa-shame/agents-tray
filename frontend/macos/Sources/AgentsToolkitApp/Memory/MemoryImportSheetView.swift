import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The import's sheet (MemoryImportSheet): Find shows the scan and what it found nothing of, Choose the filter, Select
/// all and the groups in a list that fills the sheet with how many are ticked, Import the work and what was written.
struct MemoryImportSheetView: View {
    let sheet: MemoryImportSheet

    var body: some View {
        let model = sheet.importer
        let texts = model.texts
        VStack(alignment: .leading, spacing: 8) {
            switch sheet.step {
            case .find:
                HelpText(id: "memory-import-help", text: texts.memoryImportHelp)
            case .choose:
                MemoryImportChoices(model: model)
            case .importing:
                EmptyView()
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
            if sheet.step == .importing, let done = model.done {
                HelpText(id: "memory-import-done", text: done, color: .green)
            }
        }
        .control("memory-import")
    }
}

/// Choose: the filter and Select all over the groups found, each a check box, and how many are ticked.
private struct MemoryImportChoices: View {
    @Bindable var model: MemoryImportModel

    var body: some View {
        let texts = model.texts
        let selectAll: @MainActor @Sendable () -> Void = { model.selectAll() }
        HStack(spacing: 8) {
            TextField(texts.memoryImportFilter, text: $model.filter).textFieldStyle(.roundedBorder)
                .control("memory-import-filter", text: model.filter, actions: ControlActions(fill: { model.filter = $0 }))
            Button(model.selectAllText, action: selectAll).disabled(!model.canSelectAll)
                .control("memory-import-select-all", text: model.selectAllText, enabled: model.canSelectAll,
                         actions: ControlActions(click: selectAll))
        }
        ScrollView {
            VStack(alignment: .leading, spacing: 4) {
                ForEach(model.visibleRows) { row in
                    CheckChoice(id: row.id, text: row.text, isChecked: row.isChecked) { model.toggle(row.id) }
                }
                if model.showsNoMatch { HelpText(id: "memory-import-no-match", text: texts.memoryImportNoMatch) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(8)
        }
        .frame(maxHeight: .infinity)
        .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
        .control("memory-import-rows")
        HelpText(id: "memory-import-ticked", text: model.ticked)
    }
}
