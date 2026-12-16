import AgentsTrayProtocol
import Foundation
import Observation

/// The Add subscription window (docs/remote-agents/ui.md, Add subscription), opened for one agent from the card's "+" or
/// the tray menu: the machine (this computer, a stored server, a new server), then the agent's install where it is
/// missing, or Add machine's steps for a new server (its own model, embedded), then the subscription there — another
/// folder, or the main subscription's sign-in. The app gives it the machines
/// and every scan (`show`); the waits (an install, a sign-in, a server connecting) end when they show what was waited
/// for. The Windows client's AddSubscriptionViewModel.
@MainActor
@Observable
public final class AddSubscriptionModel {
    public let agent: AgentKind
    public private(set) var texts: Texts
    /// The step's problem, worded; nil for none.
    public internal(set) var error: String?
    /// The raw text behind `error` (the backend's words); never prose.
    public internal(set) var errorDetail = ""
    /// The window closes: Cancel, Close, a subscription added.
    public var onClose: (() -> Void)?

    var page = AddSubscriptionStep.machine {
        didSet {
            guard page != oldValue else { return }
            error = nil
            errorDetail = ""
            // A form belongs to its visit of the subscription step: the next one decides afresh.
            if page != .subscription { form = .waiting }
        }
    }

    var route = Route.direct
    var facts = MachineFacts.none

    // The machine step.
    var choice = MachineIds.local
    var chosenByPerson = false
    /// A new server's steps while they run (Add machine's model, embedded); nil before and after.
    public internal(set) var server: AddMachineModel?
    /// The server this window set up, as its setup stored it (named before the machines list it).
    var setUp: Machine?
    /// The machine the subscription is for once the machine step is left: nil for this computer.
    var target: String?

    // The agent's install.
    var methods: [InstallMethod]?
    var method: InstallMethod?
    var plans: [InstallMethod: SwitchPlan] = [:]
    var planning: Set<InstallMethod> = []
    var installStarted = false

    // The subscription.
    public internal(set) var form = SubscriptionForm.waiting
    public var folderName = ""
    public internal(set) var seeds: [(item: SeedItem, text: String, chosen: Bool)] = []
    var seedsRead = false
    /// What the folder's form has besides the master's items: sources and Connect to common memory.
    public let extras = NewFolderExtras()
    public internal(set) var folderError: String?
    public internal(set) var addBusy = false
    /// The sign-in was seen.
    public internal(set) var signedIn = false
    /// The name the main subscription gets in the tray before its sign-in starts; "" keeps the one it has ("Main" on a
    /// machine where it was never renamed).
    public var signInName = "" { didSet { if signInName != oldValue { signInError = nil } } }
    /// Why the name was refused (taken, too long); nil otherwise.
    public internal(set) var signInError: String?
    var signInStarted = false

    // The added subscription's browser profile (AddSubscriptionModel+Browser).
    /// The subscription just added here and the name it was given.
    var addedId = ""
    var addedName = ""
    public internal(set) var browsers = BrowserInventory.none
    var browsersRead = false
    public internal(set) var browserProfile: BrowserProfile?
    public internal(set) var creatingBrowserProfile = false

    let actions: any CardActions
    let api: BackendAPI
    let newServer: @MainActor (AddMachineEmbedding) -> AddMachineModel
    let defaultFolder: @MainActor () -> String

    /// - Parameters:
    ///   - newServer: makes Add machine's model for a new server's steps inside this window.
    ///   - defaultFolder: where a new folder subscription's sign-in starts (the settings' default folder).
    public init(agent: AgentKind, actions: any CardActions, api: BackendAPI, texts: Texts,
                newServer: @escaping @MainActor (AddMachineEmbedding) -> AddMachineModel,
                defaultFolder: @escaping @MainActor () -> String)
    {
        self.agent = agent
        self.actions = actions
        self.api = api
        self.texts = texts
        self.newServer = newServer
        self.defaultFolder = defaultFolder
        extras.preview = { [weak self] agent, sources in await self?.previewSources(agent, sources) }
    }

    public var agentName: String { agent.displayName }

