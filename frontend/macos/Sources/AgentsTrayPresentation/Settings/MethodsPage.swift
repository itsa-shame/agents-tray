import AgentsTrayProtocol
import Foundation

/// An app on the Method page: a radio row (the default method), its icon, name and where it is; an IDE also with its
/// plugin's state, "Install Plugin" while it lacks it (or has an older one), and what the last install said.
public struct MethodRow: Sendable, Hashable, Identifiable {
    public let app: LaunchApp
    public let name: String
    /// The app's path, its version and "system" for the system's terminal.
    public let detail: String
    public let isDefault: Bool
    /// The plugin's state ("" for a terminal).
    public let helperText: String
    public let showInstall: Bool
    public let installText: String
    public let isInstalling: Bool
    /// What the last install said: "restart WebStorm", or why it failed; "" otherwise.
    public let note: String

    public var id: String { app.id }
    public var canInstall: Bool { showInstall && !isInstalling }
}

/// A subscription and the launch method it starts in: the default (named) or one of the apps.
public struct SubscriptionMethodRow: Sendable, Hashable, Identifiable {
    /// The agent's code and the subscription's id (`claude:work`).
    public let key: String
    public let agent: AgentKind
    public let accountId: String
    public let name: String
    /// The select's options: a value (an app's code, or `MethodsPage.inheritOption`) and its text.
    public let options: [MethodOption]
    public let selected: String

    public var id: String { key }
}

public struct MethodOption: Sendable, Hashable, Identifiable {
    public let value: String
    public let text: String

    public var id: String { value }
}

/// What Settings › Launch › Method shows (the Windows client's MethodsPage): the apps found (the default one checked),
/// each subscription's choice, and which chosen IDE still lacks the tray's plugin (saving waits for it).
public enum MethodsPage {
    /// A subscription's choice that follows the default.
    public static let inheritOption = ""

    public static func rows(_ apps: LaunchAppsSnapshot, _ methods: LaunchMethods, _ t: Texts,
                            installing: Set<String>, notes: [String: String]) -> [MethodRow]
    {
        let chosen = apps.resolve(methods.defaultId)
        return apps.apps.map { app in
            var parts: [String] = []
            if app.id == apps.systemId { parts.append(t.methodSystemTag) }
            if let version = app.version, !version.isEmpty { parts.append(version) }
            parts.append(app.path)
            let showInstall = app.isIde && (app.helper == .missing || app.helper == .outdated)
            let installText = installing.contains(app.id)
                ? t.installingPlugin
                : app.helper == .outdated ? t.updatePlugin : t.installPlugin
            return MethodRow(app: app, name: t.appName(app), detail: parts.joined(separator: " · "),
                             isDefault: app.id == chosen, helperText: t.helperStateText(app.helper),
                             showInstall: showInstall, installText: installText,
                             isInstalling: installing.contains(app.id), note: notes[app.id] ?? "")
        }
    }

    /// Each subscription with a select: the default (named) or one of the apps; an IDE without the plugin says so. A
    /// choice of an app this machine lacks stays listed under its code, so the select shows it.
    public static func subscriptionRows(_ tiles: [AccountRow], _ apps: LaunchAppsSnapshot, _ methods: LaunchMethods,
                                        _ t: Texts) -> [SubscriptionMethodRow]
    {
        let defaultText = t.methodDefault(t.appName(apps, apps.resolve(methods.defaultId)))
        return tiles.map { tile in
            let choice = methods.choiceOf(tile.agent, tile.id)
            var options = [MethodOption(value: inheritOption, text: defaultText)]
            options += apps.apps.map { MethodOption(value: $0.id, text: optionText($0, t)) }
            if let choice, apps.find(choice) == nil { options.append(MethodOption(value: choice, text: choice)) }
            return SubscriptionMethodRow(key: keyOf(tile.agent, tile.id), agent: tile.agent, accountId: tile.id,
                                         name: "\(tile.agent.displayName) · \(tile.name)", options: options,
                                         selected: choice ?? inheritOption)
        }
    }

    /// The IDE a save would leave without the plugin: the default or a subscription's method that is an IDE whose plugin
    /// is missing; nil when nothing blocks (or the apps are not known yet).
    public static func blockedBy(_ apps: LaunchAppsSnapshot?, _ methods: LaunchMethods) -> LaunchApp? {
        guard let apps else { return nil }
        var seen = Set<String>()
        let ids = ([methods.defaultId] + methods.subscriptions.map { Optional($0.appId) }).compactMap { $0 }
        return ids.filter { seen.insert($0).inserted }.compactMap(apps.find).first { $0.lacksPlugin }
    }

    /// A subscription's key: the agent's code and its id.
    public static func keyOf(_ agent: AgentKind, _ accountId: String) -> String {
        "\(agent.rawValue):\(accountId)"
    }

    /// An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin.
    public static func optionText(_ app: LaunchApp, _ t: Texts) -> String {
        app.lacksPlugin ? Texts.format(t.methodPluginNeeded, t.appName(app)) : t.appName(app)
    }
}
