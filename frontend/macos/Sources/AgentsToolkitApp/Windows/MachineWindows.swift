import AgentsToolkitPresentation
import AgentsToolkitProtocol
import AppKit
import SwiftUI

/// Remote agents' windows of their own (U4): Add machine (`add-machine`), Clean (`clean-machine`), a folder's review
/// (`folder-review`) and Add subscription (`add-subscription`, U22), each a panel window like the history and the
/// settings, made when asked and let go when closed.
@MainActor
final class MachineWindows {
    /// The agents installed on this computer: Add machine offers them ticked.
    var agentsHere: () -> [AgentKind] = { [] }
    /// A server was set up: the settings show it (the window it was set up in stays in front with its result).
    var onMachineAdded: ((Machine) -> Void)?
    /// The last scan: the Add subscription window reads the agents installed and signed in from it.
    var lastSnapshot: () -> SessionsSnapshot? = { nil }

    private let backend: RemoteBackend
    private let actions: AppActions
    private var addWindow: PanelWindow?
    private var addModel: AddMachineModel?
    private var cleanWindow: PanelWindow?
    private var cleanModel: CleanMachineModel?
    private var accessWindow: PanelWindow?
    private var accessAnswer: CheckedContinuation<ServerAccessAnswer?, Never>?
    private var reviewWindow: PanelWindow?
    private var reviewAnswer: CheckedContinuation<FolderAnswers?, Never>?
    private var subscriptionWindow: PanelWindow?
    private var subscriptionModel: AddSubscriptionModel?

    init(backend: RemoteBackend, actions: AppActions) {
        self.backend = backend
        self.actions = actions
    }

    private var texts: Texts { Texts.for(backend.state.config.language) }

    /// The open windows by the engine's names.
    var open: [String: NSWindow] {
        var windows: [String: NSWindow] = [:]
        if let addWindow, addWindow.isVisible { windows["add-machine"] = addWindow }
        if let cleanWindow, cleanWindow.isVisible { windows["clean-machine"] = cleanWindow }
        if let reviewWindow, reviewWindow.isVisible { windows["folder-review"] = reviewWindow }
        if let accessWindow, accessWindow.isVisible { windows["server-access"] = accessWindow }
        if let subscriptionWindow, subscriptionWindow.isVisible { windows["add-subscription"] = subscriptionWindow }
        return windows
    }

    /// The Add subscription window is open: the scans come as often as for an open card (its waits end on a scan).
    var isAddingSubscription: Bool { subscriptionWindow != nil }

    /// Add subscription for `agent`, opened or brought forward, with `machine` offered first where given (the
    /// Subscriptions page's machine). The same agent's request brings it forward; another's replaces it unless a new
    /// server's setup runs there. Closing it ends a new server's unused setup session.
    func showAddSubscription(_ agent: AgentKind, machine: String? = nil) {
        if let subscriptionWindow, let subscriptionModel {
            if subscriptionModel.agent == agent || subscriptionModel.isRunning {
                if let machine { subscriptionModel.prefer(machine) }
                return subscriptionWindow.present()
            }
            subscriptionWindow.close()
        }
        let password = PasswordHolder()
        let (actions, backend, agentsHere) = (self.actions, self.backend, self.agentsHere)
        let model = AddSubscriptionModel(
            agent: agent, actions: actions, api: backend.api, texts: texts,
            newServer: { embedding in
                let server = AddMachineModel(actions: actions, texts: Texts.for(backend.state.config.language),
                                             agentsHere: agentsHere(), embedding: embedding)
                server.attachPassword(read: { password.value }, clear: { password.clear() })
                return server
            },
            defaultFolder: { backend.state.config.defaultFolder })
        model.show(facts)
        if let machine { model.prefer(machine) }
        let instance = UUID().uuidString
        let window = PanelWindow(name: "add-subscription", instance: instance, title: model.title,
                                 size: AddSubscriptionView.size,
                                 content: AddSubscriptionView(instance: instance, model: model, password: password))
        window.keysMayClose = { [weak model] in model?.isRunning != true }
        model.onClose = { [weak window] in window?.close() }
        window.onClose = { [weak self, weak window, weak model] in
            model?.closed()
            if self?.subscriptionWindow === window {
                self?.subscriptionWindow = nil
                self?.subscriptionModel = nil
            }
        }
        subscriptionWindow = window
        subscriptionModel = model
        window.present()
    }

    /// A scan, the machines or the subscriptions changed: the open Add subscription window sees it.
    func factsChanged() {
        subscriptionModel?.show(facts)
    }

    /// The machines and the last scan, for the Add subscription window.
    private var facts: MachineFacts {
        MachineFacts(machines: actions.machines?() ?? [], scan: lastSnapshot(), accounts: backend.state.accounts,
                     toolkitEnabled: backend.state.config.sharedToolkit)
    }

