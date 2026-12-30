import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

struct LanguagePage: View {
    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.languageMenu, isMatch: model.isHit(SettingsKey.language))
            HStack {
                Text(model.texts.languageField)
                ChoiceSelect(id: "settings-language",
                             options: [Language.en, .ru].map { (wireName($0.rawValue), Texts.for($0).languageName) },
                             selected: wireName(model.shownLanguage.rawValue)) { value in
                    if let language = Language(rawValue: value.lowercased()) { model.chooseLanguage(language) }
                }
            }
        }
    }
}

struct TilesPage: View {
    /// The view select's "By their number": no view of the three is fixed.
    private static let auto = "auto"
    private static let modes: [TileMode] = [.row, .twoRows, .list]

    let model: SettingsModel

    private var views: [(value: String, text: String)] {
        [(Self.auto, model.texts.viewAuto)] + Self.modes.map { (wireName($0.rawValue), model.texts.viewName($0)) }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.tileViewTitle, isMatch: model.isHit(SettingsKey.tileView))
            ChoiceSelect(id: "tiles-view", options: views, selected: model.shownView.map { wireName($0.rawValue) } ?? Self.auto) { value in
                model.chooseView(Self.modes.first { wireName($0.rawValue) == value })
            }
            .help("\(model.texts.viewAuto): \(model.texts.viewAutoDetail)")
            PageHeading(text: model.texts.tilesTitle, isMatch: model.isHit(SettingsKey.tiles))
            HelpText(id: "tiles-help", text: model.texts.tilesHelp)
            // Over the table: under it, as it grows, the selected row's colours left the window.
            Button(model.texts.showAllTiles) { model.showAllTiles() }
                .disabled(!model.canShowAllTiles)
                .control("tiles-show-all", text: model.texts.showAllTiles, enabled: model.canShowAllTiles, actions: ControlActions(click: { model.showAllTiles() }))
            if !model.tileBackgroundLabel.isEmpty {
                HStack(spacing: 6) {
                    Text(model.tileBackgroundLabel)
                    ForEach(TileColor.allCases, id: \.self) { color in
                        Button { model.chooseTileColor(color) } label: {
                            Circle().fill(CardStyle.tint(color) ?? Color.clear)
                                .overlay(Circle().stroke(color == model.selectedTileColor ? Color.accentColor : .secondary,
                                                         lineWidth: color == model.selectedTileColor ? 2 : 1))
                                .frame(width: 20, height: 20)
                        }
                        .buttonStyle(.plain)
                        .help(model.texts.tileColorName(color))
                        .control("tile-color:\(wireName(color.rawValue))",
                                 state: ["isChecked": .bool(color == model.selectedTileColor)],
                                 actions: ControlActions(click: { model.chooseTileColor(color) }))
                    }
                }
            }
            VStack(spacing: 0) {
                ForEach(model.tileRows) { row in
                    HStack {
                        CheckChoice(id: "shown", text: "", isChecked: row.isShown) { model.toggleTile(row.id) }
                        AgentMarkView(agent: row.agent, size: 14)
                        Text(row.name).fontWeight(row.isSelected ? .semibold : .regular)
                        Text(row.agent.displayName).foregroundStyle(.secondary)
                        Spacer()
                        if let tint = CardStyle.tint(row.color) { Circle().fill(tint).frame(width: 12, height: 12) }
                    }
                    .padding(.vertical, 3).padding(.horizontal, 6)
                    .background(row.isSelected ? Color.accentColor.opacity(0.15) : .clear)
                    .contentShape(Rectangle())
                    .onTapGesture { model.selectTileRow(row.id) }
                    .control("tile-row:\(row.id)", text: row.name,
                             model: ["Id": .string(row.id), "Name": .string(row.name), "IsShown": .bool(row.isShown),
                                     "Color": .string(wireName(row.color.rawValue)), "IsSelected": .bool(row.isSelected)],
                             actions: ControlActions(click: { model.selectTileRow(row.id) }))
                }
            }
            .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
        }
    }
}

struct SystemPage: View {
    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.dataFolder, isMatch: model.isHit(SettingsKey.dataFolder))
            HelpText(id: "data-folder-help", text: model.texts.dataFolderHelp)
            HStack {
                Text(model.dataFolder).textSelection(.enabled).lineLimit(1).truncationMode(.middle)
                    .control("data-folder", text: model.dataFolder)
                Button(model.texts.openButton) { model.openDataFolder() }
                    .control("data-folder-open", text: model.texts.openButton, actions: ControlActions(click: { model.openDataFolder() }))
            }
        }
    }
}

