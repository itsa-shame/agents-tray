import AgentsTrayProtocol
import Foundation

/// The texts of the Add subscription window (docs/remote-agents/ui.md, Add subscription; the Windows client's
/// Texts.Subscriptions.cs): its steps, the machine choice, the agent's install, the subscription's forms and the waits. A
/// place ("on this computer", "on build box") is a text of its own, so a sentence reads the same in both languages.
extension Texts {
    // The steps (Add machine's own come from Texts+Machines).
    public var stepMachine: String { text("StepMachine") }
    public var stepAgent: String { text("StepAgent") }
    public var stepSubscription: String { text("StepSubscription") }

    // The machine step.
    public var machineStepHelp: String { text("MachineStepHelp") }
    public var newServerOption: String { text("NewServerOption") }
    public var newServerNote: String { text("NewServerNote") }
    public var agentThere: String { text("AgentThere") }
    public var agentMissing: String { text("AgentMissing") }
    public var readingMachine: String { text("ReadingMachine") }
    public var onThisComputer: String { text("OnThisComputer") }
    public var onMachine: String { text("OnMachine") }
    public var agentRequiredNote: String { text("AgentRequiredNote") }

    // The agent's install.
    public var installAgentIntro: String { text("InstallAgentIntro") }
    public var readingInstallMethods: String { text("ReadingInstallMethods") }
    public var waitingForInstall: String { text("WaitingForInstall") }
    public var installMethodsFailed: String { text("InstallMethodsFailed") }
    public var installNoMethod: String { text("InstallNoMethod") }

    // The subscription.
    public var tokenOnServerNote: String { text("TokenOnServerNote") }
    public var signInIntro: String { text("SignInIntro") }
    public var signInNameHelp: String { text("SignInNameHelp") }
    public var waitingForSignIn: String { text("WaitingForSignIn") }
    public var signedInDone: String { text("SignedInDone") }
    public var waitingForMachine: String { text("WaitingForMachine") }

    /// The window's title and the menus' tooltip for an agent: "Add Codex subscription".
    public func addSubscriptionFor(_ agent: AgentKind) -> String {
        switch agent {
        case .claude: addClaudeSubscription
        case .antigravity: addAntigravitySubscription
        default: addCodexSubscription
        }
    }
}
