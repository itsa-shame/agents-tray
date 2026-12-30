import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The memory browser's window (docs/memory-browser/PLAN.md; the Windows client's MemoryBrowserView): on top the search
/// with Refresh and the filters with the order; below on the left the pages, each with when and by whom it was last
/// written; on the right the chosen page (OpenMemoryPageView).
struct MemoryBrowserView: View {
    /// The list beside a page's text at a readable width.
    static let size = NSSize(width: 1040, height: 700)
    private static let listWidth: CGFloat = 360

    var instance = "memory-browser"
    @Bindable var model: MemoryBrowserModel
    @FocusState private var searching: Bool

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            search
            choices
            HStack(alignment: .top, spacing: 12) {
                pages.frame(width: Self.listWidth)
                OpenMemoryPageView(model: model.open).frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
            }
        }
        .padding(CardStyle.edge)
        .frame(minWidth: 860, minHeight: 520)
        .controlWindow("memory-browser", instance: instance)
        .onAppear { searching = true }
    }

    private var search: some View {
        let refresh = asyncAction { await model.read() }
        return HStack(spacing: 8) {
            TextField(model.texts.memoryBrowserSearch, text: $model.query).textFieldStyle(.roundedBorder)
                .focused($searching)
                .control("memory-browser-search", text: model.query, actions: ControlActions(fill: { model.query = $0 }))
            Button(model.texts.memoryBrowserRefresh, action: refresh)
                .control("memory-browser-refresh", text: model.texts.memoryBrowserRefresh,
                         actions: ControlActions(click: refresh))
        }
    }

    private var choices: some View {
        HStack(spacing: 8) {
            ChoiceSelect(id: "memory-browser-project", options: model.projects, selected: model.filter.project,
                         choose: model.chooseProject, fitsOptions: false)
            ChoiceSelect(id: "memory-browser-kind", options: model.kinds, selected: model.filter.kind,
                         choose: model.chooseKind, fitsOptions: false)
            ChoiceSelect(id: "memory-browser-writer", options: model.writers, selected: model.filter.writer,
                         choose: model.chooseWriter, fitsOptions: false)
            ChoiceSelect(id: "memory-browser-sort", options: model.sorts, selected: model.sort.rawValue,
                         choose: model.chooseSort, fitsOptions: false)
            Button { model.turn() } label: { Image(systemName: model.isDescending ? "arrow.down" : "arrow.up") }
                .buttonStyle(.borderless)
                .help(model.directionTip)
                .control("memory-browser-direction", text: model.directionTip,
                         actions: ControlActions(click: { model.turn() }))
        }
    }

    private var pages: some View {
        VStack(alignment: .leading, spacing: 4) {
            ScrollView {
                LazyVStack(alignment: .leading, spacing: 2) {
                    ForEach(model.rows) { row in
                        MemoryPageRowView(row: row, isSelected: model.isSelected(row)) {
                            Task { await model.choose(row.page) }
                        }
                    }
                }
                .padding(4)
                .control("memory-browser-pages")
            }
            .frame(maxHeight: .infinity)
            .overlay(RoundedRectangle(cornerRadius: 6).stroke(Color.secondary.opacity(0.3)))
            .overlay(alignment: .topLeading) {
                if let empty = model.emptyText { HelpText(id: "memory-browser-empty", text: empty).padding(10) }
            }
            CheckChoice(id: "memory-browser-upkeep", text: model.texts.memoryBrowserUpkeep, isChecked: model.filter.upkeep,
                        toggle: model.toggleUpkeep)
            Text(model.countText).font(.caption).foregroundStyle(.tertiary)
                .control("memory-browser-count", text: model.countText)
            if let error = model.error { HelpText(id: "memory-browser-error", text: error, color: .orange) }
        }
    }
}

/// A page in the list; the chosen one filled.
private struct MemoryPageRowView: View {
    let row: MemoryPageRow
    let isSelected: Bool
    let choose: @MainActor () -> Void

    var body: some View {
        Button(action: choose) {
            VStack(alignment: .leading, spacing: 1) {
                Text(row.page.title).lineLimit(1).truncationMode(.tail)
                Text(row.place).font(.caption).foregroundStyle(.secondary).lineLimit(1)
                if let snippet = row.page.snippet {
                    Text(snippet).font(.caption).foregroundStyle(.secondary).lineLimit(2)
                }
                Text(row.written).font(.caption).foregroundStyle(.tertiary).lineLimit(1).truncationMode(.tail)
            }
            .frame(maxWidth: .infinity, alignment: .leading)
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .padding(.horizontal, 6).padding(.vertical, 4)
        .background(isSelected ? Color.accentColor.opacity(0.18) : Color.clear, in: RoundedRectangle(cornerRadius: 4))
        .control(row.id, texts: [row.page.title, row.place, row.written], actions: ControlActions(click: choose))
    }
}
