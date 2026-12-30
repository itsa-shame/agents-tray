// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Sessions.AccountUsage
public struct AccountUsage: WireModel {
    public let accountId: String
    public let windows: [UsageWindow]
    public let observedAt: Date
    public let plan: String?
    public let machineId: String?

    public init(accountId: String, windows: [UsageWindow] = [], observedAt: Date, plan: String? = nil, machineId: String? = nil) {
        self.accountId = accountId
        self.windows = windows
        self.observedAt = observedAt
        self.plan = plan
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case accountId
        case windows
        case observedAt
        case plan
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        accountId = try container.decode(String.self, forKey: .accountId)
        windows = try container.decodeIfPresent([UsageWindow].self, forKey: .windows) ?? []
        observedAt = try container.decode(Date.self, forKey: .observedAt)
        plan = try container.decodeIfPresent(String.self, forKey: .plan)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(accountId, forKey: .accountId)
        try container.encode(windows, forKey: .windows)
        try container.encode(observedAt, forKey: .observedAt)
        try container.encodeIfPresent(plan, forKey: .plan)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Sessions.ActiveSession
public struct ActiveSession: WireModel {
    public let pid: Int
    public let sessionId: String
    public let title: String
    public let status: SessionStatus
    public let cwd: String
    public let accountId: String
    public let contextPercent: Int?
    public let usedTokens: Int?
    public let windowTokens: Int?
    public let model: String?
    public let startedAt: Date
    public let procStart: Int?
    public let agent: AgentKind
    public let machineId: String?
    /// A server's session in the tray's tmux: the launch that started it (its tmux session, the local terminal showing
    /// it); nil for every other session.
    public let launch: String?
    /// True for a server's session in the tray's tmux that no local terminal shows now (`sessions.attach` opens one
    /// again); nil otherwise, never false.
    public let detached: Bool?
    /// True for an agent another one runs without a terminal (`launch.runHeadless`); nil otherwise, never false.
    public let headless: Bool?

    public init(pid: Int, sessionId: String, title: String, status: SessionStatus, cwd: String, accountId: String, contextPercent: Int? = nil, usedTokens: Int? = nil, windowTokens: Int? = nil, model: String? = nil, startedAt: Date, procStart: Int? = nil, agent: AgentKind, machineId: String? = nil, launch: String? = nil, detached: Bool? = nil, headless: Bool? = nil) {
        self.pid = pid
        self.sessionId = sessionId
        self.title = title
        self.status = status
        self.cwd = cwd
        self.accountId = accountId
        self.contextPercent = contextPercent
        self.usedTokens = usedTokens
        self.windowTokens = windowTokens
        self.model = model
        self.startedAt = startedAt
        self.procStart = procStart
        self.agent = agent
        self.machineId = machineId
        self.launch = launch
        self.detached = detached
        self.headless = headless
    }

    private enum CodingKeys: String, CodingKey {
        case pid
        case sessionId
        case title
        case status
        case cwd
        case accountId
        case contextPercent
        case usedTokens
        case windowTokens
        case model
        case startedAt
        case procStart
        case agent
        case machineId
        case launch
        case detached
        case headless
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        pid = try container.decode(Int.self, forKey: .pid)
        sessionId = try container.decode(String.self, forKey: .sessionId)
        title = try container.decode(String.self, forKey: .title)
        status = try container.decode(SessionStatus.self, forKey: .status)
        cwd = try container.decode(String.self, forKey: .cwd)
        accountId = try container.decode(String.self, forKey: .accountId)
        contextPercent = try container.decodeIfPresent(Int.self, forKey: .contextPercent)
        usedTokens = try container.decodeIfPresent(Int.self, forKey: .usedTokens)
        windowTokens = try container.decodeIfPresent(Int.self, forKey: .windowTokens)
        model = try container.decodeIfPresent(String.self, forKey: .model)
        startedAt = try container.decode(Date.self, forKey: .startedAt)
        procStart = try container.decodeIfPresent(Int.self, forKey: .procStart)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
        launch = try container.decodeIfPresent(String.self, forKey: .launch)
        detached = try container.decodeIfPresent(Bool.self, forKey: .detached)
        headless = try container.decodeIfPresent(Bool.self, forKey: .headless)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(pid, forKey: .pid)
        try container.encode(sessionId, forKey: .sessionId)
        try container.encode(title, forKey: .title)
        try container.encode(status, forKey: .status)
        try container.encode(cwd, forKey: .cwd)
        try container.encode(accountId, forKey: .accountId)
        try container.encodeIfPresent(contextPercent, forKey: .contextPercent)
        try container.encodeIfPresent(usedTokens, forKey: .usedTokens)
        try container.encodeIfPresent(windowTokens, forKey: .windowTokens)
        try container.encodeIfPresent(model, forKey: .model)
        try container.encode(startedAt, forKey: .startedAt)
        try container.encodeIfPresent(procStart, forKey: .procStart)
        try container.encode(agent, forKey: .agent)
        try container.encodeIfPresent(machineId, forKey: .machineId)
        try container.encodeIfPresent(launch, forKey: .launch)
        try container.encodeIfPresent(detached, forKey: .detached)
        try container.encodeIfPresent(headless, forKey: .headless)
    }
}

/// AgentsToolkit.Domain.Sessions.LimitWindow
public enum LimitWindow: String, WireEnum {
    case fiveHour
    case weekly
    case monthly
}

/// AgentsToolkit.Domain.Sessions.RecentSession
public struct RecentSession: WireModel {
    public let sessionId: String
    public let title: String
    public let cwd: String
    public let lastActivity: Date
    public let agent: AgentKind
    public let accountId: String?
    public let promptText: String
    public let contextPercent: Int?
    public let usedTokens: Int?
    public let windowTokens: Int?
    public let model: String?
    public let machineId: String?

    public init(sessionId: String, title: String, cwd: String, lastActivity: Date, agent: AgentKind, accountId: String? = nil, promptText: String, contextPercent: Int? = nil, usedTokens: Int? = nil, windowTokens: Int? = nil, model: String? = nil, machineId: String? = nil) {
        self.sessionId = sessionId
        self.title = title
        self.cwd = cwd
        self.lastActivity = lastActivity
        self.agent = agent
        self.accountId = accountId
        self.promptText = promptText
        self.contextPercent = contextPercent
        self.usedTokens = usedTokens
        self.windowTokens = windowTokens
        self.model = model
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case sessionId
        case title
        case cwd
        case lastActivity
        case agent
        case accountId
        case promptText
        case contextPercent
        case usedTokens
        case windowTokens
        case model
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        sessionId = try container.decode(String.self, forKey: .sessionId)
        title = try container.decode(String.self, forKey: .title)
        cwd = try container.decode(String.self, forKey: .cwd)
        lastActivity = try container.decode(Date.self, forKey: .lastActivity)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        accountId = try container.decodeIfPresent(String.self, forKey: .accountId)
        promptText = try container.decode(String.self, forKey: .promptText)
        contextPercent = try container.decodeIfPresent(Int.self, forKey: .contextPercent)
        usedTokens = try container.decodeIfPresent(Int.self, forKey: .usedTokens)
        windowTokens = try container.decodeIfPresent(Int.self, forKey: .windowTokens)
        model = try container.decodeIfPresent(String.self, forKey: .model)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(sessionId, forKey: .sessionId)
        try container.encode(title, forKey: .title)
        try container.encode(cwd, forKey: .cwd)
        try container.encode(lastActivity, forKey: .lastActivity)
        try container.encode(agent, forKey: .agent)
        try container.encodeIfPresent(accountId, forKey: .accountId)
        try container.encode(promptText, forKey: .promptText)
        try container.encodeIfPresent(contextPercent, forKey: .contextPercent)
        try container.encodeIfPresent(usedTokens, forKey: .usedTokens)
        try container.encodeIfPresent(windowTokens, forKey: .windowTokens)
        try container.encodeIfPresent(model, forKey: .model)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Sessions.SessionStatus
public enum SessionStatus: String, WireEnum {
    case unknown
    case busy
    case idle
    case waiting
}

/// AgentsToolkit.Domain.Sessions.SessionFocusOutcome
public struct SessionFocusOutcome: WireModel {
    public let handled: Bool
    public let window: Int?
    /// A server's session that a terminal here shows, not selected by the backend: the process here (the local runner)
    /// whose terminal the client brings forward as for a session of this computer; nil otherwise.
    public let localPid: Int?

    public init(handled: Bool, window: Int? = nil, localPid: Int? = nil) {
        self.handled = handled
        self.window = window
        self.localPid = localPid
    }

    private enum CodingKeys: String, CodingKey {
        case handled
        case window
        case localPid
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        handled = try container.decode(Bool.self, forKey: .handled)
        window = try container.decodeIfPresent(Int.self, forKey: .window)
        localPid = try container.decodeIfPresent(Int.self, forKey: .localPid)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(handled, forKey: .handled)
        try container.encodeIfPresent(window, forKey: .window)
        try container.encodeIfPresent(localPid, forKey: .localPid)
    }
}

/// AgentsToolkit.Domain.Sessions.SessionStop
public struct SessionStop: WireModel {
    public let pid: Int
    public let procStart: Int?
    public let startedAt: Date
    public let sessionId: String?
    public let machineId: String?

    public init(pid: Int, procStart: Int? = nil, startedAt: Date, sessionId: String? = nil, machineId: String? = nil) {
        self.pid = pid
        self.procStart = procStart
        self.startedAt = startedAt
        self.sessionId = sessionId
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case pid
        case procStart
        case startedAt
        case sessionId
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        pid = try container.decode(Int.self, forKey: .pid)
        procStart = try container.decodeIfPresent(Int.self, forKey: .procStart)
        startedAt = try container.decode(Date.self, forKey: .startedAt)
        sessionId = try container.decodeIfPresent(String.self, forKey: .sessionId)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(pid, forKey: .pid)
        try container.encodeIfPresent(procStart, forKey: .procStart)
        try container.encode(startedAt, forKey: .startedAt)
        try container.encodeIfPresent(sessionId, forKey: .sessionId)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Sessions.SessionStopOutcome
public enum SessionStopOutcome: WireModel {
    case notRunning(NotRunning)
    case stopped(Stopped)
    case failed(Failed)

    private enum KindKey: String, CodingKey {
        case kind = "kind"
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: KindKey.self)
        let kind = try container.decode(String.self, forKey: .kind)
        switch kind {
        case "notRunning": self = .notRunning(try NotRunning(from: decoder))
        case "stopped": self = .stopped(try Stopped(from: decoder))
        case "failed": self = .failed(try Failed(from: decoder))
        default:
            throw DecodingError.dataCorruptedError(
                forKey: .kind, in: container, debugDescription: "SessionStopOutcome: unknown kind \(kind)")
        }
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: KindKey.self)
        switch self {
        case .notRunning(let value):
            try container.encode("notRunning", forKey: .kind)
            try value.encode(to: encoder)
        case .stopped(let value):
            try container.encode("stopped", forKey: .kind)
            try value.encode(to: encoder)
        case .failed(let value):
            try container.encode("failed", forKey: .kind)
            try value.encode(to: encoder)
        }
    }
}

extension SessionStopOutcome {
    public struct NotRunning: WireModel {
        public init() {
        }

        public init(from decoder: any Decoder) throws {}

        public func encode(to encoder: any Encoder) throws {
            _ = encoder.container(keyedBy: AnyCodingKey.self)
        }
    }

    public struct Stopped: WireModel {
        public let ended: Int
        public let started: Int

        public init(ended: Int, started: Int) {
            self.ended = ended
            self.started = started
        }

        private enum CodingKeys: String, CodingKey {
            case ended
            case started
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            ended = try container.decode(Int.self, forKey: .ended)
            started = try container.decode(Int.self, forKey: .started)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(ended, forKey: .ended)
            try container.encode(started, forKey: .started)
        }
    }

    public struct Failed: WireModel {
        public let error: String

        public init(error: String) {
            self.error = error
        }

        private enum CodingKeys: String, CodingKey {
            case error
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            error = try container.decode(String.self, forKey: .error)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(error, forKey: .error)
        }
    }
}

/// AgentsToolkit.Domain.Sessions.SessionsQuery
public struct SessionsQuery: WireModel {
    public let detailed: Bool
    public let recentSessions: Int
    public let recentFolders: Int

    public init(detailed: Bool, recentSessions: Int = 5, recentFolders: Int = 8) {
        self.detailed = detailed
        self.recentSessions = recentSessions
        self.recentFolders = recentFolders
    }

    private enum CodingKeys: String, CodingKey {
        case detailed
        case recentSessions
        case recentFolders
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        detailed = try container.decode(Bool.self, forKey: .detailed)
        recentSessions = try container.decode(Int.self, forKey: .recentSessions)
        recentFolders = try container.decode(Int.self, forKey: .recentFolders)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(detailed, forKey: .detailed)
        try container.encode(recentSessions, forKey: .recentSessions)
        try container.encode(recentFolders, forKey: .recentFolders)
    }
}

/// AgentsToolkit.Domain.Sessions.SessionsSnapshot
public struct SessionsSnapshot: WireModel {
    public let sessions: [ActiveSession]
    public let error: String?
    public let usage: [String: AccountUsage]
    public let mainPlan: String?
    public let recent: [RecentSession]
    public let recentFolders: [String]
    public let detailed: Bool
    public let now: Date
    public let installed: [AgentKind]
    public let signedIn: [AgentKind]
    /// This computer's signed-in Claude subscriptions in folders of their own, by id, with their plan ("" unknown).
    public let plans: [String: String]
    /// Each server's part (what it has installed and signed in, its plan), in the order the servers were added.
    public let servers: [ServerScan]

    public init(sessions: [ActiveSession] = [], error: String? = nil, usage: [String: AccountUsage] = [:], mainPlan: String? = nil, recent: [RecentSession] = [], recentFolders: [String] = [], detailed: Bool, now: Date, installed: [AgentKind] = [], signedIn: [AgentKind] = [], plans: [String: String] = [:], servers: [ServerScan] = []) {
        self.sessions = sessions
        self.error = error
        self.usage = usage
        self.mainPlan = mainPlan
        self.recent = recent
        self.recentFolders = recentFolders
        self.detailed = detailed
        self.now = now
        self.installed = installed
        self.signedIn = signedIn
        self.plans = plans
        self.servers = servers
    }

    private enum CodingKeys: String, CodingKey {
        case sessions
        case error
        case usage
        case mainPlan
        case recent
        case recentFolders
        case detailed
        case now
        case installed
        case signedIn
        case plans
        case servers
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        sessions = try container.decodeIfPresent([ActiveSession].self, forKey: .sessions) ?? []
        error = try container.decodeIfPresent(String.self, forKey: .error)
        usage = try container.decodeIfPresent([String: AccountUsage].self, forKey: .usage) ?? [:]
        mainPlan = try container.decodeIfPresent(String.self, forKey: .mainPlan)
        recent = try container.decodeIfPresent([RecentSession].self, forKey: .recent) ?? []
        recentFolders = try container.decodeIfPresent([String].self, forKey: .recentFolders) ?? []
        detailed = try container.decode(Bool.self, forKey: .detailed)
        now = try container.decode(Date.self, forKey: .now)
        installed = try container.decodeIfPresent([AgentKind].self, forKey: .installed) ?? []
        signedIn = try container.decodeIfPresent([AgentKind].self, forKey: .signedIn) ?? []
        plans = try container.decodeIfPresent([String: String].self, forKey: .plans) ?? [:]
        servers = try container.decodeIfPresent([ServerScan].self, forKey: .servers) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(sessions, forKey: .sessions)
        try container.encodeIfPresent(error, forKey: .error)
        try container.encode(usage, forKey: .usage)
        try container.encodeIfPresent(mainPlan, forKey: .mainPlan)
        try container.encode(recent, forKey: .recent)
        try container.encode(recentFolders, forKey: .recentFolders)
        try container.encode(detailed, forKey: .detailed)
        try container.encode(now, forKey: .now)
        try container.encode(installed, forKey: .installed)
        try container.encode(signedIn, forKey: .signedIn)
        try container.encode(plans, forKey: .plans)
        try container.encode(servers, forKey: .servers)
    }
}

/// AgentsToolkit.Domain.Sessions.ServerScan
public struct ServerScan: WireModel {
    public let machineId: String
    public let readAt: Date
    public let installed: [AgentKind]
    public let signedIn: [AgentKind]
    public let mainPlan: String?
    /// The server's signed-in Claude subscriptions in folders of their own (as `SessionsSnapshot.plans`).
    public let plans: [String: String]
    public let error: String?
    public let stale: Bool

    public init(machineId: String, readAt: Date, installed: [AgentKind] = [], signedIn: [AgentKind] = [],
                mainPlan: String? = nil, plans: [String: String] = [:], error: String? = nil, stale: Bool = false) {
        self.machineId = machineId
        self.readAt = readAt
        self.installed = installed
        self.signedIn = signedIn
        self.mainPlan = mainPlan
        self.plans = plans
        self.error = error
        self.stale = stale
    }

    private enum CodingKeys: String, CodingKey {
        case machineId
        case readAt
        case installed
        case signedIn
        case mainPlan
        case plans
        case error
        case stale
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machineId = try container.decode(String.self, forKey: .machineId)
        readAt = try container.decode(Date.self, forKey: .readAt)
        installed = try container.decodeIfPresent([AgentKind].self, forKey: .installed) ?? []
        signedIn = try container.decodeIfPresent([AgentKind].self, forKey: .signedIn) ?? []
        mainPlan = try container.decodeIfPresent(String.self, forKey: .mainPlan)
        plans = try container.decodeIfPresent([String: String].self, forKey: .plans) ?? [:]
        error = try container.decodeIfPresent(String.self, forKey: .error)
        stale = try container.decode(Bool.self, forKey: .stale)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(machineId, forKey: .machineId)
        try container.encode(readAt, forKey: .readAt)
        try container.encode(installed, forKey: .installed)
        try container.encode(signedIn, forKey: .signedIn)
        try container.encodeIfPresent(mainPlan, forKey: .mainPlan)
        try container.encode(plans, forKey: .plans)
        try container.encodeIfPresent(error, forKey: .error)
        try container.encode(stale, forKey: .stale)
    }
}

/// AgentsToolkit.Domain.Sessions.UsageWindow
public struct UsageWindow: WireModel {
    public let window: LimitWindow
    public let group: String?
    public let state: WindowState

    public init(window: LimitWindow, group: String? = nil, state: WindowState) {
        self.window = window
        self.group = group
        self.state = state
    }

    private enum CodingKeys: String, CodingKey {
        case window
        case group
        case state
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        window = try container.decode(LimitWindow.self, forKey: .window)
        group = try container.decodeIfPresent(String.self, forKey: .group)
        state = try container.decode(WindowState.self, forKey: .state)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(window, forKey: .window)
        try container.encodeIfPresent(group, forKey: .group)
        try container.encode(state, forKey: .state)
    }
}

/// AgentsToolkit.Domain.Sessions.WindowState
public struct WindowState: WireModel {
    public let percent: Double
    public let resetsAt: Date?
    public let isReset: Bool

    public init(percent: Double, resetsAt: Date? = nil, isReset: Bool) {
        self.percent = percent
        self.resetsAt = resetsAt
        self.isReset = isReset
    }

    private enum CodingKeys: String, CodingKey {
        case percent
        case resetsAt
        case isReset
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        percent = try container.decode(Double.self, forKey: .percent)
        resetsAt = try container.decodeIfPresent(Date.self, forKey: .resetsAt)
        isReset = try container.decode(Bool.self, forKey: .isReset)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(percent, forKey: .percent)
        try container.encodeIfPresent(resetsAt, forKey: .resetsAt)
        try container.encode(isReset, forKey: .isReset)
    }
}
