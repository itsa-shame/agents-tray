import AgentsToolkitProtocol
import Foundation

/// How full a limit window is: the ring's colour.
public enum LimitLevel: Sendable, Hashable {
    case normal, caution, critical
}

/// One limit window of a subscription: its label, how full, when it resets.
public struct LimitRow: Sendable, Hashable {
    public let label: String
    public let percent: Double
    public let percentText: String
    public let resetText: String
    public let level: LimitLevel
    /// The model pool (Antigravity), shown above its first window.
    public var group: String?
    public var window: LimitWindow = .fiveHour
    /// Whether this row opens its group and shows the group's name.
    public var showGroup = false
    /// The time until the reset alone ("1h 32m"), for a pool's narrow column.
    public var resetShort = ""
}

/// A subscription of Claude, Codex or Antigravity: a tile of the card. "New agent" starts the selected tile's agent.
public struct AccountRow: Sendable, Hashable, Identifiable {
    private static let separator = " · "

    public let id: String
    public let name: String
    /// The plan, after the agent when other agents are listed too.
    public let plan: String
    /// Its agent is the default agent and it is that agent's default subscription.
    public let isDefault: Bool
    public let canRemove: Bool
    public let limits: [LimitRow]
    public let noDataText: String?
    public let updatedText: String
    public var agent: AgentKind = .claude
    /// A folder of its own: its removal asks about the folder.
    public var hasFolder = false
    /// Its agent's master on its machine.
    public var isMaster = false
    /// Connected to the common memory (Account.sharedMemory).
    public var sharedMemory = true
    /// Connected to the shared toolkit (Account.sharedToolkit).
    public var sharedToolkit = true
    /// The machine of the subscription; nil = this computer. Calls about it name it.
    public var machineId: String?
    /// The subscription across machines (its id on this computer): what the card keys the tile, its look, its selection
    /// and its launch method by.
    public var key: String { SubscriptionKeys.of(machineId, id) }
    public var isLocal: Bool { MachineIds.isLocal(machineId) }
    /// The plan alone ("Max 5x", "Not signed in", "Plus").
    public var planName = ""
    /// The launch configuration a launch on this subscription uses ("" = none).
    public var configName = ""
    /// The tip's line naming the configuration; "" without one.
    public var configTip = ""
    /// The app a launch on this subscription opens (its own method, else the default, else the system's terminal):
    /// the tile's corner shows its icon; nil until the apps are known, or when the chosen app is gone.
    public var launchApp: LaunchApp?
    /// The tip's line naming the launch method ("Starts in: WebStorm 2026.3"); "" while it is not known.
    public var launchTip = ""
    /// A server's name (the tile's machine mark, its tooltip, the launch line); "" for this computer.
    public var machineName = ""
    /// "Runs on build box" in the tooltip; "" for this computer.
    public var machineTip = ""
    /// The machine can be reached now: this computer, or a connected server. A server's tile that is not is drawn faint
    /// and "New agent" waits for it (`unavailableText` says why).
    public var isAvailable = true
    /// "build box is not connected: unreachable"; "" while it is available.
    public var unavailableText = ""
    /// A server's main Codex or Antigravity subscription its scan does not report signed in: New agent starts the
    /// agent's sign-in there (`CardTiles.needsSignIn`).
    public var needsSignIn = false

    public var hasConfig: Bool { !configName.isEmpty }
    public var isServer: Bool { !isLocal }

    /// The name the settings' lists show: a server's with its machine, "Main (build box)".
    public var listName: String { machineName.isEmpty ? name : "\(name) (\(machineName))" }

    /// What "New agent" starts with this tile selected: "Claude · Work", with the configuration and a server's name
    /// after it.
    public var launchName: String {
        agent.displayName + Self.separator + name + (hasConfig ? Self.separator + configName : "")
            + (machineName.isEmpty ? "" : Self.separator + machineName)
    }

    /// The outer ring: the busiest 5-hour window, of any model pool.
    public var fiveHourRing: LimitRow? { busiest(.fiveHour) }

    /// The inner ring: the busiest weekly window of any pool, else the monthly one (Codex's free plan).
    public var longRing: LimitRow? { busiest(.weekly) ?? busiest(.monthly) }

    /// The windows by model pool, in order (Antigravity's pools sit side by side).
    public var limitGroups: [(name: String?, rows: [LimitRow])] {
        var groups: [(name: String?, rows: [LimitRow])] = []
        for limit in limits {
            if let last = groups.indices.last, groups[last].name == limit.group {
                groups[last].rows.append(limit)
            } else {
                groups.append((limit.group, [limit]))
            }
        }
        return groups
    }

