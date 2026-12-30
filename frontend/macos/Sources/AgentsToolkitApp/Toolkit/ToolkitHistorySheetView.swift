import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The toolkit's history in a sheet (ToolkitHistorySheet; docs/toolkit-history/PLAN.md): the changes on the left,
/// newest first, with Older changes under them; on the right the chosen change's entries, Restore this version and Only
/// this entry for the chosen entry, its diff, and what an undo would put back and leave. The sheet's action is Undo
/// this change.
struct ToolkitHistorySheetView: View {
    private static let listWidth: CGFloat = 210
    private static let entriesMaxHeight: CGFloat = 132

    let sheet: ToolkitHistorySheet
    let texts: Texts
    /// The entries' own height: the list takes it, up to `entriesMaxHeight`.
    @State private var entriesHeight: CGFloat = 0

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HelpText(id: "toolkit-history-help", text: texts.toolkitHistoryHelp)
            if sheet.hasFilter {
                HStack(spacing: 8) {
                    Text(sheet.filterText).font(.headline).control("toolkit-history-filter", text: sheet.filterText)
                    Button(texts.toolkitHistoryAllEntries) { sheet.narrow(nil) }
                        .control("toolkit-history-widen", text: texts.toolkitHistoryAllEntries,
                                 actions: ControlActions(click: { sheet.narrow(nil) }))
                }
            }
            if sheet.showsEmpty { HelpText(id: "toolkit-history-none", text: texts.toolkitHistoryEmpty) }
            HStack(alignment: .top, spacing: 8) {
                records.frame(width: Self.listWidth)
                change.frame(maxWidth: .infinity)
            }
            .frame(maxHeight: .infinity)
            if let note = sheet.note { HelpText(id: "toolkit-history-note", text: note) }
            if let error = sheet.error { HelpText(id: "toolkit-history-error", text: error, color: .orange) }
        }
    }

    private var records: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 2) {
                ForEach(sheet.records) { row in
                    HistoryRowView(row: row) { sheet.choose(row.recordId) }
                }
                if sheet.hasMore {
                    Button(texts.toolkitHistoryMore) { sheet.more() }
                        .padding(.top, 6)
                        .control("toolkit-history-more", text: texts.toolkitHistoryMore,
                                 actions: ControlActions(click: { sheet.more() }))
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .padding(4)
            .control("toolkit-history-records")
        }
        .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
    }

    private var change: some View {
        VStack(alignment: .leading, spacing: 6) {
            if sheet.showsSelectHint { HelpText(id: "toolkit-history-select", text: texts.toolkitHistorySelect) }
            entries
            if sheet.hasChange {
                actions
                diff
            }
            if !sheet.undoText.isEmpty {
                Text(sheet.undoText).font(.callout).fixedSize(horizontal: false, vertical: true)
                    .control("toolkit-undo-text", text: sheet.undoText)
            }
        }
    }

    /// A change of many entries (the history's start) scrolls past `entriesMaxHeight`; the diff keeps the rest.
    private var entries: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 2) {
                ForEach(sheet.entries) { entry in EntryRowView(entry: entry, sheet: sheet) }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .control("toolkit-change-entries")
            .onGeometryChange(for: CGFloat.self) { $0.size.height } action: { entriesHeight = $0 }
        }
        .frame(height: min(entriesHeight, Self.entriesMaxHeight))
    }

    /// Restore this version, and Only this entry while the list shows every entry.
    private var actions: some View {
        let restore: @MainActor () -> Void = { sheet.restore() }
        let narrow: @MainActor () -> Void = { sheet.narrow(sheet.entries.first(where: \.isSelected)?.key) }
        let restoreClick: (@MainActor () -> Void)? = sheet.canRestore ? restore : nil
        return HStack(spacing: 8) {
            Button(texts.toolkitHistoryRestore, action: restore)
                .disabled(!sheet.canRestore)
                .control("toolkit-restore", text: texts.toolkitHistoryRestore, enabled: sheet.canRestore,
                         actions: ControlActions(click: restoreClick))
            if sheet.canNarrow {
                Button(texts.toolkitHistoryOnlyEntry, action: narrow)
                    .control("toolkit-history-narrow", text: texts.toolkitHistoryOnlyEntry,
                             actions: ControlActions(click: narrow))
            }
        }
    }

    private var diff: some View {
        ScrollView([.vertical, .horizontal]) {
            VStack(alignment: .leading, spacing: 0) {
                ForEach(sheet.lines) { line in
                    Text(line.text)
                        .font(.system(.callout, design: .monospaced).weight(line.isHeader ? .semibold : .regular))
                        .foregroundStyle(line.isAdded ? Color.green : line.isRemoved ? Color.red : Color.secondary)
                        .textSelection(.enabled)
                        .fixedSize()
                        .control(line.id, text: line.text)
                }
            }
            .padding(6)
            .control("toolkit-diff")
        }
        .frame(maxHeight: .infinity)
        .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
    }
}

/// An entry of the open change: what happened to it; the chosen one filled, its diff under the list.
private struct EntryRowView: View {
    let entry: ToolkitEntryRow
    let sheet: ToolkitHistorySheet

    var body: some View {
        let choose: @MainActor () -> Void = { sheet.chooseEntry(entry.key) }
        return Button(action: choose) {
            Text(entry.title).lineLimit(1).truncationMode(.tail)
                .frame(maxWidth: .infinity, alignment: .leading)
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(.horizontal, 6).padding(.vertical, 2)
        .background(entry.isSelected ? Color.accentColor.opacity(0.18) : Color.clear, in: RoundedRectangle(cornerRadius: 4))
        .control(entry.id, text: entry.title, actions: ControlActions(click: choose))
    }
}

/// A change in a list of the history: when, what made it, the entries; the chosen one filled.
struct HistoryRowView: View {
    let row: ToolkitHistoryRow
    let choose: @MainActor () -> Void

    var body: some View {
        Button(action: choose) {
            VStack(alignment: .leading, spacing: 1) {
                Text(row.when).font(.caption).foregroundStyle(.tertiary)
                Text(row.title).fixedSize(horizontal: false, vertical: true)
                if !row.entries.isEmpty {
                    Text(row.entries).font(.caption).foregroundStyle(.secondary).lineLimit(1).truncationMode(.tail)
                }
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(.horizontal, 6).padding(.vertical, 4)
        .background(row.isSelected ? Color.accentColor.opacity(0.18) : Color.clear, in: RoundedRectangle(cornerRadius: 4))
        .control(row.id, texts: [row.when, row.title] + (row.entries.isEmpty ? [] : [row.entries]),
                 actions: ControlActions(click: choose))
    }
}

/// Clear history… (ToolkitClearSheet): what clearing forgets and what stays; the action under toolkit-clear-history.
struct ToolkitClearSheetView: View {
    let sheet: ToolkitClearSheet
    let texts: Texts

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            HelpText(id: "toolkit-clear-help", text: texts.toolkitClearHelp)
            if let error = sheet.error { HelpText(id: "toolkit-clear-error", text: error, color: .orange) }
            Spacer()
        }
        .control("toolkit-clear")
    }
}
