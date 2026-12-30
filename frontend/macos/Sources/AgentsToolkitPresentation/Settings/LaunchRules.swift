import AgentsToolkitProtocol
import Foundation

/// How a documented flag takes its value.
public enum FlagKind: Sendable {
    case `switch`, value, choice, optional
}

/// A flag an agent documents for interactive sessions.
public struct FlagSpec: Sendable, Hashable {
    public let flag: String
    public let kind: FlagKind
    public let choices: [String]
    public let dangerous: Bool

    /// The text key of its help: "Flag" + agent + the flag in Pascal case.
    public func helpKey(_ agent: AgentKind) -> String { "Flag" + agent.displayName + LaunchRules.pascal(flag) }
}

public enum LaunchProblemKind: Sendable {
    case nameEmpty, nameTaken, flagInvalid, flagReserved, valueMissing, valueNotTaken, valueNotAChoice, valueUnsafe
    case variableInvalid, variableReserved, variableUnsafe
}

public struct LaunchProblem: Sendable, Hashable {
    public let kind: LaunchProblemKind
    public let index: Int
    public let subject: String
}

/// What the configuration editor checks while it types, and the command line a configuration adds (C#'s
/// LaunchConfigRules over KnownFlags).
public enum LaunchRules {
    public static let maxValueLength = 1024
    private static let shellCharacters = Set("\"&|<>^%!")

    public static func find(_ agent: AgentKind, _ flag: String) -> FlagSpec? {
        LaunchData.flags(agent).first { $0.flag == flag }
    }

    public static func check(_ agent: AgentKind, _ config: LaunchConfig, others: [LaunchConfig]) -> [LaunchProblem] {
        var problems: [LaunchProblem] = []
        let name = config.name.trimmingCharacters(in: .whitespaces)
        if name.isEmpty {
            problems.append(LaunchProblem(kind: .nameEmpty, index: -1, subject: ""))
        } else if others.contains(where: {
            $0.id != config.id && $0.name.trimmingCharacters(in: .whitespaces).caseInsensitiveCompare(name) == .orderedSame
        }) {
            problems.append(LaunchProblem(kind: .nameTaken, index: -1, subject: name))
        }
        for (index, argument) in config.arguments.enumerated() {
            if let kind = checkArgument(agent, argument) {
                problems.append(LaunchProblem(kind: kind, index: index, subject: argument.flag))
            }
        }
        for (index, variable) in config.environment.enumerated() {
            if let kind = checkVariable(variable) {
                problems.append(LaunchProblem(kind: kind, index: index, subject: variable.name))
            }
        }
        return problems
    }

    public static func arguments(_ agent: AgentKind, _ config: LaunchConfig) -> [String] {
        config.arguments.flatMap { argument -> [String] in
            guard let value = argument.value, !value.isEmpty else { return [argument.flag] }
            let trimmed = value.trimmingCharacters(in: .whitespaces)
            return find(agent, argument.flag)?.kind == .optional ? ["\(argument.flag)=\(trimmed)"] : [argument.flag, trimmed]
        }
    }

    public static func preview(_ agent: AgentKind, _ config: LaunchConfig) -> String {
        ([commandName(agent)] + arguments(agent, config).map { $0.contains(" ") ? "\"\($0)\"" : $0 }).joined(separator: " ")
    }

    public static func commandName(_ agent: AgentKind) -> String {
        switch agent {
        case .codex: "codex"
        case .antigravity: "agy"
        default: "claude"
        }
    }

    public static func pascal(_ name: String) -> String {
        name.split(whereSeparator: { $0 == "-" || $0 == "_" })
            .map { $0.prefix(1).uppercased() + $0.dropFirst().lowercased() }
            .joined()
    }

    private static func checkArgument(_ agent: AgentKind, _ argument: LaunchArgument) -> LaunchProblemKind? {
        guard argument.flag.range(of: "^--?[A-Za-z0-9][A-Za-z0-9_-]*$", options: .regularExpression) != nil else {
            return .flagInvalid
        }
        if LaunchData.reservedFlags(agent).contains(argument.flag) { return .flagReserved }
        let spec = find(agent, argument.flag)
        let value = argument.value?.trimmingCharacters(in: .whitespaces) ?? ""
        switch spec?.kind {
        case .switch? where !value.isEmpty: return .valueNotTaken
        case .value? where value.isEmpty, .choice? where value.isEmpty: return .valueMissing
        case .choice? where !(spec?.choices.contains(value) ?? false): return .valueNotAChoice
        default: return isSafe(value, forCommandLine: true) ? nil : .valueUnsafe
        }
    }

    private static func checkVariable(_ variable: EnvVariable) -> LaunchProblemKind? {
        guard variable.name.range(of: "^[A-Za-z_][A-Za-z0-9_]{0,63}$", options: .regularExpression) != nil else {
            return .variableInvalid
        }
        if LaunchData.reservedVariables.contains(variable.name.uppercased()) { return .variableReserved }
        return isSafe(variable.value, forCommandLine: false) ? nil : .variableUnsafe
    }

    private static func isSafe(_ value: String, forCommandLine: Bool) -> Bool {
        value.count <= maxValueLength && !value.unicodeScalars.contains { CharacterSet.controlCharacters.contains($0) }
            && (!forCommandLine || !value.contains { shellCharacters.contains($0) })
    }
}

