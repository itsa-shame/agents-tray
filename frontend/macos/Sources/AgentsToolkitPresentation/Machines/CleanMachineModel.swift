import AgentsToolkitProtocol
import Foundation
import Observation

/// Cleaning a server (decision 21): what goes, the three kinds of data with check boxes ticked by default and what
/// unticking keeps, the button that names the server, then the run's steps and how it ended (the packages kept because
/// something else needs them). A stored server is cleaned through its helper with the key; Add machine cleans a server
/// part that is there already through its setup session, then goes on with the setup (the Windows client's
/// CleanMachineViewModel).
@MainActor
@Observable
public final class CleanMachineModel {
    public private(set) var texts: Texts
    public private(set) var signIns = true
    public private(set) var transcripts = true
    public private(set) var projects = true
    public let run: RunModel
    /// The packages kept because something else needs them, once the clean ended well; nil before.
    private(set) var keptPackages: [String]?
    public private(set) var succeeded = false
    /// The clean ended well (the app closes the window, Add machine goes on).
    public var onCleaned: (() -> Void)?
    /// The run ended, well or not (Add machine follows its session).
    public var onRunEnded: (() -> Void)?

    private let actions: any MachinesActions
    private let name: String
    private let machineId: String?
    private let session: String?

    /// - Parameter machineId: a stored server, cleaned through its helper with the key.
    /// - Parameter session: a setup session (Add machine), cleaned through its login.
    public init(actions: any MachinesActions, texts: Texts, name: String, machineId: String?, session: String?) {
        self.actions = actions
        self.texts = texts
        self.name = name
        self.machineId = machineId
        self.session = session
        run = RunModel(texts: texts)
        actions.progress.follow(run)
    }

    public var title: String { Texts.format(texts.cleanTitle, name) }
    public var intro: String { Texts.format(texts.cleanIntro, name) }
    public var buttonText: String { Texts.format(texts.cleanButton, name) }
    /// All three ticked: the agents' account goes too.
    public var removesAccount: Bool { signIns && transcripts && projects }
    public var keepsSome: Bool { !removesAccount }
    /// The choices show until the clean starts.
    public var isChoosing: Bool { !run.hasStarted }
    /// "build box is clean…"; "" until it ended well.
    public var resultText: String {
        guard keptPackages != nil else { return "" }
        return session == nil ? Texts.format(texts.cleanDone, name) : texts.cleanDoneContinue
    }

    /// The packages kept because something else needs them; "" for none.
    public var keptText: String {
        guard let kept = keptPackages, !kept.isEmpty else { return "" }
        return Texts.format(texts.cleanKeptPackages, kept.joined(separator: ", "))
    }

    public var hasResult: Bool { !resultText.isEmpty }
    public var hasKept: Bool { !keptText.isEmpty }

    public func toggleSignIns() { signIns.toggle() }
    public func toggleTranscripts() { transcripts.toggle() }
    public func toggleProjects() { projects.toggle() }

    /// The screen closed: its run's reports are not followed any more (the run itself goes on).
    public func detach() {
        actions.progress.stopFollowing(run)
    }

    public func showTexts(_ texts: Texts) {
        self.texts = texts
        run.showTexts(texts)
    }

    public func clean() async {
        guard !run.isRunning else { return }
        let id = "clean-" + UUID().uuidString.lowercased()
        run.start(id: id, planned: RunSteps.clean())
        keptPackages = nil
        let outcome: MachineRunOutcome
        do {
            outcome = try await actions.clean(run: id, machineId: machineId, session: session,
                                              data: CleanData(signIns: signIns, transcripts: transcripts,
                                                              projects: projects))
        } catch {
            outcome = MachineRunOutcome(failure: SetupFailure(reason: .failed, detail: error.localizedDescription))
        }
        run.end(outcome.failure)
        succeeded = outcome.succeeded
        onRunEnded?()
        guard outcome.succeeded else { return }
        keptPackages = outcome.keptPackages
        onCleaned?()
    }

    public func cancelRun() async {
        guard run.canCancel, let id = run.id else { return }
        run.cancelling()
        if await !actions.cancel(run: id) { run.cancelRefused() }
    }
}
