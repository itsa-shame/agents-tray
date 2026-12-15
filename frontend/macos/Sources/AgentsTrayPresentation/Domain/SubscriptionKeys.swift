import AgentsTrayProtocol
import Foundation

// A server's data in the answers (protocol 4, docs/protocol/README.md: Machines, A server's data): a subscription named
// across machines by its key, and what the scan and the published state say about one machine (C#'s
// AgentsTray.Domain.Accounts.SubscriptionKeys, SessionsSnapshot's and BackendStateViews' rules).

/// C#'s SubscriptionKeys: a subscription's id on this computer, `<machineId>/<id>` on a server. Ids are unique only
/// within a machine (a server's main Claude subscription is `main` too), so tile looks, launch-method choices, default
/// subscriptions, a scan's usage, and what the card keys its tiles by use this.
public enum SubscriptionKeys {
    public static let separator: Character = "/"

    public static func of(_ machineId: String?, _ accountId: String) -> String {
        guard let machineId, !MachineIds.isLocal(machineId) else { return accountId }
        return machineId + String(separator) + accountId
    }

    /// The machine (nil = this computer) and the subscription a key names; nil when it is not a key.
    public static func split(_ key: String) -> (machineId: String?, accountId: String)? {
        let parts = key.split(separator: separator, omittingEmptySubsequences: false)
        switch parts.count {
        case 1: return parts[0].isEmpty ? nil : (nil, key)
        case 2: return parts[0].isEmpty || parts[1].isEmpty ? nil : (String(parts[0]), String(parts[1]))
        default: return nil
        }
    }

    /// Two machine ids name the same machine (nil and `local` are both this computer).
    public static func sameMachine(_ first: String?, _ second: String?) -> Bool {
        MachineIds.isLocal(first) ? MachineIds.isLocal(second) : first == second
    }
}

extension Account {
    /// How a setting names it across machines (its id on this computer).
    public var key: String { SubscriptionKeys.of(machineId, id) }

    public var isLocal: Bool { MachineIds.isLocal(machineId) }

    /// A Claude setup-token subscription (the backend leaves the token itself out: `isToken`).
    public var hasToken: Bool { protectedToken != nil || isToken }

    /// A folder of its own in the app's data folder: a subscription besides the main one, but for a Claude token.
    public var hasFolder: Bool { !isMain && (agent != .claude || !hasToken) }

    /// The main one or a folder: what can be the master and be synced with it (not a Claude token).
    public var canBeMaster: Bool { isMain || hasFolder }
}

extension AccountsState {
    /// The agent's master on `machineId` (nil = this computer) as published: the one marked, else that machine's main
    /// one (a server of an earlier version marks none); nil when the machine lists none.
    public func master(on machineId: String?, agent: AgentKind) -> Account? {
        let listed = accounts.filter { $0.agent == agent && SubscriptionKeys.sameMachine($0.machineId, machineId) }
        return listed.first { $0.isMaster && $0.canBeMaster } ?? listed.first { $0.isMain }
    }

    /// The subscription with the id on `machineId` (nil = this computer).
    public func find(machineId: String?, id: String) -> Account? {
        findKey(SubscriptionKeys.of(machineId, id))
    }

    /// The subscription a key names.
    public func findKey(_ key: String?) -> Account? {
        guard let key else { return nil }
        return accounts.first { $0.key == key }
    }

    /// The agent's default as stored: a key, which may name a subscription not listed (a server's).
    public func defaultKey(of agent: AgentKind) -> String {
        switch agent {
        case .codex: defaultCodexAccountId
        case .antigravity: defaultAntigravityAccountId
        default: defaultAccountId
        }
    }
}

extension SessionsSnapshot {
    /// The server's part; nil for this computer and for a server not in the scan.
    public func server(_ machineId: String?) -> ServerScan? {
        guard let machineId, !MachineIds.isLocal(machineId) else { return nil }
        return servers.first { $0.machineId == machineId }
    }

    /// The agents installed on `machineId` (nil = this computer; none for a server not in the scan).
    public func installed(on machineId: String?) -> [AgentKind] {
        MachineIds.isLocal(machineId) ? installed : server(machineId)?.installed ?? []
    }

    /// The agents signed in on `machineId` (nil = this computer; none for a server not in the scan).
    public func signedIn(on machineId: String?) -> [AgentKind] {
        MachineIds.isLocal(machineId) ? signedIn : server(machineId)?.signedIn ?? []
    }

    /// The subscription's limits, by its key.
    public func usage(of account: Account) -> AccountUsage? {
        usage[account.key]
    }

    /// A Claude subscription in a folder of its own: its plan when it is signed in ("" when the folder does not tell
    /// it), nil when it is not (or its server is not in the scan).
    public func folderPlan(of account: Account) -> String? {
        let plans = MachineIds.isLocal(account.machineId) ? plans : server(account.machineId)?.plans
        return plans?[account.id]
    }

    /// A main Claude subscription's plan: this computer's from `mainPlan`, a server's from its part.
    public func mainPlan(on machineId: String?) -> String? {
        MachineIds.isLocal(machineId) ? mainPlan : server(machineId)?.mainPlan
    }
}

extension PublishedState {
    /// The launch configurations a subscription of `machineId` uses: this computer's, else the server's.
    public func launchConfigs(on machineId: String?, agent: AgentKind) -> AgentLaunchConfigs {
        if MachineIds.isLocal(machineId) { return config.launchConfigs.configs(for: agent) }
        return servers.first { $0.machineId == machineId }?.launchConfigs[agent] ?? AgentLaunchConfigs(machineId: machineId)
    }

    /// The version choices of `machineId` as saved: this computer's settings, else the server's own (decision 4).
    public func versions(on machineId: String?) -> AgentVersionPrefs {
        if MachineIds.isLocal(machineId) { return config.versions }
        return servers.first { $0.machineId == machineId }?.versions ?? [:]
    }
}

extension Array where Element == PinnedSession {
    /// Whether the session `id` of `machineId` (nil = this computer) is pinned.
    public func contains(machineId: String?, id: String) -> Bool {
        contains { $0.id == id && SubscriptionKeys.sameMachine($0.machineId, machineId) }
    }
}
