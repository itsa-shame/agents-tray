import AgentsToolkitProtocol
import Foundation

/// How much a state wants the user (its colour): nothing, a wait, a look, an action.
public enum StateLevel: Sendable, Hashable {
    case normal
    case busy
    case caution
    case critical

    /// The level as the other clients name it (C#'s StateLevel member): `Normal`, `Busy`, `Caution`, `Critical`.
    public var wireName: String {
        switch self {
        case .normal: "Normal"
        case .busy: "Busy"
        case .caution: "Caution"
        case .critical: "Critical"
        }
    }
}

/// What the screens say about a machine's link (docs/protocol/types.md, MachineConnection): the state in a word, the
/// problem with what to do and when the backend tries again, the address as ssh would name it. This computer is always
/// there. The same rules in the three clients (the Windows client's MachineStates).
public enum MachineStates {
    private static let none = "—"

    /// The table's state column: a dash for this computer, else how the link stands.
    public static func stateText(_ machine: Machine, _ texts: Texts) -> String {
        machine.isLocal ? none : texts.connectionState(machine.connection?.state)
    }

    /// The state's colour in the table: connected normal, connecting busy, unreachable critical, the rest a caution.
    public static func level(_ machine: Machine) -> StateLevel {
        guard !machine.isLocal else { return .normal }
        return switch machine.connection?.state {
        case .connected: .normal
        case .connecting: .busy
        case .unreachable: .critical
        default: .caution
        }
    }

    /// A launch, a sign-in or a call can reach the machine now: this computer, or a connected server.
    public static func isAvailable(_ machine: Machine?) -> Bool {
        guard let machine else { return true }
        return machine.isLocal || machine.connection?.isConnected == true
    }

    /// A server's part of the shared memory in a line (docs/shared-memory/PLAN.md, stage M3): connected with the
    /// store's build, linked while the store does not answer there, not connected, or nothing of it there; with why
    /// the last step failed when one did. A dash for this computer and before the server's first answer.
    public static func memoryText(_ machine: Machine, _ texts: Texts) -> String {
        guard !machine.isLocal, let memory = machine.memory else { return none }
        let text: String
        if memory.connected {
            text = memory.reachable ? Texts.format(texts.machineMemoryConnected, memory.version ?? "?")
                : texts.machineMemoryUnreachable
        } else {
            text = memory.version == nil ? texts.machineMemoryNone : texts.machineMemoryOff
        }
        guard let error = memory.error, !error.isEmpty else { return text }
        return "\(text). \(error)"
    }

    /// The server part is of another build or protocol: Update is what helps.
    public static func needsUpdate(_ machine: Machine) -> Bool {
        machine.connection?.state == .needsUpdate
    }

    /// Why the server is not connected, with what to do and when the backend tries again ("… (tries again at
    /// 12:03:50)"); nil while it is connected or connecting, and for this computer.
    public static func problemText(_ machine: Machine, _ texts: Texts, zone: TimeZone = .current) -> String? {
        guard !machine.isLocal, let connection = machine.connection,
              connection.state != .connected, connection.state != .connecting
        else { return nil }
        let problem = connection.problem ?? (connection.state == .needsUpdate ? .otherBuild : .failed)
        let text = texts.problemText(problem, build: connection.build)
        guard let retry = connection.retryAt else { return text }
        return "\(text) (\(Texts.format(texts.retryAt, clock(retry, zone: zone))))"
    }

    /// What a page about a server says while it is not connected: "build box is not connected: unreachable" and why;
    /// "" while it is available.
    public static func note(_ server: Machine, _ texts: Texts, zone: TimeZone = .current) -> String {
        guard !isAvailable(server) else { return "" }
        let note = unavailableText(server, texts)
        return problemText(server, texts, zone: zone).map { "\(note). \($0)" } ?? note
    }

    /// The short reason a server's tile is unavailable, for "New agent"'s tooltip: "build box is not connected:
    /// unreachable".
    public static func unavailableText(_ machine: Machine, _ texts: Texts) -> String {
        Texts.format(texts.machineNotConnected, machine.name, texts.connectionState(machine.connection?.state))
    }

    /// The address as ssh names it: `user@host`, with `:port` when it is not 22; empty for none.
    public static func address(_ endpoint: SshEndpoint?) -> String {
        guard let endpoint else { return "" }
        let host = endpoint.address.contains(":") ? "[\(endpoint.address)]" : endpoint.address
        let port = endpoint.port == SshEndpoint.defaultPort ? "" : ":\(endpoint.port)"
        return "\(endpoint.user)@\(host)\(port)"
    }

    /// The time of day in the user's zone, as a clock shows it.
    public static func clock(_ date: Date, zone: TimeZone) -> String {
        var calendar = Calendar(identifier: .gregorian)
        calendar.timeZone = zone
        let parts = calendar.dateComponents([.hour, .minute, .second], from: date)
        return String(format: "%02d:%02d:%02d", parts.hour ?? 0, parts.minute ?? 0, parts.second ?? 0)
    }
}
