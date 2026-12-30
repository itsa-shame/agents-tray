import AgentsToolkitProtocol
import Foundation

/// The menus of the tray icon and the card, as data (C#'s TrayMenus): the tray menu, "New agent in…" and "Default
/// folder", "+", the view button, a tile's menu and its configurations, a history tab's menu.
@MainActor
public enum CardMenus {
    /// The tray icon's menu: new agent (one entry per installed agent when there are several), new agent in a folder,
    /// add subscription (an agent each), settings, language, data folder, exit.
    public static func tray(_ config: AppConfig, texts: Texts, installed: [AgentKind], recentFolders: [String],
                            actions: any CardActions) -> [MenuEntry]
    {
        [
            newAgent(config, texts: texts, installed: installed, actions: actions),
            .submenu(texts.newAgentIn, folders(config, texts: texts, recentFolders: recentFolders,
                                               start: { actions.newAgent(folder: $0, agent: launchAgent(config, installed)) },
                                               choose: { actions.chooseFolderAndStart(nil) }, actions: actions)),
            .separator,
            .submenu(texts.addSubscription, addSubscription(actions: actions)),
            .command(texts.settingsMenu, id: "settings") { actions.openSettings(nil) },
            .submenu(texts.languageMenu, [Language.en, .ru].map { language in
                .command(Texts.for(language).languageName, isChecked: texts.language == language) {
                    actions.setLanguage(language)
                }
            }),
            .command(texts.openDataFolder) { actions.openDataFolder() },
            .separator,
            .command(texts.exit, id: "exit") { actions.exit() }
        ]
    }

    /// "New agent in…": the default folder (bold), the last and the other recent folders, "Choose folder…", and
    /// "Default folder" to pin one; then the tile's configurations when given.
    public static func folders(_ config: AppConfig, texts: Texts, recentFolders: [String],
                               start: @escaping @MainActor (String) -> Void, choose: @escaping @MainActor () -> Void,
                               actions: any CardActions, configurations: [MenuEntry]? = nil,
                               launchMethods: [MenuEntry]? = nil) -> [MenuEntry]
    {
        var entries: [MenuEntry] = FolderChoices.startIn(config, recentFolders: recentFolders).enumerated().map { index, folder in
            .command(folder, isDefault: index == 0) { start(folder) }
        }
        entries += [.separator, .command(texts.chooseFolder, id: "choose-folder", run: choose), .separator,
                    .submenu(texts.defaultFolderMenu, defaultFolder(config, texts: texts, recentFolders: recentFolders,
                                                                    actions: actions))]
        if let configurations { entries += [.separator, .submenu(texts.configurationMenu, configurations)] }
        if let launchMethods { entries.append(.submenu(texts.launchMethodMenu, launchMethods)) }
        return entries
    }

    /// A tile's "Launch in": the default method (named), then every app found (the tile's own choice checked), then
    /// "Edit launch methods…". An IDE that lacks the plugin says so and opens the Method page on the tile's
    /// subscription, where the plugin is installed.
    public static func tileLaunch(_ apps: LaunchAppsSnapshot, methods: LaunchMethods, agent: AgentKind,
                                  machineId: String? = nil, accountId: String, texts: Texts,
                                  actions: any CardActions) -> [MenuEntry]
    {
        let choice = methods.choiceOf(agent, SubscriptionKeys.of(machineId, accountId))
        let edit: @MainActor () -> Void = {
            actions.openMethods(agent: agent, accountId: SubscriptionKeys.of(machineId, accountId))
        }
        var entries: [MenuEntry] = [
            .command(texts.methodDefault(texts.appName(apps, apps.resolve(methods.defaultId))), id: "launch-default",
                     isChecked: choice == nil) {
                actions.setTileLaunch(machineId: machineId, agent: agent, accountId: accountId, appId: nil)
            },
            .separator
        ]
        entries += apps.apps.map { app in
            .command(MethodsPage.optionText(app, texts), id: "launch:\(app.id)", isChecked: choice == app.id) {
                if app.lacksPlugin {
                    edit()
                } else {
                    actions.setTileLaunch(machineId: machineId, agent: agent, accountId: accountId, appId: app.id)
                }
            }
        }
        entries += [.separator, .command(texts.editLaunchMethods, id: "edit-launch-methods", run: edit)]
        return entries
    }

