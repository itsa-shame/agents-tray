import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The session history: the query, the folders' tabs (pinned first; a right click pins, hides, opens the history's
/// settings), the selected tab's sessions (a click resumes one, the pin keeps it in the card's Recent), the pager.
struct HistoryView: View {
    var instance = "history"
    @Bindable var model: HistoryModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.gap) {
            TextField(model.texts.searchPlaceholder, text: $model.query)
                .textFieldStyle(.roundedBorder)
                .control("history-search", text: model.query, actions: ControlActions(fill: { model.query = $0 }))
            if !model.tabs.isEmpty {
                ScrollView(.horizontal, showsIndicators: false) {
                    HStack(spacing: CardStyle.small) {
                        ForEach(model.tabs) { tab in HistoryTab(tab: tab, model: model) }
                    }
                }
            }
            Divider()
            content
            if !model.pages.isEmpty || !model.rangeText.isEmpty { footer }
        }
        .padding(CardStyle.edge)
        .frame(minWidth: 560, minHeight: 420)
        .controlWindow("history", instance: instance)
    }

    @ViewBuilder private var content: some View {
        if model.isLoading {
            ProgressView(model.texts.searchLoading).frame(maxWidth: .infinity, maxHeight: .infinity)
                .control("history-loading", text: model.texts.searchLoading)
        } else if let error = model.error {
            Text(error).foregroundStyle(.red).frame(maxWidth: .infinity, maxHeight: .infinity)
        } else if model.hasNoResults {
            Text(model.texts.searchNoMatches).foregroundStyle(.secondary).frame(maxWidth: .infinity, maxHeight: .infinity)
        } else {
            ScrollView {
                LazyVStack(alignment: .leading, spacing: 2) {
                    ForEach(model.results) { row in
                        RecentLine(row: row, texts: model.texts, inHistory: true,
                                   resume: { model.resume(row) }, togglePin: { model.togglePinned(row) })
                    }
                }
                .control("history-results")
            }
        }
    }

    private var footer: some View {
        HStack(spacing: CardStyle.small) {
            Text(model.rangeText).font(CardStyle.caption).foregroundStyle(.secondary)
            Spacer()
            ForEach(Array(model.pages.enumerated()), id: \.offset) { _, page in
                if let page {
                    Button(String(page + 1)) { model.goToPage(page) }
                        .buttonStyle(.borderless)
                        .fontWeight(page == model.page ? .bold : .regular)
                        .control("history-page:\(page + 1)", state: ["isChecked": .bool(page == model.page)],
                                 actions: ControlActions(click: { model.goToPage(page) }))
                } else {
                    Text("…").foregroundStyle(.secondary)
                }
            }
        }
    }
}

/// A folder's tab: its label and how many sessions match; a right click on a folder's tab opens its menu.
struct HistoryTab: View {
    let tab: SearchTab
    let model: HistoryModel

    var body: some View {
        let label = "\(tab.label) \(tab.count)"
        Button {
            model.selectTab(tab.folder)
        } label: {
            HStack(spacing: 3) {
                if tab.isPinned { Image(systemName: "pin.fill").font(.system(size: 8)) }
                Text(tab.label)
                Text(String(tab.count)).foregroundStyle(.secondary)
            }
            .padding(.horizontal, 8)
            .padding(.vertical, 3)
            .background(Capsule().fill(tab.isSelected ? Color.accentColor.opacity(0.25) : Color.primary.opacity(0.06)))
        }
        .buttonStyle(.plain)
        .contextMenu {
            if let folder = tab.folder {
                MenuEntriesView(entries: model.tabMenu(folder))
            }
        }
        .control("history-tab:\(tab.folder ?? "all")", text: label,
                 state: ["isChecked": .bool(tab.isSelected)],
                 model: ["Folder": .of(tab.folder), "Label": .string(tab.label), "Count": .of(tab.count),
                         "IsSelected": .bool(tab.isSelected), "IsPinned": .bool(tab.isPinned)],
                 actions: ControlActions(click: { model.selectTab(tab.folder) },
                                         secondaryClick: { if let folder = tab.folder { model.showTabMenu(folder) } }))
    }
}
