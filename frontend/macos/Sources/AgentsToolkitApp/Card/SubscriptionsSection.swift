import AgentsToolkitPresentation
import AgentsToolkitProtocol
import SwiftUI

/// The subscriptions: a row of tiles (pages of four), two rows of icons, or a searchable list; the selected tile's
/// details under them. The header carries the view menu and "+".
struct SubscriptionsSection: View {
    @Bindable var model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.gap) {
            SectionHeader(title: model.texts.subscriptions) {
                DataMenuButton(id: "card-view-menu", menu: model.viewMenu, present: model.present,
                               help: model.texts.subscriptionViewMenu) {
                    Image(systemName: icon(model.tileMode))
                }
                .menuStyle(.borderlessButton)
                DataMenuButton(id: "card-add-subscription", menu: model.addMenu, present: model.present,
                               help: model.texts.addSubscription) {
                    Image(systemName: "plus")
                }
                .menuStyle(.borderlessButton)
            }
            if model.allTilesHidden {
                Text(model.texts.allTilesHidden).font(CardStyle.caption).foregroundStyle(.secondary)
            } else if model.tileMode == .list {
                TileList(model: model)
            } else {
                ForEach(Array(model.tileRows.enumerated()), id: \.offset) { _, row in
                    HStack(spacing: 0) {
                        ForEach(row) { tile in
                            TileView(tile: tile, model: model)
                            if tile.id != row.last?.id { Spacer(minLength: 0) }
                        }
                        if row.count == 1 { Spacer(minLength: 0) }
                    }
                }
                if model.pageCount > 1 { Pager(model: model) }
            }
            if let tile = model.selectedTile { TileDetails(row: tile, model: model) }
        }
        .padding(.horizontal, CardStyle.edge)
        .padding(.vertical, CardStyle.gap)
    }

    private func icon(_ mode: TileMode) -> String {
        switch mode {
        case .twoRows: "square.grid.3x2"
        case .list: "list.bullet"
        default: "square.grid.2x2"
        }
    }
}

/// What the engine reads of a tile (`tile:<id>`), named as the other clients bind it.
@MainActor
func tileModel(_ tile: TileItem) -> [String: ControlValue] {
    let row = tile.row
    return [
        "Row.Id": .string(row.id), "Row.Name": .string(row.name), "Row.Plan": .string(row.plan),
        "Row.PlanName": .string(row.planName), "Row.IsDefault": .bool(row.isDefault),
        "Row.LaunchName": .string(row.launchName), "Row.Tooltip": .string(row.tooltip),
        "Row.NoDataText": .of(row.noDataText), "IsSelected": .bool(tile.isSelected),
        "Row.MachineId": .of(row.machineId), "Row.MachineName": .string(row.machineName),
        "Row.IsAvailable": .bool(row.isAvailable), "Row.UnavailableText": .string(row.unavailableText),
        "Progress": tile.progress.map(ControlValue.of) ?? .null,
        "Opacity": .number(row.isAvailable ? 1 : CardStyle.unavailableOpacity),
        "RingsText": .string("\(row.fiveHourRing?.percentText ?? "—") · \(row.longRing?.percentText ?? "—")")
    ]
}

/// A subscription's tile: the agent's mark inside its limit rings, the name with the default's dot, the selection bar.
struct TileView: View {
    let tile: TileItem
    let model: CardModel

