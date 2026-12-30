import AgentsToolkitProtocol
import Foundation

/// A session row's hover tip: the full title, agent · subscription · state, the context, prompts (recent sessions),
/// model and time, the folder; as lines of text for the system's tooltip.
public enum SessionTips {
    public static let maxPromptLength = 300
    private static let separator = " · "

    public static func active(_ session: ActiveSession, texts: Texts, accounts: AccountsState, now: Date) -> String {
        let state = switch session.status {
        case .busy: texts.working
        case .waiting: texts.waiting
        case .unknown where session.agent != .claude: texts.running
        default: texts.idle
        }
        let who = self.who(session.agent, session.machineId, session.accountId, accounts, texts) + [state]
        return tip(texts, title: session.title, who: who, percent: session.contextPercent, used: session.usedTokens,
                   window: session.windowTokens, prompts: [], model: session.model,
                   time: (texts.tooltipStarted, when(session.startedAt, texts, now)), folder: session.cwd)
    }

    public static func recent(_ session: RecentSession, texts: Texts, now: Date, accounts: AccountsState?) -> String {
        let prompts = session.promptText.split(separator: "\n").map { cut(String($0)) }.filter { !$0.isEmpty }
        return tip(texts, title: session.title, who: who(session.agent, session.machineId, session.accountId, accounts, texts),
                   percent: session.contextPercent, used: session.usedTokens, window: session.windowTokens,
                   prompts: prompts, model: session.model,
                   time: (texts.tooltipLastActive, when(session.lastActivity, texts, now)), folder: session.cwd)
    }

    private static func tip(_ texts: Texts, title: String, who: [String], percent: Int?, used: Int?, window: Int?,
                            prompts: [String], model: String?, time: (String, String), folder: String) -> String
    {
        let tokens = used.flatMap { used in window.map { Texts.format(texts.tokensOf, Formatting.tokens(used), Formatting.tokens($0)) } } ?? ""
        let context = percent.map { [Formatting.percent(Double($0)), tokens].filter { !$0.isEmpty }.joined(separator: separator) }
            ?? texts.noContext
        var lines = [title, who.joined(separator: separator), "\(texts.tooltipContext) \(context)"]
        if !prompts.isEmpty {
            lines.append(texts.tooltipPrompts)
            lines.append(contentsOf: prompts.map { "• " + $0 })
        }
        if let model, !model.trimmingCharacters(in: .whitespaces).isEmpty { lines.append("\(texts.tooltipModel) \(model)") }
        lines.append("\(time.0) \(time.1)")
        lines.append(folder)
        return lines.joined(separator: "\n")
    }

    private static func who(_ agent: AgentKind, _ machineId: String?, _ accountId: String?, _ accounts: AccountsState?,
                            _ texts: Texts) -> [String]
    {
        var who = [agent.displayName]
        if let accountId, let account = accounts?.find(machineId: machineId, id: accountId), account.agent == agent {
            who.append(texts.accountName(account))
        }
        return who
    }

    private static func when(_ time: Date, _ texts: Texts, _ now: Date) -> String {
        let formatter = DateFormatter()
        formatter.locale = Locale(identifier: "en_US_POSIX")
        formatter.dateFormat = "yyyy-MM-dd HH:mm"
        return formatter.string(from: time) + separator + Texts.format(texts.ago, Formatting.duration(from: time, to: now, texts))
    }

    private static func cut(_ prompt: String) -> String {
        let line = prompt.split(whereSeparator: \.isWhitespace).joined(separator: " ")
        return line.count > maxPromptLength ? String(line.prefix(maxPromptLength)) + "…" : line
    }
}
