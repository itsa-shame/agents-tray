import AgentsTrayPresentation
import AgentsTrayProtocol
import AppKit
import SwiftUI

/// Remote agents' windows of their own (U4): Add machine (`add-machine`), Clean (`clean-machine`) and a folder's review
/// (`folder-review`), each a panel window like the history and the settings, made when asked and let go when closed.
@MainActor
final class MachineWindows {
    /// The agents installed on this computer: Add machine offers them ticked.
    var agentsHere: () -> [AgentKind] = { [] }
    /// A server was set up: the settings show it (the window it was set up in stays in front with its result).
    var onMachineAdded: ((Machine) -> Void)?

    private let backend: RemoteBackend
    private let actions: AppActions
    private var addWindow: PanelWindow?
    private var addModel: AddMachineModel?
    private var cleanWindow: PanelWindow?
    private var cleanModel: CleanMachineModel?
    private var reviewWindow: PanelWindow?
    private var reviewAnswer: CheckedContinuation<FolderAnswers?, Never>?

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
        return windows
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

    /// A language change renames the open windows' contents.
    func retext() {
        let texts = texts
        addModel?.showTexts(texts)
        addWindow?.title = texts.addMachineTitle
        cleanModel?.showTexts(texts)
        if let cleanModel { cleanWindow?.title = cleanModel.title }
    }

    /// The review's answer, given once: the confirmation's, or nil from its close.
    private func answerReview(_ answers: FolderAnswers?) {
        guard let continuation = reviewAnswer else { return }
        reviewAnswer = nil
        continuation.resume(returning: answers)
    }
}
