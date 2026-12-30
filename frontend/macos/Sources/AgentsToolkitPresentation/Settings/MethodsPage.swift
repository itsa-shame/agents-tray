import AgentsToolkitProtocol
import Foundation

/// A row of the Method page's table (the Windows client's LaunchMethodRow): a launch method of the subscription picked
/// above (or the default one of all of them), its radio, icon, name, version and plugin; for a subscription also
/// "Default (…)" first, which follows the default, and a chosen app this Mac lacks, under its code.
public struct MethodRow: Sendable, Hashable, Identifiable {
    /// The app's code, or `MethodsPage.inheritRowId` for "Default (…)".
    public let id: String
    /// The app; nil for "Default (…)" and for a chosen app this Mac lacks.
    public let app: LaunchApp?
    public let name: String
    /// "system" next to the system's terminal; "" otherwise.
    public let tag: String
    /// The app's version; "" when it is not known.
    public let version: String
    /// Its tag, version and path, joined: the row's tooltip.
    public let detail: String
    /// Checked: the method the picked subscription (or all of them) starts in.
    public let isDefault: Bool
    /// "Default (…)" or an app that is gone: the name in the secondary colour.
    public let isNone: Bool
    /// The plugin's state ("" for a terminal).
    public let helperText: String
    public let showInstall: Bool
    public let installText: String
    public let isInstalling: Bool
    /// What the last install said: "restart WebStorm", or why it failed; "" otherwise.
    public let note: String
    /// "Restart needed" while the IDE has not loaded the plugin just installed (a yellow sign before it); "" otherwise.
    public let restartText: String
    /// The restart sign's tooltip: "Restart WebStorm to load the plugin."; "" without the sign.
    public let restartTip: String

    public var hasTag: Bool { !tag.isEmpty }
    /// The IDE must restart to load its new plugin: the sign stands where the plugin's state would.
    public var isRestartPending: Bool { !restartText.isEmpty }
    /// The plugin's state stands where "Install Plugin" would: an IDE that has the current plugin, loaded.
    public var hasHelperText: Bool { !helperText.isEmpty && !showInstall && !isRestartPending }
    /// A terminal (or "Default (…)") needs no plugin: its plugin cell shows a dash.
    public var needsNoPlugin: Bool { helperText.isEmpty && !showInstall && !isRestartPending }
    public var canInstall: Bool { showInstall && !isInstalling }
}

/// An option of a select: a value and its text.
public struct MethodOption: Sendable, Hashable, Identifiable {
    public let value: String
    public let text: String

    public var id: String { value }
}

/// What Settings › Launch › Method shows (the Windows client's MethodsPage): a select of the subscriptions ("All
/// subscriptions" first: the default method), the table of the methods found with the picked one's choice checked, and
/// which chosen IDE still lacks the tray's plugin (saving waits for it).
public enum MethodsPage {
    /// The select's "All subscriptions": the table then sets the default method.
    public static let allScope = ""

    /// The row of a subscription's table that follows the default ("Default (…)"): not an app's code.
    public static let inheritRowId = "default"

    /// "All subscriptions", then each subscription as `Agent · Name` (a server's "Main (build box)") under its key.
    public static func scopeOptions(_ tiles: [AccountRow], _ t: Texts) -> [MethodOption] {
        [MethodOption(value: allScope, text: t.methodScopeAll)]
            + tiles.map { MethodOption(value: keyOf($0.agent, $0.key), text: "\($0.agent.displayName) · \($0.listName)") }
    }