    /// A tile's "Configuration": the agent's default, none, or one of its configurations (the tile's choice checked),
    /// then "Edit configurations…". `configs` are the tile's machine's (a server's own for a server's subscription).
    public static func tileConfig(_ configs: AgentLaunchConfigs, agent: AgentKind, machineId: String? = nil,
                                  accountId: String, texts: Texts, actions: any CardActions) -> [MenuEntry]
    {
        let choice = configs.choiceOf(accountId)
        let defaultText = configs.defaultConfig.map { Texts.format(texts.agentDefaultChoice, $0.name) } ?? texts.agentDefaultNone
        var entries: [MenuEntry] = [
            .command(defaultText, isChecked: choice == nil) {
                actions.setTileConfig(machineId: machineId, agent: agent, accountId: accountId, choice: nil)
            },
            .command(texts.noConfiguration, isChecked: choice == AgentLaunchConfigs.noneChoice) {
                actions.setTileConfig(machineId: machineId, agent: agent, accountId: accountId,
                                      choice: AgentLaunchConfigs.noneChoice)
            }
        ]
        if !configs.items.isEmpty { entries.append(.separator) }
        entries += configs.items.map { item in
            .command(item.name, isChecked: choice == item.id) {
                actions.setTileConfig(machineId: machineId, agent: agent, accountId: accountId, choice: item.id)
            }
        }
        entries += [.separator, .command(texts.editConfigurations) { actions.openSettings(.configurations) }]
        return entries
    }

    /// The card's "+" and the tray menu's "Add subscription": which agent the subscription is for, every agent whether
    /// installed or not. Each opens the Add subscription window for it, which asks for the machine and installs the agent
    /// where it is missing.
    public static func addSubscription(actions: any CardActions) -> [MenuEntry] {
        AgentKind.ordered.map { agent in
            .command(agent.displayName + "…", id: agent.rawValue) { actions.openAddSubscription(agent) }
        }
    }

    /// The view button: tiles, icons or a list (the current one checked), "Show hidden tiles (n)", the tiles page.
    public static func views(current: TileMode, hidden: Int, texts: Texts, choose: @escaping @MainActor (TileMode) -> Void,
                             actions: any CardActions) -> [MenuEntry]
    {
        var entries: [MenuEntry] = [TileMode.row, .twoRows, .list].map { view in
            .command(texts.viewName(view), id: view.rawValue, isChecked: view == current) { choose(view) }
        }
        entries.append(.separator)
        if hidden > 0 {
            entries.append(.command(Texts.format(texts.showHiddenTiles, hidden), id: "show-hidden") { actions.showAllTiles() })
        }
        entries.append(.command(texts.tileSettingsMenu, id: "tile-settings") { actions.openSettings(.tiles) })
        return entries
    }

    /// A right click on a tile: its configuration, its launch method, "Open browser" (only when its subscription has a
    /// browser profile: `openBrowser`), hide it, its background (the current one checked), the tiles page.
    public static func tile(_ row: AccountRow, look: TileLook, configs: AgentLaunchConfigs, texts: Texts,
                            actions: any CardActions, launchMethods: [MenuEntry]? = nil,
                            openBrowser: (@MainActor () -> Void)? = nil) -> [MenuEntry]
    {
        [
            .submenu(texts.configurationMenu, tileConfig(configs, agent: row.agent, machineId: row.machineId,
                                                         accountId: row.id, texts: texts, actions: actions))
        ] + (launchMethods.map { [MenuEntry.submenu(texts.launchMethodMenu, $0)] } ?? [])
            + (openBrowser.map { [MenuEntry.command(texts.openBrowser, id: "open-browser", run: $0)] } ?? []) + [
            .separator,
            .command(texts.hideTile, id: "hide-tile") {
                actions.setTileLook(row, TileLook(hidden: true, color: look.color))
            },
            .submenu(texts.tileBackgroundMenu, TileColor.allCases.map { color in
                .command(texts.tileColorName(color), id: "color:\(color.rawValue)", isChecked: look.color == color) {
                    actions.setTileLook(row, TileLook(hidden: look.hidden, color: color))
                }
            }),
            .separator,
            .command(texts.tileSettingsMenu) { actions.openSettings(.tiles) }
        ]
    }