    var body: some View {
        let size: CGFloat = tile.isIcon ? 30 : CardStyle.rings
        VStack(spacing: 2) {
            // The default's dot sits top-left: the launch method's icon takes the tile's top-right corner.
            ZStack(alignment: .topLeading) {
                ZStack {
                    LimitRings(outer: tile.row.fiveHourRing, inner: tile.row.longRing, tint: CardStyle.tint(tile.tint),
                               size: size)
                    AgentMarkView(agent: tile.row.agent, size: tile.isIcon ? 14 : CardStyle.mark)
                }
                if tile.isIcon && tile.row.isDefault { Circle().fill(Color.accentColor).frame(width: 6, height: 6) }
            }
            if !tile.isIcon {
                HStack(spacing: 3) {
                    if tile.row.isDefault { Circle().fill(Color.accentColor).frame(width: 6, height: 6) }
                    if tile.row.hasConfig { Image(systemName: "slider.horizontal.3").font(.system(size: 8)) }
                    Text(tile.row.name).font(tile.isSelected ? CardStyle.strong : CardStyle.caption).lineLimit(1)
                }
            }
            Capsule().fill(tile.isSelected ? Color.accentColor : .clear).frame(width: 16, height: 3)
        }
        .frame(width: tile.isIcon ? 37 : CardStyle.tile)
        .overlay(alignment: .topTrailing) {
            if let app = tile.row.launchApp {
                AppIconView(app: app, size: tile.isIcon ? 10 : 12)
                    .control("tile-launch", text: app.name)
            }
        }
        // A server's mark in the corner opposite the launch method's icon (U14); a click opens Settings › Machines on it.
        .overlay(alignment: .topLeading) {
            if tile.row.isServer && !tile.isIcon, let machineId = tile.row.machineId {
                ServerMark(size: 12, help: tile.row.machineTip)
                    .onTapGesture { model.showMachine(machineId) }
                    .control("tile-machine", text: tile.row.machineName,
                             actions: ControlActions(click: { model.showMachine(machineId) }))
            }
        }
        // A launch waiting for its folder's first copy (U17): a thin bar along the tile's bottom.
        .overlay(alignment: .bottom) {
            if let progress = tile.progress {
                ProgressView(value: progress, total: 100).progressViewStyle(.linear).controlSize(.mini)
                    .frame(width: tile.isIcon ? 30 : CardStyle.rings)
                    .control("tile-progress", state: ["value": .of(progress)])
            }
        }
        .opacity(tile.row.isAvailable ? 1 : CardStyle.unavailableOpacity)
        .contentShape(Rectangle())
        .onTapGesture { model.select(tile.id) }
        .contextMenu { MenuEntriesView(entries: model.tileMenu(tile.id)) }
        .help(tile.row.tooltip)
        .control("tile:\(tile.id)", text: tile.row.name, state: ["tooltip": .string(tile.row.tooltip)],
                 model: tileModel(tile),
                 actions: ControlActions(click: { model.select(tile.id) },
                                         secondaryClick: { model.present(model.tileMenu(tile.id)) }))
    }
}

/// The dots of the tiles' pages between two arrows.
struct Pager: View {
    let model: CardModel

    var body: some View {
        HStack(spacing: CardStyle.small) {
            Spacer()
            Button { model.goToPage(model.tilePage - 1) } label: { Image(systemName: "chevron.left") }
                .disabled(model.tilePage == 0)
                .control("card-page-previous", enabled: model.tilePage > 0,
                         actions: ControlActions(click: { model.goToPage(model.tilePage - 1) }))
            ForEach(0..<model.pageCount, id: \.self) { page in
                Circle().fill(page == model.tilePage ? Color.accentColor : Color.secondary.opacity(0.4))
                    .frame(width: 6, height: 6)
                    .onTapGesture { model.goToPage(page) }
                    .control("card-page:\(page)", state: ["isChecked": .bool(page == model.tilePage)],
                             actions: ControlActions(click: { model.goToPage(page) }))
            }
            Button { model.goToPage(model.tilePage + 1) } label: { Image(systemName: "chevron.right") }
                .disabled(model.tilePage >= model.pageCount - 1)
                .control("card-page-next", enabled: model.tilePage < model.pageCount - 1,
                         actions: ControlActions(click: { model.goToPage(model.tilePage + 1) }))
            Spacer()
        }
        .buttonStyle(.borderless)
        .font(.system(size: 9))
    }
}

/// The list view: a search box over a line per subscription.
struct TileList: View {
    @Bindable var model: CardModel