    /// The table of `scope`: for all subscriptions the apps, the default checked (the system's terminal while none is
    /// chosen); for a subscription "Default (…)" first, checked while it has no method of its own, then the apps, then
    /// its choice of an app this Mac lacks. `installing` are being installed, `notes` say what the last install did.
    public static func rows(_ apps: LaunchAppsSnapshot, _ methods: LaunchMethods, scope: String, _ t: Texts,
                            installing: Set<String>, notes: [String: String]) -> [MethodRow]
    {
        func appRow(_ app: LaunchApp, _ isChecked: Bool) -> MethodRow {
            row(app, apps, t, isChecked: isChecked, isInstalling: installing.contains(app.id), note: notes[app.id] ?? "")
        }

        guard let subscription = parseKey(scope) else {
            let chosen = apps.resolve(methods.defaultId)
            return apps.apps.map { appRow($0, $0.id == chosen) }
        }

        let own = methods.choiceOf(subscription.agent, subscription.accountId)
        let inherit = plainRow(inheritRowId, t.methodDefault(t.appName(apps, apps.resolve(methods.defaultId))),
                               isChecked: own == nil)
        let gone = own.flatMap { apps.find($0) == nil ? plainRow($0, $0, isChecked: true) : nil }
        return [inherit] + apps.apps.map { appRow($0, $0.id == own) } + (gone.map { [$0] } ?? [])
    }

    /// The IDE a save would leave without the plugin: the default or a subscription's method that is an IDE whose plugin
    /// is missing; nil when nothing blocks (or the apps are not known yet).
    public static func blockedBy(_ apps: LaunchAppsSnapshot?, _ methods: LaunchMethods) -> LaunchApp? {
        guard let apps else { return nil }
        var seen = Set<String>()
        let ids = ([methods.defaultId] + methods.subscriptions.map { Optional($0.appId) }).compactMap { $0 }
        return ids.filter { seen.insert($0).inserted }.compactMap(apps.find).first { $0.lacksPlugin }
    }

    /// A subscription's key in the select: the agent's code and its id (`claude:work`).
    public static func keyOf(_ agent: AgentKind, _ accountId: String) -> String {
        "\(agent.rawValue):\(accountId)"
    }

    /// The subscription a select value names; nil for "All subscriptions" or anything else.
    public static func parseKey(_ value: String) -> (agent: AgentKind, accountId: String)? {
        guard let colon = value.firstIndex(of: ":"), colon != value.startIndex else { return nil }
        let accountId = String(value[value.index(after: colon)...])
        guard !accountId.isEmpty, let agent = AgentKind(rawValue: String(value[..<colon])) else { return nil }
        return (agent, accountId)
    }

    /// An app in a menu or a select: its name, and "(plugin needed)" for an IDE that lacks the plugin.
    public static func optionText(_ app: LaunchApp, _ t: Texts) -> String {
        app.lacksPlugin ? Texts.format(t.methodPluginNeeded, t.appName(app)) : t.appName(app)
    }

    /// An app's row: its tag and version, the plugin's state, "Install Plugin" (or "Update Plugin") for an IDE that lacks
    /// the current plugin, and "Restart needed" for one that has not loaded the plugin just installed.
    private static func row(_ app: LaunchApp, _ apps: LaunchAppsSnapshot, _ t: Texts, isChecked: Bool,
                            isInstalling: Bool, note: String) -> MethodRow
    {
        let tag = app.id == apps.systemId ? t.methodSystemTag : ""
        let version = app.version ?? ""
        let detail = [tag, version, app.path].filter { !$0.isEmpty }.joined(separator: " · ")
        let showInstall = app.isIde && (app.helper == .missing || app.helper == .outdated)
        let installText = isInstalling ? t.installingPlugin : app.helper == .outdated ? t.updatePlugin : t.installPlugin
        let restarts = app.needsRestart && !showInstall
        return MethodRow(id: app.id, app: app, name: t.appName(app), tag: tag, version: version, detail: detail,
                         isDefault: isChecked, isNone: false, helperText: t.helperStateText(app.helper),
                         showInstall: showInstall, installText: installText, isInstalling: isInstalling, note: note,
                         restartText: restarts ? t.restartNeeded : "",
                         restartTip: restarts ? Texts.format(t.pluginRestartNote, t.appName(app)) : "")
    }

    /// "Default (…)" or a chosen app this Mac lacks: a name and nothing else.
    private static func plainRow(_ id: String, _ name: String, isChecked: Bool) -> MethodRow {
        MethodRow(id: id, app: nil, name: name, tag: "", version: "", detail: "", isDefault: isChecked, isNone: true,
                  helperText: "", showInstall: false, installText: "", isInstalling: false, note: "", restartText: "",
                  restartTip: "")
    }
}
