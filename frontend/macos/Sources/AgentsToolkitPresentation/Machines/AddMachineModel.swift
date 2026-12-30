import AgentsToolkitProtocol
import Foundation
import Observation

/// The Add machine window's steps, in order (docs/remote-agents/ui.md, Add machine).
public enum AddMachineStep: Int, Sendable, CaseIterable {
    /// Address, port, login and how it signs in.
    case server
    /// The server's host key, shown for the user to confirm.
    case hostKey
    /// The name in the tray, the key the agents' account gets, the agents to install, decision 22's note.
    case access
    /// The probe's findings, a refusal, or a server part there already (decision 20).
    case check
    /// The setup's steps as they run; how it ended.
    case install

    /// The step as the other clients name it (C#'s AddMachineStep member): `add-machine-step:<name>`.
    public var wireName: String {
        switch self {
        case .server: "Server"
        case .hostKey: "HostKey"
        case .access: "Access"
        case .check: "Check"
        case .install: "Install"
        }
    }
}

/// A step in the window's header: its number and name, the current one strong, the done ones checked.
public struct AddStepItem: Sendable, Hashable, Identifiable {
    public let step: AddMachineStep
    public let name: String
    public let isCurrent: Bool
    public let isDone: Bool

    public var id: AddMachineStep { step }
    public var number: String { String(step.rawValue + 1) }
    /// What the header shows of it: its number, or a check mark instead once done, then its name.
    public var shownTexts: [String] { isDone ? [name] : [number, name] }
}

/// An agent the window can install on the server: a check box (`add-machine-agent:<Agent>`).
public struct AgentChoice: Sendable, Hashable, Identifiable {
    public let agent: AgentKind
    public let isChecked: Bool
    /// The agent another flow needs (Add subscription's): ticked and not to be unticked.
    public var isLocked = false

    public var id: String { "add-machine-agent:" + agent.displayName }
    public var isEnabled: Bool { !isLocked }
}

/// Add machine's steps inside another flow (the Add subscription window, docs/remote-agents/ui.md): the host draws the
/// step header, Back on the first step leaves the steps, a set-up server goes on with Next, and the agent the flow is
/// for stays ticked. The Windows client's AddMachineEmbedding.
public struct AddMachineEmbedding {
    /// The agent the new server must get: ticked, and cannot be unticked.
    public let requiredAgent: AgentKind
    /// Back on the Server step: the host's step before it.
    public let leave: @MainActor () -> Void
    /// Next once the server is set up: the server as it was stored.
    public let goOn: @MainActor (Machine) -> Void

    public init(requiredAgent: AgentKind, leave: @escaping @MainActor () -> Void,
                goOn: @escaping @MainActor (Machine) -> Void)
    {
        self.requiredAgent = requiredAgent
        self.leave = leave
        self.goOn = goOn
    }
}

/// The Add machine window (docs/remote-agents/PLAN.md, Setting a machine up; docs/remote-agents/ui.md): a flow of
/// steps — the server and its login, the host key confirmed, the name, the key and the agents with decision 22's note,
/// the probe's findings (a refusal worded with what to do; a server part there already offers decision 20's choice),
/// then the setup's steps with their output, Cancel, and Retry after a failure. The password never enters this model:
/// the view's secure field is read at the probe's call only and cleared when it returns and when the window closes
/// (`attachPassword`). The Windows client's AddMachineViewModel.
@MainActor
@Observable
public final class AddMachineModel {
    public private(set) var texts: Texts
    public internal(set) var step = AddMachineStep.server {
        didSet {
            guard step != oldValue else { return }
            error = nil
            errorDetail = ""
        }
    }

    /// A call is on its way (the host key, the keys, the probe): its text shows and the buttons wait.
    public internal(set) var isBusy = false
    public internal(set) var busyText = ""
    /// The current step's problem, worded with what to do; nil for none.
    public internal(set) var error: String?
    /// The raw text behind `error` (ssh's or the server's words); never prose.
    public internal(set) var errorDetail = ""
    /// The window closes (Close after the run, Cancel before it): the app closes it.
    public var onClose: (() -> Void)?
    /// A server was set up: its machine as stored (the app shows it in Settings › Machines).
    public var onMachineAdded: ((Machine) -> Void)?

    // The server step.
    public var address = ""
    public var portText = "22"
    public var login = ""
    public internal(set) var auth = SetupAuth.password
    public var keyFile = ""
    /// "Enter the password again" after a probe used it (a retry, a step back).
    public internal(set) var passwordAgain = false

    // The host key step.
    public internal(set) var hostKeyType = ""
    public internal(set) var fingerprint = ""
    /// The tray's or the user's known hosts trust this key already: nothing to confirm.
    public internal(set) var hostKeyTrusted = false
    /// The server presented another key at the confirmation: compare again.
    public internal(set) var hostKeyMoved = false