extension AgentLaunchConfigs {
    public func adding(_ config: LaunchConfig) -> AgentLaunchConfigs {
        AgentLaunchConfigs(items: items + [config], defaultId: defaultId, subscriptions: subscriptions,
                           machineId: machineId)
    }

    public func replacing(_ config: LaunchConfig) -> AgentLaunchConfigs {
        AgentLaunchConfigs(items: items.map { $0.id == config.id ? config : $0 }, defaultId: defaultId,
                           subscriptions: subscriptions, machineId: machineId)
    }

    public func removing(_ id: String) -> AgentLaunchConfigs {
        AgentLaunchConfigs(items: items.filter { $0.id != id }, defaultId: defaultId == id ? nil : defaultId,
                           subscriptions: subscriptions.filter { $0.value != id }, machineId: machineId)
    }

    public func withDefault(_ id: String?) -> AgentLaunchConfigs {
        AgentLaunchConfigs(items: items, defaultId: find(id)?.id, subscriptions: subscriptions, machineId: machineId)
    }

    public func withSubscription(_ accountId: String, choice: String?) -> AgentLaunchConfigs {
        var chosen = subscriptions.filter { $0.key != accountId }
        if let choice, choice == Self.noneChoice || find(choice) != nil { chosen[accountId] = choice }
        return AgentLaunchConfigs(items: items, defaultId: defaultId, subscriptions: chosen, machineId: machineId)
    }

    /// A new configuration's id from its name: a lowercase slug, numbered when taken.
    public static func newId(_ name: String, taken: [String]) -> String {
        let mapped = String(name.lowercased().map { ("a"..."z").contains($0) || ("0"..."9").contains($0) ? $0 : "-" })
        var slug = mapped.replacingOccurrences(of: "-+", with: "-", options: .regularExpression)
            .trimmingCharacters(in: CharacterSet(charactersIn: "-"))
        if slug.isEmpty {
            slug = "config"
        } else {
            slug = String(slug.prefix(28))
            while slug.hasSuffix("-") { slug.removeLast() }
        }
        var id = slug
        var n = 2
        while taken.contains(id) {
            id = "\(slug)-\(n)"
            n += 1
        }
        return id
    }
}

extension Dictionary where Key == AgentKind, Value == AgentLaunchConfigs {
    public func with(_ agent: AgentKind, _ configs: AgentLaunchConfigs) -> [AgentKind: AgentLaunchConfigs] {
        var copy = self
        copy[agent] = configs
        return copy
    }
}

/// A variable the tray sets itself for a session, and when.
public struct TrayVariable: Sendable, Hashable {
    public enum When: Sendable { case otherSubscription, always, frozen, browserProfile }

    public let name: String
    public let value: String
    public let when: When

    public var helpKey: String { "TrayVariable" + LaunchRules.pascal(name) }

    public static func of(_ agent: AgentKind, codexHomeExample: String) -> [TrayVariable] {
        switch agent {
        case .codex:
            [TrayVariable(name: "CODEX_HOME", value: codexHomeExample, when: .otherSubscription)]
        case .antigravity:
            [TrayVariable(name: "SSH_CONNECTION", value: "127.0.0.1 0 127.0.0.1 22", when: .otherSubscription),
             TrayVariable(name: "AGY_CLI_DISABLE_AUTO_UPDATE", value: "true", when: .frozen)]
        default:
            [TrayVariable(name: "CLAUDE_CONFIG_DIR", value: "<subscription folder>", when: .otherSubscription),
             TrayVariable(name: "CLAUDE_CODE_ENABLE_CFC", value: "1", when: .browserProfile),
             TrayVariable(name: "AGENTS_TOOLKIT_ACCOUNT", value: "<subscription>", when: .always)]
        }
    }
}

extension Texts {
    public func agentDefault(_ configName: String?) -> String {
        configName.map { Texts.format(agentDefaultChoice, $0) } ?? agentDefaultNone
    }

    public func flagHelp(_ agent: AgentKind, _ flag: FlagSpec) -> String { text(flag.helpKey(agent)) }

    public func envHelp(_ name: String) -> String { text("Env" + LaunchRules.pascal(name)) }

    public func trayVariableHelp(_ variable: TrayVariable) -> String {
        let when = switch variable.when {
        case .otherSubscription: trayVariableWhenOtherSubscription
        case .frozen: trayVariableWhenFrozen
        case .always: trayVariableWhenAlways
        case .browserProfile: trayVariableWhenBrowserProfile
        }
        return "\(text(variable.helpKey)) (\(when))"
    }

    public func problemText(_ problem: LaunchProblem) -> String {
        let pattern = switch problem.kind {
        case .nameEmpty: problemNameEmpty
        case .nameTaken: problemNameTaken
        case .flagInvalid: problemFlagInvalid
        case .flagReserved: problemFlagReserved
        case .valueMissing: problemValueMissing
        case .valueNotTaken: problemValueNotTaken
        case .valueNotAChoice: problemValueNotAChoice
        case .valueUnsafe: problemValueUnsafe
        case .variableInvalid: problemVariableInvalid
        case .variableReserved: problemVariableReserved
        case .variableUnsafe: problemVariableUnsafe
        }
        return Texts.format(pattern, problem.subject)
    }
}
