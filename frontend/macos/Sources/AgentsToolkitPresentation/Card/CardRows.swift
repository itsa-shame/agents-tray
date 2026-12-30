import AgentsToolkitProtocol
import Foundation

/// Turns sessions, subscriptions and usage into the texts and values the card shows.
public enum CardRows {
    public static let contextWarnPercent = 80
    public static let limitCautionPercent = 80.0
    public static let limitCriticalPercent = 95.0
    private static let separator = " · "

    /// - Parameter showAgent: name the agent (more than one is installed).
    /// - Parameter folders: the folder mappings: a server's session says what its folder's copy is doing (FolderMark).
    /// - Parameter machineName: a server's name: the row's first detail and its mark; "" for this computer.
    public static func session(_ session: ActiveSession, texts: Texts, accounts: AccountsState, showAgent: Bool,
                               now: Date = Date(), folders: [FolderState] = [], machineName: String = "")
        -> SessionRow
    {
        let mapping = FolderMark.mapping(machineId: session.machineId, serverFolder: session.cwd, in: folders)
        var parts: [String] = []
        if !machineName.isEmpty { parts.append(machineName) }
        // Right after the server (U19): the details end in "…" on a narrow card, and this one asks for something.
        if let mark = mapping.flatMap(FolderMark.of) { parts.append(texts.folderMark(mark)) }
        if showAgent { parts.append(session.agent.displayName) }
        if let used = session.usedTokens, let window = session.windowTokens {
            parts.append(Texts.format(texts.tokensOf, Formatting.tokens(used), Formatting.tokens(window)))
        } else {
            parts.append(texts.noContext)
        }
        parts.append(statusText(session, texts))
        parts.append(session.folderName)
        if accounts.of(session.agent).count > 1,
           let account = accounts.find(machineId: session.machineId, id: session.accountId),
           account.agent == session.agent
        {
            parts.append(texts.accountName(account))
        }
        // "detached" stays last (U19), after the subscription's name too.
        if session.isDetached { parts.append(texts.detached) }
        if session.isHeadless { parts.append(texts.headless) }

        let percent = session.contextPercent
        var row = SessionRow(
            pid: session.pid, procStart: session.procStart, startedAt: session.startedAt, sessionId: session.sessionId,
            title: session.title, details: parts.filter { !$0.isEmpty }.joined(separator: separator),
            working: session.working, hasPercent: percent != nil, percent: Double(percent ?? 0),
            percentText: percent.map { Formatting.percent(Double($0)) } ?? "—",
            warn: (percent ?? 0) >= contextWarnPercent, cwd: session.cwd)
        row.agent = session.agent
        row.machineId = session.machineId
        row.waiting = session.status == .waiting
        row.detached = session.isDetached
        row.headless = session.isHeadless
        row.machineName = machineName
        row.localFolder = mapping?.localFolder
        row.hasConflicts = FolderMark.needsResolving(mapping)
        row.tip = SessionTips.active(session, texts: texts, accounts: accounts, now: now)
        return row
    }

    /// A subscription of any agent.
    /// - Parameter planLabel: Claude's main plan from its credentials, a Codex or Antigravity one as the agent reports it.
    /// - Parameter machineName: a server's name, after the plan and in the tooltip; "" for this computer.
    public static func account(_ account: Account, planLabel: String?, usage: AccountUsage?, isDefault: Bool,
                               texts: Texts, now: Date, showAgent: Bool, machineName: String = "") -> AccountRow
    {
        let plan = planLabel ?? ""
        let limits = limits(usage, texts: texts, now: now)
        let shownPlan = [showAgent ? account.agent.displayName : "", plan, machineName]
            .filter { !$0.isEmpty }.joined(separator: separator)
        let noData: String? = limits.isEmpty ? (account.agent == .antigravity ? texts.noAgyDataYet : texts.noUsageYet) : nil
        var row = AccountRow(
            id: account.id, name: texts.accountName(account), plan: shownPlan, isDefault: isDefault,
            canRemove: !account.isMain, limits: limits, noDataText: noData,
            updatedText: usage.map { Texts.format(texts.updatedAgo, Formatting.duration(from: $0.observedAt, to: now, texts)) } ?? "")
        row.agent = account.agent
        row.hasFolder = account.hasFolder
        row.isMaster = account.isMaster
        row.sharedMemory = account.sharedMemory
        row.sharedToolkit = account.sharedToolkit
        row.machineId = account.machineId
        row.planName = plan
        row.machineName = machineName
        row.machineTip = machineName.isEmpty ? "" : Texts.format(texts.machineTip, machineName)
        return row
    }

    /// - Parameter places: a server's session: its server's name first, the local folder its copy is of (U20).
    public static func recent(_ recent: RecentSession, texts: Texts, now: Date, showAgent: Bool, pinned: Bool,
                              accounts: AccountsState? = nil, places: RecentPlaces = .none)
        -> RecentRow
    {
        let machineName = places.machineName(recent.machineId)
        let mapping = places.mappingOf(recent)
        var parts: [String] = []
        if !machineName.isEmpty { parts.append(machineName) }
        if showAgent { parts.append(recent.agent.displayName) }
        parts.append(mapping.map { folderName(of: $0.localFolder) } ?? recent.folderName)
        parts.append(Texts.format(texts.ago, Formatting.duration(from: recent.lastActivity, to: now, texts)))
        var row = RecentRow(sessionId: recent.sessionId, title: recent.title, details: parts.joined(separator: separator),
                            cwd: recent.cwd)
        row.agent = recent.agent
        row.machineId = recent.machineId
        row.accountId = recent.accountId
        row.lastActivity = recent.lastActivity
        row.isPinned = pinned
        row.localFolder = mapping?.localFolder
        row.tip = SessionTips.recent(recent, texts: texts, now: now, accounts: accounts)
        return row
    }

    private static func statusText(_ session: ActiveSession, _ texts: Texts) -> String {
        switch session.status {
        case .busy: texts.working
        case .waiting: texts.waiting
        case .unknown where session.agent != .claude: texts.running
        default: texts.idle
        }
    }

    private static func limits(_ usage: AccountUsage?, texts: Texts, now: Date) -> [LimitRow] {
        guard let usage else { return [] }

        var previousGroup: String?
        return usage.windows.map { window in
            let label = switch window.window {
            case .fiveHour: texts.fiveHourLimit
            case .monthly: texts.monthlyLimit
            default: texts.weeklyLimit
            }
            var row = limit(label, window.state, texts: texts, now: now)
            row.group = window.group
            row.window = window.window
            row.showGroup = window.group != nil && window.group != previousGroup
            previousGroup = window.group
            return row
        }
    }

    private static func limit(_ label: String, _ state: WindowState, texts: Texts, now: Date) -> LimitRow {
        let left = state.resetsAt.map { Formatting.duration(from: now, to: $0, texts) }
        let reset = state.isReset ? texts.windowReset : left.map { Texts.format(texts.resetsIn, $0) } ?? ""
        let level: LimitLevel = state.percent >= limitCriticalPercent ? .critical
            : state.percent >= limitCautionPercent ? .caution : .normal
        var row = LimitRow(label: label, percent: min(max(state.percent, 0), 100),
                           percentText: Formatting.percent(state.percent), resetText: reset, level: level)
        row.resetShort = state.isReset ? texts.windowReset : left ?? ""
        return row
    }
}