    /// The window's title: "Add Codex subscription".
    public var title: String { texts.addSubscriptionFor(agent) }

    /// The step shown: Add machine's own while its steps run.
    public var step: AddSubscriptionStep {
        if page == .server, let server { return AddSubscriptionStep(server.step) }
        return page
    }

    public var isMachineStep: Bool { page == .machine }
    public var isAgentStep: Bool { page == .agent }
    public var isServerSteps: Bool { page == .server }
    public var isSubscriptionStep: Bool { page == .subscription }

    /// The path's steps with the current one; on the machine step, the path the choice would take.
    public var steps: [WizardStepItem] {
        let path = Self.path(isMachineStep ? routeOf(currentChoice) : route)
        let at = path.firstIndex(of: step) ?? 0
        return path.enumerated().map { index, item in
            WizardStepItem(step: item, position: index + 1, name: title(of: item), isCurrent: index == at,
                           isDone: index < at)
        }
    }

    /// A wait or a call on its way: its text shows with a ring; "" for none.
    public var busyText: String {
        if isAgentStep { return installBusyText }
        if isSubscriptionStep { return formBusyText }
        return ""
    }

    public var isBusy: Bool { !busyText.isEmpty }

    /// Back: from the install or the subscription to the machine (Add machine's steps have their own Back).
    public var canGoBack: Bool { (isAgentStep || isSubscriptionStep) && !addBusy && form != .browser }

    /// The last button: Close once the sign-in was seen, else Cancel.
    public var closeText: String { signedIn || form == .browser ? texts.close : texts.cancel }

    /// A new server's setup is running: Esc keeps the window, which also goes on in the backend if closed.
    public var isRunning: Bool { server?.run.isRunning == true }

    /// The machines and the last scan, as the app has them now; a wait ends when they show its end.
    public func show(_ facts: MachineFacts) {
        self.facts = facts
        if isAgentStep { followInstall() }
        if isSubscriptionStep { followForm() }
    }

    public func showTexts(_ texts: Texts) {
        self.texts = texts
        server?.showTexts(texts)
        seeds = seeds.map { ($0.item, texts.seedName($0.item), $0.chosen) }
        extras.refresh()
    }

    /// The window closed: a new server's session ends (its password forgotten).
    public func closed() {
        server?.closed()
    }

    public func close() {
        onClose?()
    }

    public func goBack() {
        guard canGoBack else { return }
        if isSubscriptionStep, route == .newServer {
            // The server is stored now: the machine step offers it, and "A new server…" starts afresh.
            server?.closed()
            server = nil
        }
        page = .machine
    }

    /// "on this computer" or "on build box", for the texts that name where something happens.
    func place(_ machineId: String?) -> String {
        guard let machineId, !MachineIds.isLocal(machineId) else { return texts.onThisComputer }
        return Texts.format(texts.onMachine, serverName(machineId))
    }

    /// A server's name: as stored, or as its setup gave it while the machines do not list it yet.
    func serverName(_ machineId: String) -> String {
        WizardMachines.server(facts, machineId)?.name ?? (setUp?.id == machineId ? setUp?.name : nil) ?? machineId
    }

    private static func path(_ route: Route) -> [AddSubscriptionStep] {
        switch route {
        case .newServer: [.machine, .server, .hostKey, .access, .check, .install, .subscription]
        case .install: [.machine, .agent, .subscription]
        case .direct: [.machine, .subscription]
        }
    }

    private func title(of item: AddSubscriptionStep) -> String {
        switch item {
        case .machine: texts.stepMachine
        case .agent: Texts.format(texts.stepAgent, agentName)
        case .server: texts.stepServer
        case .hostKey: texts.stepHostKey
        case .access: texts.stepAccess
        case .check: texts.stepCheck
        case .install: texts.stepInstall
        case .subscription: texts.stepSubscription
        }
    }

    /// How the window gets from the machine to the subscription.
    enum Route {
        /// The agent is there already.
        case direct
        /// The agent is installed first.
        case install
        /// A new server is set up first (with the agent).
        case newServer
    }
}