struct FoldersPage: View {
    private static let checkColumn: CGFloat = 76
    private static let usedColumn: CGFloat = 120

    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.defaultFolderMenu, isMatch: model.isHit(SettingsKey.defaultFolder))
            RadioChoice(id: "folders-last", text: model.texts.lastUsedFolder, detail: model.lastFolderText,
                        isChecked: !model.folderPinned) { model.useLastFolder() }
            RadioChoice(id: "folders-pinned", text: model.texts.alwaysFolder, detail: model.pinnedFolderText,
                        isChecked: model.folderPinned) { model.pinFolder() }
            Button(model.texts.chooseFolder) { model.chooseFolder() }
                .control("folders-choose", text: model.texts.chooseFolder, actions: ControlActions(click: { model.chooseFolder() }))
            launchFolders
        }
    }

    /// The folders "New agent in" knows: shown there or not (the default one always), searched, sorted by a header.
    private var launchFolders: some View {
        let texts = model.texts
        let rows = model.launchFolderRows
        return VStack(alignment: .leading, spacing: 6) {
            PageHeading(text: texts.launchFoldersTitle, isMatch: model.isHit(SettingsKey.defaultFolder))
                .padding(.top, 8)
            VStack(spacing: 0) {
                FillField(id: "folders-search", placeholder: texts.searchFolders,
                          text: Binding(get: { model.launchFolderFilter }, set: { model.launchFolderFilter = $0 }))
                    .padding(6)
                Divider()
                if !rows.isEmpty {
                    HStack(spacing: 0) {
                        Spacer().frame(width: Self.checkColumn)
                        Button(model.folderColumnText) { model.sortLaunchFoldersByFolder() }
                            .buttonStyle(.plain)
                            .frame(maxWidth: .infinity, alignment: .leading)
                            .control("folders-sort-folder", text: model.folderColumnText,
                                     actions: ControlActions(click: { model.sortLaunchFoldersByFolder() }))
                        Button(model.useColumnText) { model.sortLaunchFoldersByUse() }
                            .buttonStyle(.plain)
                            .frame(width: Self.usedColumn, alignment: .leading)
                            .control("folders-sort-used", text: model.useColumnText,
                                     actions: ControlActions(click: { model.sortLaunchFoldersByUse() }))
                    }
                    .font(.caption).foregroundStyle(.secondary).lineLimit(1).padding(6)
                    Divider()
                }
                if model.hasNoLaunchFolderMatch {
                    Text(texts.noFolderMatches).foregroundStyle(.secondary).padding(8).frame(maxWidth: .infinity)
                }
                ForEach(rows) { row in
                    HStack(spacing: 0) {
                        CheckChoice(id: "shown", text: "", isChecked: row.isShown, enabled: row.canHide) {
                            model.toggleLaunchFolder(row.folder)
                        }
                        .frame(width: Self.checkColumn)
                        Text(row.folder).lineLimit(1).truncationMode(.middle)
                            .fontWeight(row.isDefault ? .semibold : .regular)
                            .foregroundStyle(row.isShown ? Color.primary : Color.secondary)
                            .frame(maxWidth: .infinity, alignment: .leading)
                        Text(row.lastUsedText).font(.caption).foregroundStyle(.secondary)
                            .frame(width: Self.usedColumn, alignment: .leading)
                    }
                    .padding(.horizontal, 6).padding(.vertical, 3)
                    .help(row.folder)
                    .control("launch-folder:\(row.folder)", text: row.folder,
                             model: ["Folder": .string(row.folder), "IsShown": .bool(row.isShown),
                                     "IsDefault": .bool(row.isDefault)])
                }
            }
            .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
            HelpText(id: "launch-folders-help", text: texts.launchFoldersHelp)
        }
    }
}

struct HistoryFoldersPage: View {
    private static let checkColumn: CGFloat = 76

    let model: SettingsModel

    var body: some View {
        VStack(alignment: .leading, spacing: 10) {
            PageHeading(text: model.texts.historyFoldersTitle, isMatch: model.isHit(SettingsKey.historyFolders))
            HelpText(id: "history-folders-help", text: model.texts.historyFoldersHelp)
            folderTable
            Button(model.texts.addHistoryFolder) { model.addHistoryFolder() }
                .control("history-folder-add", text: model.texts.addHistoryFolder, actions: ControlActions(click: { model.addHistoryFolder() }))
        }
    }

    /// The folders as a table like the other pages': Pinned | Shown | Folder ("Nothing to show" without any); a hidden
    /// folder in the secondary colour, its full path as the tooltip.
    private var folderTable: some View {
        let texts = model.texts
        let rows = model.historyRows
        return VStack(spacing: 0) {
            HStack(spacing: 0) {
                Text(texts.columnPinned).frame(width: Self.checkColumn)
                Text(texts.columnShown).frame(width: Self.checkColumn)
                Text(texts.columnFolder).frame(maxWidth: .infinity, alignment: .leading)
            }
            .font(.caption).foregroundStyle(.secondary).lineLimit(1).padding(6)
            Divider()
            if rows.isEmpty {
                Text(texts.nothingToShow).foregroundStyle(.secondary).padding(8).frame(maxWidth: .infinity)
            }
            ForEach(rows) { row in
                HStack(spacing: 0) {
                    CheckChoice(id: "pinned", text: "", isChecked: row.isPinned) { model.toggleFolderPin(row.folder) }
                        .frame(width: Self.checkColumn)
                    CheckChoice(id: "shown", text: "", isChecked: row.isShown) { model.toggleFolderShown(row.folder) }
                        .frame(width: Self.checkColumn)
                    Text(row.folder).lineLimit(1).truncationMode(.middle)
                        .foregroundStyle(row.isShown ? Color.primary : Color.secondary)
                        .frame(maxWidth: .infinity, alignment: .leading)
                }
                .padding(.horizontal, 6).padding(.vertical, 3)
                .help(row.folder)
                .control("history-folder:\(row.folder)", text: row.folder,
                         model: ["Folder": .string(row.folder), "IsPinned": .bool(row.isPinned), "IsShown": .bool(row.isShown)])
            }
        }
        .overlay(RoundedRectangle(cornerRadius: 4).stroke(Color.secondary.opacity(0.3)))
    }
}
