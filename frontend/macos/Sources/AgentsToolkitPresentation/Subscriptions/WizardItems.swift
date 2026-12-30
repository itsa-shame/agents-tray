import AgentsToolkitProtocol
import Foundation

/// The Add subscription window's steps, in order (docs/remote-agents/ui.md, Add subscription). A path shows some of
/// them: the machine, then the agent's install where it is missing, or Add machine's five steps for a new server, then
/// the subscription. The raw value is the step's name in the other clients (`add-subscription-step:<name>`).
public enum AddSubscriptionStep: String, Sendable, CaseIterable {
    case machine = "Machine"
    case agent = "Agent"
    case server = "Server"
    case hostKey = "HostKey"
    case access = "Access"
    case check = "Check"
    case install = "Install"
    case subscription = "Subscription"

    /// Add machine's step as this window's.
    init(_ step: AddMachineStep) {
        self = switch step {
        case .server: .server
        case .hostKey: .hostKey
        case .access: .access
        case .check: .check
        case .install: .install
        }
    }
}

/// What the Subscription step shows for the agent on the chosen machine.
public enum SubscriptionForm: Sendable {
    /// The machine is not ready yet (a server connecting, its scan not read): a wait.
    case waiting
    /// Claude, or Codex or Antigravity signed in there: another subscription with a folder of its own.
    case folder
    /// Codex or Antigravity not signed in there: the main subscription's sign-in in a terminal.
    case signIn
    /// A subscription of this computer was added: its browser profile (docs/chrome-profiles/PLAN.md).
    case browser
}

/// A step in the window's header: its place on the path and name, the current one strong, the done ones checked.
public struct WizardStepItem: Sendable, Hashable, Identifiable {
    public let step: AddSubscriptionStep
    public let position: Int
    public let name: String
    public let isCurrent: Bool
    public let isDone: Bool

    public var id: AddSubscriptionStep { step }
    public var number: String { String(position) }
    public var isAhead: Bool { !isCurrent && !isDone }
    /// What the header shows of it: its number, or a check mark instead once done, then its name.
    public var shownTexts: [String] { isDone ? [name] : [number, name] }
    /// The control id: `add-subscription-step:Machine`.
    public var controlId: String { "add-subscription-step:" + step.rawValue }
}

/// A machine the Machine step offers: this computer, a stored server, or a new server; a server that is not connected
/// cannot be chosen and says why.
public struct MachineOption: Sendable, Hashable, Identifiable {
    /// The value of "A new server…": never a machine's id (an id has no "+").
    public static let newServer = "+new"

    /// The machine's id (`local` for this computer), or `newServer`.
    public let value: String
    public let text: String
    /// Under the name: whether the agent is there, why the server cannot be chosen, what a new one gets.
    public let detail: String
    public let isChecked: Bool
    public let isEnabled: Bool

    public var id: String { value }
    /// The control id: `add-subscription-machine:<id>`, or `add-subscription-new-server`.
    public var controlId: String {
        value == Self.newServer ? "add-subscription-new-server" : "add-subscription-machine:" + value
    }
}

/// A method the Install step offers to install the agent with; the first one is the agent's own installer.
public struct InstallMethodOption: Sendable, Hashable, Identifiable {
    public let method: InstallMethod
    public let text: String
    public let isChecked: Bool

    public var id: InstallMethod { method }
    /// The control id: `add-subscription-method:Native` (C#'s InstallMethod member name).
    public var controlId: String {
        "add-subscription-method:" + method.rawValue.prefix(1).uppercased() + method.rawValue.dropFirst()
    }
}
