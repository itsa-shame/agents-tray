import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The settings window, like an IDE's: on the left the search and the tree of pages, on the right the breadcrumbs and
/// the page, under it OK, Cancel and Apply. A page's form opens in a sheet of the window (SettingsSheetPresenter).
struct SettingsView: View {
    private static let pagePadding: CGFloat = 16

    var instance = "settings"
    @Bindable var model: SettingsModel

    var body: some View {
        VStack(spacing: 0) {
            HStack(spacing: 0) {
                sidebar.frame(width: 220)
                Divider()
                // The padding sits inside the scroll view, so its scroller runs along the window's edge, not over the
                // page's tables and buttons.
                VStack(alignment: .leading, spacing: 10) {
                    crumbs.padding(.horizontal, Self.pagePadding)
                    ScrollView {
                        page.frame(maxWidth: .infinity, alignment: .leading)
                            .padding(.horizontal, Self.pagePadding).padding(.bottom, 12)
                    }
                }
                .padding(.vertical, Self.pagePadding)
            }
            Divider()
            footer
        }
        .controlWindow("settings", instance: instance)
    }

    private var sidebar: some View {
        VStack(alignment: .leading, spacing: 6) {
            FillField(id: "settings-search", placeholder: model.texts.settingsSearch, text: $model.query)
            if !model.hasResults {
                Text(model.texts.settingsNothingFound).foregroundStyle(.secondary).padding(.top, 8)
            }
            ScrollView {
                VStack(alignment: .leading, spacing: 1) {
                    ForEach(model.nav) { item in NavRow(item: item) { model.select(item.page) } }
                }
            }
        }
        .padding(10)
    }

    private var crumbs: some View {
        HStack(spacing: 4) {
            if let section = model.sectionCrumb {
                let title = SettingsTree.title(model.texts, section)
                Button(title) { model.select(section) }.buttonStyle(.link)
                    .control("settings-crumb-section", text: title, actions: ControlActions(click: { model.select(section) }))
                Image(systemName: "chevron.right").font(.caption).foregroundStyle(.secondary)
            }
            if let page = model.pageCrumb {
                let title = SettingsTree.title(model.texts, page)
                Text(title).font(.headline).control("settings-crumb-page", text: title)
            }
        }
    }

    @ViewBuilder private var page: some View {
        if model.hasResults {
            switch model.selectedPage {
            case .language: LanguagePage(model: model)
            case .tiles: TilesPage(model: model)
            case .system: SystemPage(model: model)
            case .subscriptions: SubscriptionsPage(model: model)
            case .versions: VersionsPageView(model: model)
            case .configurations: ConfigurationsPage(model: model)
            case .machines: MachinesPageView(model: model.machinesPage)
            case .folderSync: FolderSyncPageView(model: model.folderSync)
            case .mutagen: MutagenPageView(model: model.mutagen)
            case .memory: MemoryPageView(model: model.memory)
            case .toolkit: ToolkitPageView(model: model.toolkit)
            case .mcp: McpPage(model: model)
            case .telemetry: TelemetryPage(model: model)
            case .method: MethodPage(model: model)
            case .folders: FoldersPage(model: model)
            case .history: HistoryFoldersPage(model: model)
            default: GroupPage(model: model)
            }
        }
    }

    private var footer: some View {
        HStack {
            Spacer()
            Button(model.texts.cancel) { model.cancel() }
                .keyboardShortcut(.cancelAction)
                .control("settings-cancel", text: model.texts.cancel, actions: ControlActions(click: { model.cancel() }))
            Button(model.texts.applyButton) { model.applyChanges() }
                .disabled(!model.canApply)
                .control("settings-apply", text: model.texts.applyButton, enabled: model.canApply, actions: ControlActions(click: { model.applyChanges() }))
            Button(model.texts.okButton) { model.ok() }
                .keyboardShortcut(.defaultAction)
                .disabled(!model.canSave)
                .control("settings-ok", text: model.texts.okButton, enabled: model.canSave, actions: ControlActions(click: { model.ok() }))
        }
        .padding(12)
    }
}

/// A page of the tree: its title, indented under its section; the selected one with the accent bar.
private struct NavRow: View {
    let item: SettingsNavItem
    let select: @MainActor () -> Void

    var body: some View {
        Button(action: select) {
            HStack(spacing: 6) {
                Capsule().fill(item.isSelected ? Color.accentColor : .clear).frame(width: 3, height: 16)
                Text(item.title).fontWeight(item.isSelected || item.isGroup ? .semibold : .regular)
                // Something there waits for a choice (the shared toolkit's conflicts).
                if item.hasMark { Circle().fill(Color.orange).frame(width: 6, height: 6) }
                Spacer()
            }
            .padding(.leading, CGFloat(item.depth) * 14)
            .padding(.vertical, 3)
            .background(item.isSelected ? Color.accentColor.opacity(0.15) : .clear, in: RoundedRectangle(cornerRadius: 4))
            .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .control("settings-nav:\(item.page.rawValue)", text: item.title,
                 model: ["Title": .string(item.title), "Depth": .of(item.depth), "IsSelected": .bool(item.isSelected),
                         "IsGroup": .bool(item.isGroup), "HasMark": .bool(item.hasMark)],
                 actions: ControlActions(click: select))
    }
}

/// A section's page: links to the pages under it.
private struct GroupPage: View {
    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 8) {
            PageHeading(text: SettingsTree.title(model.texts, model.selectedPage))
            ForEach(model.children(of: model.selectedPage), id: \.self) { page in
                let title = SettingsTree.title(model.texts, page)
                Button(title) { model.select(page) }.buttonStyle(.link)
                    .control("settings-link:\(page.rawValue)", text: title, actions: ControlActions(click: { model.select(page) }))
            }
        }
    }
}
