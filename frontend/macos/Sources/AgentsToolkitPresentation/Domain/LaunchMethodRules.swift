import AgentsToolkitProtocol
import Foundation

// The launch methods' rules a client applies (C#'s AgentsToolkit.Domain.Launch.Methods: LaunchAppIds, LaunchMethods,
// LaunchAppsSnapshot, LaunchApp), which the wire leaves out.

/// The codes of the launch methods (C#'s LaunchAppIds): lower-case words joined by dashes.
public enum LaunchAppIds {
    public static let maxLength = 40
    public static let windowsTerminal = "windows-terminal"
    public static let console = "console"
    public static let macTerminal = "mac-terminal"
    public static let linuxTerminal = "linux-terminal"

    public static func isId(_ id: String?) -> Bool {
        guard let id, !id.isEmpty, id.count <= maxLength else { return false }
        return id.split(separator: "-", omittingEmptySubsequences: false).allSatisfy { part in
            !part.isEmpty && part.allSatisfy { ("a"..."z").contains($0) || ("0"..."9").contains($0) }
        }
    }
}

extension LaunchApp {
    /// An IDE: its integrated terminal through the tray's plugin.
    public var isIde: Bool { kind != .terminal }

    /// An IDE that lacks the tray's plugin: a launch there would open the folder and nothing else.
    public var lacksPlugin: Bool { isIde && helper == .missing }

    /// An IDE that has not loaded the plugin just installed: it must restart (a launch there waits for it).
    public var needsRestart: Bool { restartPending == true }
}

extension LaunchAppsSnapshot {
    public func find(_ id: String?) -> LaunchApp? {
        id.flatMap { id in apps.first { $0.id == id } }
    }

    /// The method a launch uses with `choice` (a subscription's or the default): it, else the system's terminal.
    public func resolve(_ choice: String?) -> String {
        choice ?? systemId
    }
}

extension LaunchMethods {
    /// More subscription choices than this are ignored.
    public static let maxChoices = 120

    /// The subscription's own method, or nil when it follows the default.
    public func choiceOf(_ agent: AgentKind, _ accountId: String) -> String? {
        subscriptions.first { $0.agent == agent && $0.accountId == accountId }?.appId
    }

    /// The method a launch on the subscription uses: its own, else the default; nil = the system's terminal.
    public func forSubscription(_ agent: AgentKind, _ accountId: String) -> String? {
        choiceOf(agent, accountId) ?? defaultId
    }

    /// The default set; nil (or a code that is not one) = the system's terminal.
    public func withDefault(_ appId: String?) -> LaunchMethods {
        LaunchMethods(defaultId: LaunchAppIds.isId(appId) ? appId : nil, subscriptions: subscriptions)
    }

    /// The subscription's own method set, or cleared with nil so it follows the default; kept by agent, then id.
    public func withSubscription(_ agent: AgentKind, _ accountId: String, _ appId: String?) -> LaunchMethods {
        var choices = subscriptions.filter { !($0.agent == agent && $0.accountId == accountId) }
        if let appId, LaunchAppIds.isId(appId), !accountId.isEmpty {
            choices.append(LaunchMethodChoice(agent: agent, accountId: accountId, appId: appId))
        }
        let order = AgentKind.ordered
        choices.sort { left, right in
            let l = order.firstIndex(of: left.agent) ?? order.count
            let r = order.firstIndex(of: right.agent) ?? order.count
            return l != r ? l < r : left.accountId < right.accountId
        }
        return LaunchMethods(defaultId: defaultId, subscriptions: Array(choices.prefix(Self.maxChoices)))
    }
}
