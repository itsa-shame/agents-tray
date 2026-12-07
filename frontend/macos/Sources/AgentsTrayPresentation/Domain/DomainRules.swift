import AgentsTrayProtocol
import Foundation

// The rules of Domain's values a client applies (C#'s computed properties and methods, which the wire leaves out).

extension AgentKind {
    /// Claude first, then Codex and Antigravity: the order of tiles and menus.
    public static let ordered: [AgentKind] = [.claude, .codex, .antigravity]

    public var displayName: String {
        switch self {
        case .codex: "Codex"
        case .antigravity: "Antigravity"
        default: "Claude"
        }
    }

    /// Whether a subscription besides the main one lives in a folder of its own (Codex, Antigravity), not in a token.
    public var hasFolders: Bool { self == .codex || self == .antigravity }

    /// The agent "New agent" starts without a tile: the chosen default while it is installed, else the first installed.
    public static func launchDefault(_ chosen: AgentKind, installed: [AgentKind]) -> AgentKind {
        installed.isEmpty || installed.contains(chosen) ? chosen : installed[0]
    }
}

extension Account {
    public static let defaultMainName = "Main"
}

extension AccountsState {
    public func of(_ agent: AgentKind) -> [Account] {
        accounts.filter { $0.agent == agent }
    }

    public func find(_ id: String) -> Account? {
        accounts.first { $0.id == id }
    }

    public func mainOf(_ agent: AgentKind) -> Account? {
        accounts.first { $0.isMain && $0.agent == agent }
    }

    /// The default subscription of an agent: its chosen one while it exists, else its main one.
    public func defaultFor(_ agent: AgentKind) -> Account? {
        let id = switch agent {
        case .codex: defaultCodexAccountId
        case .antigravity: defaultAntigravityAccountId
        default: defaultAccountId
        }
        if let account = find(id), account.agent == agent { return account }
        return mainOf(agent)
    }
}

/// A path's last folder name ("site" of "/home/user/site/"), or the path itself when it has none.
public func folderName(of path: String) -> String {
    let trimmed = path.trimmingCharacters(in: CharacterSet(charactersIn: "/\\"))
    let name = trimmed.split(whereSeparator: { $0 == "/" || $0 == "\\" }).last.map(String.init) ?? ""
    return name.isEmpty ? path : name
}

extension ActiveSession {
    public var working: Bool { status == .busy }

    public var folderName: String { AgentsTrayPresentation.folderName(of: cwd) }
}

extension RecentSession {
    public var folderName: String { AgentsTrayPresentation.folderName(of: cwd) }

    /// What a pin remembers, as a recent session.
    public static func from(_ pin: PinnedSession) -> RecentSession {
        RecentSession(sessionId: pin.id, title: pin.title, cwd: pin.cwd, lastActivity: pin.lastActivity,
                      agent: pin.agent, accountId: pin.accountId, promptText: "")
    }
}

extension SessionsSnapshot {
    public var anyAgent: Bool { !installed.isEmpty }
}

extension AppConfig {
    /// Where "New agent" starts: the pinned folder, else the last one, else home.
    public var defaultFolder: String { pinnedFolder ?? lastFolder ?? home }
}

extension Dictionary where Key == String, Value == TileLook {
    /// A subscription's tile look (shown, no background without an entry).
    public func look(for id: String) -> TileLook {
        self[id] ?? TileLook()
    }

    public func isHidden(_ id: String) -> Bool {
        look(for: id).hidden
    }
}

extension AgentLaunchConfigs {
    /// A subscription's choice of no configuration, whatever the agent's default.
    public static let noneChoice = ""

    public var defaultConfig: LaunchConfig? { find(defaultId) }

    public func find(_ id: String?) -> LaunchConfig? {
        id.flatMap { id in items.first { $0.id == id } }
    }

    /// The subscription's own choice (an id or `noneChoice`), or nil when it follows the agent's default.
    public func choiceOf(_ accountId: String) -> String? {
        guard let choice = subscriptions[accountId], choice == Self.noneChoice || find(choice) != nil else { return nil }
        return choice
    }

    /// The configuration a launch on the subscription uses: its own choice, else the agent's default; nil = none.
    public func forSubscription(_ accountId: String) -> LaunchConfig? {
        switch choiceOf(accountId) {
        case nil: defaultConfig
        case Self.noneChoice: nil
        case let id: find(id)
        }
    }
}

extension Dictionary where Key == AgentKind, Value == AgentLaunchConfigs {
    public func configs(for agent: AgentKind) -> AgentLaunchConfigs {
        self[agent] ?? AgentLaunchConfigs()
    }
}

extension Array where Element == PinnedSession {
    public func contains(id: String) -> Bool {
        contains { $0.id == id }
    }
}