    /// Add machine, opened or brought forward. Closing it (Cancel, Close, its close button) ends an unused setup
    /// session and empties the password field; a run in progress keeps it against Esc.
    func showAddMachine() {
        if let addWindow { return addWindow.present() }
        let model = AddMachineModel(actions: actions, texts: texts, agentsHere: agentsHere())
        let password = PasswordHolder()
        model.attachPassword(read: { password.value }, clear: { password.clear() })
        let instance = UUID().uuidString
        let window = PanelWindow(name: "add-machine", instance: instance, title: texts.addMachineTitle,
                                 size: AddMachineView.size,
                                 content: AddMachineView(instance: instance, model: model, password: password))
        window.keysMayClose = { [weak model] in model?.run.isRunning != true }
        model.onClose = { [weak window] in window?.close() }
        model.onMachineAdded = { [weak self, weak window] machine in
            self?.onMachineAdded?(machine)
            window?.present()
        }
        window.onClose = { [weak self, weak model] in
            model?.closed()
            self?.addWindow = nil
            self?.addModel = nil
        }
        addWindow = window
        addModel = model
        window.present()
    }

    /// The Clean window of a stored server (one at a time).
    func showClean(_ machine: Machine) {
        cleanWindow?.close()
        let model = CleanMachineModel(actions: actions, texts: texts, name: machine.name, machineId: machine.id,
                                      session: nil)
        let instance = UUID().uuidString
        let close: @MainActor () -> Void = { [weak self] in self?.cleanWindow?.close() }
        let window = PanelWindow(name: "clean-machine", instance: instance, title: model.title,
                                 size: CleanWindowView.size,
                                 content: CleanWindowView(instance: instance, model: model, close: close))
        window.keysMayClose = { [weak model] in model?.run.isRunning != true }
        window.onClose = { [weak self, weak window, weak model] in
            model?.detach()
            if self?.cleanWindow === window {
                self?.cleanWindow = nil
                self?.cleanModel = nil
            }
        }
        cleanWindow = window
        cleanModel = model
        window.present()
    }

    /// A folder's review in its window: the answers, or nil when it was cancelled or closed. A review asked while
    /// another shows replaces it (the earlier one answers nil).
    func review(_ review: FolderReview, forLaunch: Bool) async -> FolderAnswers? {
        reviewWindow?.close()
        let name = actions.machines?().first { $0.id == review.machineId }?.name ?? review.machineId
        let model = FolderReviewModel(review: review, machineName: name, forLaunch: forLaunch, texts: texts)
        let instance = UUID().uuidString
        let window = PanelWindow(name: "folder-review", instance: instance, title: model.title,
                                 size: FolderReviewView.size,
                                 content: FolderReviewView(instance: instance, model: model))
        return await withCheckedContinuation { continuation in
            reviewAnswer = continuation
            model.onConfirmed = { [weak self, weak window] answers in
                self?.answerReview(answers)
                window?.close()
            }
            model.onCancelled = { [weak window] in window?.close() }
            window.onClose = { [weak self, weak window] in
                self?.answerReview(nil)
                if self?.reviewWindow === window { self?.reviewWindow = nil }
            }
            reviewWindow = window
            window.present()
        }
    }

    /// What a server may have, asked in its window: the answer, or nil when it was cancelled or closed. A question asked
    /// while another shows replaces it (the earlier one answers nil).
    func askAccess(_ offer: ServerAccessOffer) async -> ServerAccessAnswer? {
        accessWindow?.close()
        let name = actions.machines?().first { $0.id == offer.machineId }?.name ?? offer.machineId
        let model = ServerAccessModel(offer: offer, machineName: name, texts: texts)
        let instance = UUID().uuidString
        let window = PanelWindow(name: "server-access", instance: instance, title: model.title,
                                 size: ServerAccessView.size,
                                 content: ServerAccessView(instance: instance, model: model))
        return await withCheckedContinuation { continuation in
            accessAnswer = continuation
            model.onConfirmed = { [weak self, weak window] answer in
                self?.answerAccess(answer)
                window?.close()
            }
            model.onCancelled = { [weak window] in window?.close() }
            window.onClose = { [weak self, weak window] in
                self?.answerAccess(nil)
                if self?.accessWindow === window { self?.accessWindow = nil }
            }
            accessWindow = window
            window.present()
        }
    }

    /// A language change renames the open windows' contents.
    func retext() {
        let texts = texts
        addModel?.showTexts(texts)
        addWindow?.title = texts.addMachineTitle
        cleanModel?.showTexts(texts)
        if let cleanModel { cleanWindow?.title = cleanModel.title }
        subscriptionModel?.showTexts(texts)
        if let subscriptionModel { subscriptionWindow?.title = subscriptionModel.title }
    }

    /// The question's answer, given once: the confirmation's, or nil from its close.
    private func answerAccess(_ answer: ServerAccessAnswer?) {
        guard let continuation = accessAnswer else { return }
        accessAnswer = nil
        continuation.resume(returning: answer)
    }

    /// The review's answer, given once: the confirmation's, or nil from its close.
    private func answerReview(_ answers: FolderAnswers?) {
        guard let continuation = reviewAnswer else { return }
        reviewAnswer = nil
        continuation.resume(returning: answers)
    }
}
