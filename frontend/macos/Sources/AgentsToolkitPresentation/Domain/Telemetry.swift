import AgentsToolkitProtocol
import Foundation

/// Something an agent reports to its maker that the tray turns off at launch (C#'s TelemetrySwitch): a variable set to
/// 1, or a configuration key passed as `-c key=false`. The backend's run applies them; the client shows and drafts the
/// choices (AppConfig.telemetry: the switches left on; every other one is off, so telemetry is off by default).
public struct TelemetrySwitch: Equatable, Sendable {
    public let id: String
    public let agent: AgentKind
    public let variable: String?
    public let configKey: String?

    /// What the agent receives, for the page: DISABLE_TELEMETRY=1 or -c analytics.enabled=false.
    public var setting: String {
        if let variable { return "\(variable)=1" }
        return "-c \(configKey ?? "")=false"
    }

    /// The text naming what it turns off: Telemetry + the id in Pascal case.
    public var labelKey: String {
        "Telemetry" + id.split(separator: "-").map { $0.prefix(1).uppercased() + $0.dropFirst().lowercased() }.joined()
    }
}

/// The telemetry the tray can turn off, per agent (C#'s TelemetrySwitches, TelemetryChoices). The Antigravity CLI keeps
/// its choice with the account, so it has none here.
public enum TelemetrySwitches {
    public static let claudeTelemetry = TelemetrySwitch(id: "claude-telemetry", agent: .claude,
                                                        variable: "DISABLE_TELEMETRY", configKey: nil)
    public static let claudeErrorReports = TelemetrySwitch(id: "claude-error-reports", agent: .claude,
                                                           variable: "DISABLE_ERROR_REPORTING", configKey: nil)
    public static let codexAnalytics = TelemetrySwitch(id: "codex-analytics", agent: .codex, variable: nil,
                                                       configKey: "analytics.enabled")

    public static let all = [claudeTelemetry, claudeErrorReports, codexAnalytics]

    public static func of(_ agent: AgentKind) -> [TelemetrySwitch] {
        all.filter { $0.agent == agent }
    }

    public static func find(_ id: String) -> TelemetrySwitch? {
        all.first { $0.id == id }
    }

    /// The known ids, once, sorted.
    public static func create(_ allowed: [String]) -> [String] {
        let known = Set(all.map(\.id))
        return Array(Set(allowed.filter { known.contains($0) })).sorted()
    }

    public static func isOff(_ allowed: [String], _ item: TelemetrySwitch) -> Bool {
        !allowed.contains(item.id)
    }

    /// The choices with `item` off (true) or left on (false).
    public static func with(_ allowed: [String], _ item: TelemetrySwitch, off: Bool) -> [String] {
        off ? create(allowed.filter { $0 != item.id }) : create(allowed + [item.id])
    }

    public static func equal(_ first: [String], _ second: [String]) -> Bool {
        create(first) == create(second)
    }
}