    /// The tile's tip: name and plan, then what both rings show, then the configuration and the launch method.
    public var tooltip: String {
        let title = plan.isEmpty ? name : name + Self.separator + plan
        let rings = [fiveHourRing, longRing].compactMap { $0 }
            .map { ring in ring.group.map { "\(ring.label) \(ring.percentText) (\($0))" } ?? "\(ring.label) \(ring.percentText)" }
            .joined(separator: Self.separator)
        let lines = [rings, machineTip, unavailableText, configTip, launchTip].filter { !$0.isEmpty }
        return ([title] + lines).joined(separator: "\n")
    }

    /// "New agent" with this tile selected: its agent, on this subscription.
    public func newAgentRequest(folder: String) -> LaunchRequest {
        LaunchRequest(folder: folder, accountId: id, agent: agent, signIn: needsSignIn, machineId: machineId)
    }

    private func busiest(_ window: LimitWindow) -> LimitRow? {
        limits.filter { $0.window == window }.max { $0.percent < $1.percent }
    }
}

/// A running session's line.
public struct SessionRow: Sendable, Hashable, Identifiable {
    public let pid: Int
    public let procStart: Int?
    public let startedAt: Date
    public let sessionId: String
    public let title: String
    public let details: String
    public let working: Bool
    public let hasPercent: Bool
    public let percent: Double
    public let percentText: String
    public let warn: Bool
    public let cwd: String
    public var agent: AgentKind = .claude
    /// The machine the session runs on; nil = this computer. With the pid it names the session.
    public var machineId: String?
    /// The agent waits for a tool call to be approved.
    public var waiting = false
    /// A server's session that no terminal here shows now: a click attaches one again (`sessions.attach`).
    public var detached = false
    /// An agent another one runs without a terminal: a click does nothing, Stop ends the run.
    public var headless = false
    /// A terminal is being attached to this detached session (its attach was asked, no terminal shows it yet).
    public var attaching = false
    /// The server's name, the row's machine mark; "" for this computer.
    public var machineName = ""
    /// The local folder mapped to a server's session's folder (Open folder opens it); nil when there is none.
    public var localFolder: String?
    /// The session's folder has conflicts or a diverged branch: Resolve opens their place in the settings.
    public var hasConflicts = false
    /// The hover tip (SessionTips).
    public var tip = ""

    public var id: String { "\(machineId.map { $0 + "/" } ?? "")\(pid)/\(sessionId)" }

    /// A session of this computer: its window and folder are here.
    public var isLocal: Bool { MachineIds.isLocal(machineId) }
    /// A server's session: the row carries its machine's mark; its terminal is found through the backend.
    public var isServer: Bool { !isLocal }
    /// "Go to window": this computer's session, or a server's that a terminal here shows.
    public var showFocus: Bool { !headless && (isLocal || !detached) }
    /// "Attach a terminal": a server's session no terminal here shows, while no attach is on its way.
    public var showAttach: Bool { isServer && detached && !attaching }
    /// Open folder: this computer's folder, or the local folder a server's session's copy is of.
    public var folderToOpen: String? { isLocal ? cwd : localFolder }
    public var canOpenFolder: Bool { folderToOpen != nil }

    /// What stopping it names: the machine, the process, its start (so a reused pid is not hit) and the session.
    public var stop: SessionStop {
        SessionStop(pid: pid, procStart: procStart, startedAt: startedAt, sessionId: sessionId, machineId: machineId)
    }
}

/// A finished session's line in Recent.
public struct RecentRow: Sendable, Hashable, Identifiable {
    public let sessionId: String
    public let title: String
    public let details: String
    public let cwd: String
    public var agent: AgentKind = .claude
    /// The machine the session ran on (resuming runs there); nil = this computer.
    public var machineId: String?
    /// The Codex or Antigravity subscription whose folder holds the thread; resuming runs there.
    public var accountId: String?
    public var lastActivity = Date.distantPast
    /// Pinned to the top of Recent: a pin replaces the history glyph.
    public var isPinned = false
    /// A server's session: the local folder its copy is of (RecentPlaces); nil when none.
    public var localFolder: String?
    /// The hover tip (SessionTips).
    public var tip = ""

    public var id: String { SubscriptionKeys.of(machineId, sessionId) }

    public var isLocal: Bool { MachineIds.isLocal(machineId) }

    /// Where Resume starts the agent: this computer's folder, or for a server's session the local folder its copy is of
    /// (the launch finds the copy through the mapping); nil when no mapping is left.
    public var resumeFolder: String? { isLocal ? cwd : localFolder }

    /// The session back from the row, for a pin.
    public var session: RecentSession {
        RecentSession(sessionId: sessionId, title: title, cwd: cwd, lastActivity: lastActivity, agent: agent,
                      accountId: accountId, promptText: "", machineId: machineId)
    }
}