    var body: some View {
        VStack(alignment: .leading, spacing: CardStyle.tiny) {
            TextField(model.texts.searchSubscriptions, text: $model.tileQuery).textFieldStyle(.roundedBorder)
                .control("card-tile-search", text: model.tileQuery, actions: ControlActions(fill: { model.tileQuery = $0 }))
            ScrollView {
                VStack(spacing: 2) {
                    ForEach(model.listTiles) { tile in
                        HStack(spacing: CardStyle.small) {
                            AgentMarkView(agent: tile.row.agent, size: 16)
                            Text(tile.row.name).font(tile.isSelected ? CardStyle.strong : CardStyle.body)
                            Text(tile.row.plan).font(CardStyle.caption).foregroundStyle(.secondary)
                            Spacer()
                            Text(tile.row.fiveHourRing?.percentText ?? "").font(CardStyle.caption)
                            if let app = tile.row.launchApp {
                                AppIconView(app: app, size: 12).control("tile-launch", text: app.name)
                            }
                        }
                        .contentShape(Rectangle())
                        .onTapGesture { model.select(tile.id) }
                        .contextMenu { MenuEntriesView(entries: model.tileMenu(tile.id)) }
                        .control("tile:\(tile.id)", text: tile.row.name,
                                 state: ["tooltip": .string(tile.row.tooltip)], model: tileModel(tile),
                                 actions: ControlActions(click: { model.select(tile.id) },
                                                         secondaryClick: { model.present(model.tileMenu(tile.id)) }))
                    }
                }
            }
            .frame(maxHeight: 160)
        }
    }
}

/// The selected tile's details: name, plan, configuration and default, then each window's label, percentage and reset.
struct TileDetails: View {
    let row: AccountRow
    let model: CardModel

    var body: some View {
        let texts = model.texts
        VStack(alignment: .leading, spacing: CardStyle.tiny) {
            HStack(spacing: CardStyle.small) {
                Text(row.name).font(CardStyle.title).lineLimit(1)
                Text(row.plan).font(CardStyle.caption).foregroundStyle(.secondary).lineLimit(1)
                Spacer()
                DataMenuButton(id: "details-config", menu: { model.configMenu(row.key) }, present: model.present,
                               help: row.configTip) {
                    Label(row.hasConfig ? row.configName : texts.noConfiguration, systemImage: "slider.horizontal.3")
                        .font(CardStyle.caption).lineLimit(1)
                }
                .menuStyle(.borderlessButton)
                if row.isDefault {
                    Text(texts.defaultBadge).font(CardStyle.caption).fontWeight(.semibold)
                        .foregroundStyle(Color.accentColor)
                }
            }
            if !row.unavailableText.isEmpty {
                Text(row.unavailableText).font(CardStyle.caption).foregroundStyle(.orange)
                    .fixedSize(horizontal: false, vertical: true)
                    .control("details-unavailable", text: row.unavailableText)
            }
            if let noData = row.noDataText {
                Text(noData).font(CardStyle.caption).foregroundStyle(.secondary)
            }
            ForEach(Array(row.limits.enumerated()), id: \.offset) { _, limit in
                if limit.showGroup, let group = limit.group {
                    Text(group).font(CardStyle.strong).padding(.top, 2)
                }
                HStack {
                    Text(limit.label).frame(width: 82, alignment: .leading)
                    Text(limit.percentText).frame(width: 51, alignment: .trailing)
                        .foregroundStyle(limit.level == .normal ? Color.primary : CardStyle.color(limit.level))
                    Spacer()
                    Text(limit.resetText).foregroundStyle(.secondary)
                }
                .font(CardStyle.caption)
            }
            if !row.updatedText.isEmpty {
                Text(row.updatedText).font(CardStyle.caption).foregroundStyle(.secondary)
            }
        }
        .control("details:\(row.key)", texts: detailTexts)
    }

    private var detailTexts: [String] {
        [row.name, row.plan, row.configName] + (row.noDataText.map { [$0] } ?? [])
            + row.limits.flatMap { [$0.label, $0.percentText, $0.resetText] } + [row.updatedText]
    }
}