    /// A right click on a folder's tab in the history: pin or unpin it, hide it, the history page of the settings.
    public static func historyTab(_ folder: String, folders: HistoryFolders, texts: Texts, actions: any CardActions)
        -> [MenuEntry]
    {
        let pinned = folders.isPinned(folder)
        return [
            .command(pinned ? texts.unpinTab : texts.pinTab, id: "pin-tab") {
                actions.setHistoryFolders(pinned ? folders.unpin(folder) : folders.pin(folder))
            },
            .command(texts.hideFolder, id: "hide-folder") { actions.setHistoryFolders(folders.hide(folder)) },
            .separator,
            .command(texts.historySettingsMenu) { actions.openSettings(.history) }
        ]
    }

    /// "Default folder": "Last used" (checked while nothing is pinned), the folders to pin, "Choose folder…".
    private static func defaultFolder(_ config: AppConfig, texts: Texts, recentFolders: [String],
                                      actions: any CardActions) -> [MenuEntry]
    {
        let pinned = config.pinnedFolder
        let folders = FolderChoices.toPin(config, recentFolders: recentFolders)
        var entries: [MenuEntry] = [.command(texts.lastUsedFolder, isChecked: pinned == nil) { actions.pinFolder(nil) },
                                    .separator]
        entries += folders.map { folder in
            .command(folder, isChecked: FolderChoices.same(folder, pinned)) { actions.pinFolder(folder) }
        }
        if !folders.isEmpty { entries.append(.separator) }
        entries.append(.command(texts.chooseFolder) { actions.choosePinnedFolder() })
        return entries
    }

    /// The installed agents: one is a plain command, several a submenu with the default one in bold; none, disabled.
    private static func newAgent(_ config: AppConfig, texts: Texts, installed: [AgentKind], actions: any CardActions)
        -> MenuEntry
    {
        if installed.count <= 1 {
            guard let agent = installed.first else { return .command(texts.newAgent, isEnabled: false) {} }
            return .command(texts.newAgent, id: "new-agent", isDefault: true) { actions.newAgent(folder: nil, agent: agent) }
        }
        let defaultAgent = launchAgent(config, installed)
        return .submenu(texts.newAgent, installed.map { agent in
            .command(agent.displayName, id: agent.rawValue, isDefault: agent == defaultAgent) {
                actions.newAgent(folder: nil, agent: agent)
            }
        })
    }

    private static func launchAgent(_ config: AppConfig, _ installed: [AgentKind]) -> AgentKind {
        AgentKind.launchDefault(config.defaultAgent, installed: installed)
    }
}

/// The folders the menus offer (C#'s FolderChoices).
public enum FolderChoices {
    /// Start in one of these: the default folder, the last one, the recent ones, the hidden ones left out (the default
    /// folder never is).
    public static func startIn(_ config: AppConfig, recentFolders: [String]) -> [String] {
        visible(distinct([config.defaultFolder, config.lastFolder] + recentFolders), config, kept: config.defaultFolder)
    }

    /// Pin one of these: the pinned folder, the last folder and the recent ones, the hidden ones left out (the pinned
    /// folder never is).
    public static func toPin(_ config: AppConfig, recentFolders: [String]) -> [String] {
        visible(distinct([config.pinnedFolder, config.lastFolder] + recentFolders), config, kept: config.pinnedFolder)
    }

    /// Every folder "New agent in" knows, the hidden ones too (Settings › Launch › Folders): the default folder first,
    /// the last and the recent ones, then the hidden ones not among them.
    public static func known(_ config: AppConfig, recentFolders: [String]) -> [String] {
        distinct([config.defaultFolder, config.lastFolder] + recentFolders + config.hiddenFolders)
    }

    private static func visible(_ folders: [String], _ config: AppConfig, kept: String?) -> [String] {
        folders.filter { same($0, kept) || !HiddenFolders.contains(config.hiddenFolders, $0) }
    }

    public static func same(_ first: String?, _ second: String?) -> Bool {
        guard let first, let second else { return false }
        return first.caseInsensitiveCompare(second) == .orderedSame
    }

    private static func distinct(_ folders: [String?]) -> [String] {
        var seen = Set<String>()
        return folders.compactMap { $0 }.filter { seen.insert($0.lowercased()).inserted }
    }
}

extension Texts {
    public func tileColorName(_ color: TileColor) -> String {
        switch color {
        case .red: tileColorRed
        case .orange: tileColorOrange
        case .yellow: tileColorYellow
        case .green: tileColorGreen
        case .teal: tileColorTeal
        case .blue: tileColorBlue
        case .purple: tileColorPurple
        case .pink: tileColorPink
        case .gray: tileColorGray
        default: tileColorNone
        }
    }
}