    // The access step.
    public var name = ""
    public internal(set) var keys: [PublicKeyFile] = []
    public internal(set) var keysRead = false
    /// The chosen `.pub` file's path; nil before one is chosen.
    public internal(set) var selectedKey: String?
    var chosenAgents: Set<AgentKind>
    /// The agents may run anything as root without a password (the setup's sudoers rule): off unless ticked.
    /// Packages from the server's repositories they install either way, through the helper.
    public internal(set) var agentsSudo = false

    // The check step.
    /// The probe whose findings show (it opened a session); nil while none does.
    var shownProbe: MachineProbe?
    /// Why the server cannot be set up as it is (the probe's failure); nil for none.
    var refusal: SetupFailure?
    /// Decision 20: the server part there; nil for none (or once Clean first removed it).
    var existing: ExistingInstall?
    /// What the set-up button does with that part; nil for a plain setup.
    var setUpAction: ExistingAction?
    /// The clean of the server part there, through the setup session (Clean first); nil until chosen.
    public internal(set) var clean: CleanMachineModel?
    var setUpAllowed = false
    var session: String?
    var passwordUsed = false

    // The install step.
    public let run: RunModel
    public internal(set) var succeeded = false
    /// The server's name as set up; nil until the setup ended well.
    var setUpName: String?
    /// The server as the setup stored it; nil until the setup ended well.
    var added: Machine?

    let actions: any MachinesActions
    /// The flow the steps run inside; nil for the Add machine window of its own.
    let embedding: AddMachineEmbedding?
    @ObservationIgnored var readPassword: @MainActor () -> String = { "" }
    @ObservationIgnored var clearPassword: @MainActor () -> Void = {}

    /// - Parameters:
    ///   - agentsHere: the agents installed on this computer: the ones the form offers to install, ticked.
    ///   - embedding: the flow the steps run inside; nil for the Add machine window of its own.
    public init(actions: any MachinesActions, texts: Texts, agentsHere: [AgentKind], embedding: AddMachineEmbedding? = nil) {
        self.actions = actions
        self.texts = texts
        self.embedding = embedding
        var chosen: Set<AgentKind> = agentsHere.isEmpty ? [.claude] : Set(agentsHere)
        if let embedding { chosen.insert(embedding.requiredAgent) }
        chosenAgents = chosen
        run = RunModel(texts: texts)
        actions.progress.follow(run)
    }

    public var steps: [AddStepItem] {
        AddMachineStep.allCases.map { item in
            AddStepItem(step: item, name: title(of: item), isCurrent: item == step, isDone: item.rawValue < step.rawValue)
        }
    }

    public var hasError: Bool { error != nil }
    public var hasErrorDetail: Bool { !errorDetail.isEmpty }

    /// Back: to the step before; on the Server step only inside another flow (its step before).
    public var canGoBack: Bool {
        guard !isBusy else { return false }
        switch step {
        case .server: return isEmbedded
        case .install: return false
        default: return true
        }
    }

    /// The steps run inside another flow (`AddMachineEmbedding`), which draws the step header.
    public var isEmbedded: Bool { embedding != nil }
    public var showsStepHeader: Bool { !isEmbedded }

    /// The view's secure field: read only when the probe's login is made, cleared when the probe returns and when the
    /// window closes. Not a property of this model, so the password is never kept here.
    public func attachPassword(read: @escaping @MainActor () -> String, clear: @escaping @MainActor () -> Void) {
        readPassword = read
        clearPassword = clear
    }

    /// The window closed: the setup session ends (its password forgotten), the field is cleared, reports go.
    public func closed() {
        endSession()
        clearPassword()
        actions.progress.stopFollowing(run)
        clean?.detach()
    }

    public func showTexts(_ texts: Texts) {
        self.texts = texts
        run.showTexts(texts)
        clean?.showTexts(texts)
    }

    public func goBack() {
        guard canGoBack else { return }
        if step == .server {
            embedding?.leave()
            return
        }
        step = switch step {
        case .check: .access
        case .access: .hostKey
        default: .server
        }
    }

    public func close() {
        onClose?()
    }

    /// A call's problem: the reason worded, its detail apart.
    func showFailure(_ failure: SetupFailure) {
        error = texts.failureText(failure.reason)
        errorDetail = failure.detail.trimmingCharacters(in: .whitespacesAndNewlines)
    }

    /// A call the backend refused outright: the general failure, the backend's words as the detail.
    func showError(_ thrown: any Error) {
        error = texts.failFailed
        errorDetail = thrown.localizedDescription
    }

    func busy(_ text: String) {
        busyText = text
        isBusy = true
        error = nil
        errorDetail = ""
    }

    /// The setup session of the last probe ends (its password forgotten in the backend).
    func endSession() {
        guard let ending = session else { return }
        session = nil
        actions.endSession(ending)
    }

    private func title(of item: AddMachineStep) -> String {
        switch item {
        case .server: texts.stepServer
        case .hostKey: texts.stepHostKey
        case .access: texts.stepAccess
        case .check: texts.stepCheck
        case .install: texts.stepInstall
        }
    }
}
