import AgentsToolkitProtocol
import Foundation
import Observation

/// A step of a run as its list draws it: its name, its state (a mark: waiting, running, done, skipped, unavailable,
/// failed), a note for a skipped or unavailable one; `key` names it for the test engine (`run-step:<key>`).
public struct RunStepRow: Sendable, Hashable, Identifiable {
    public let key: String
    public let name: String
    public let state: StepState?
    public let note: String
    public let isCurrent: Bool

    public var id: String { key }
    public var isWaiting: Bool { state == nil }
    public var isRunning: Bool { state == .running }
    public var isDone: Bool { state == .done }
    public var isPassed: Bool { state == .skipped || state == .unavailable }
    public var isFailed: Bool { state == .failed }
}

/// A setup's, an update's or a clean's run as a list of steps: planned when it starts, each step's state and output
/// from `machines.progress` reports of its run id, its output under the list (collapsible; the running step's, else the
/// failed one's), and the way it ended: the failure worded with what to do and its raw detail. The screen that owns it
/// starts the call and gives it the outcome (the Windows client's RunViewModel).
@MainActor
@Observable
public final class RunModel {
    public private(set) var rows: [RunStepRow] = []
    /// The run's call has not answered yet.
    public private(set) var isRunning = false
    /// The run's id while it runs or after it ended; nil before it started.
    public private(set) var id: String?
    /// Cancel was asked and the run has not ended yet.
    public private(set) var isCancelling = false
    /// The lines of the step the output follows: the running one, else the failed one, else the last.
    public private(set) var output = ""
    public private(set) var outputShown = false
    /// "Stopped at “Packages”:" and the reason worded; nil while nothing failed.
    public private(set) var failureTitle: String?
    public private(set) var failureText = ""
    /// The raw text behind the failure (ssh's or the step's last lines); never prose.
    public private(set) var failureDetail = ""
    /// The reason of the failure the run ended with; nil when it did not fail.
    public var failureReason: SetupFailureReason? { failure?.reason }

    private var steps: [RunStep] = []
    private var texts: Texts
    /// The failure the run ended with, kept to word it again in another language.
    private var failure: SetupFailure?

    public init(texts: Texts) {
        self.texts = texts
    }

    public var hasStarted: Bool { id != nil }
    public var canCancel: Bool { isRunning && !isCancelling }
    public var hasOutput: Bool { !output.isEmpty }
    public var hasFailure: Bool { failureTitle != nil }
    public var outputToggleText: String { outputShown ? texts.hideOutput : texts.showOutput }

    public func toggleOutput() {
        outputShown.toggle()
    }

    /// A new run starts: its id (its reports carry it) and the steps it will report.
    public func start(id: String, planned: [RunStep]) {
        self.id = id
        steps = planned
        isRunning = true
        isCancelling = false
        showFailure(nil)
        show()
    }

    /// A report of some run: this run's are applied, others' ignored.
    public func apply(_ progress: MachineProgress) {
        guard progress.run == id else { return }
        steps = RunSteps.apply(steps, progress)
        show()
    }

    public func cancelling() {
        if isRunning { isCancelling = true }
    }

    /// The cancel did not reach the run (it ended meanwhile, or the backend could not be asked).
    public func cancelRefused() {
        isCancelling = false
    }

    /// The run's call answered: it ended well, or why it failed (also a failure the backend threw).
    public func end(_ failure: SetupFailure?) {
        isRunning = false
        isCancelling = false
        showFailure(failure)
        show()
    }

    /// Forgets the run (a new one is about to start, or the screen goes back).
    public func reset() {
        id = nil
        steps = []
        isRunning = false
        isCancelling = false
        showFailure(nil)
        show()
    }

    public func showTexts(_ texts: Texts) {
        self.texts = texts
        showFailure(failure)
        show()
    }

    private func showFailure(_ failure: SetupFailure?) {
        self.failure = failure
        guard let failure else {
            failureTitle = nil
            failureText = ""
            failureDetail = ""
            return
        }
        let step: RunStep? = failure.step.map { failed in
            steps.first { $0.step == failed && $0.state == .failed } ?? RunStep(step: failed)
        } ?? RunSteps.failed(steps)
        if let step {
            failureTitle = Texts.format(texts.runStopped, texts.stepName(step.step, agent: step.agent))
            failureText = texts.failureText(failure.reason)
        } else {
            failureTitle = texts.failureText(failure.reason)
            failureText = ""
        }
        failureDetail = failure.detail.trimmingCharacters(in: .whitespacesAndNewlines)
    }

    private func show() {
        let current = isRunning ? RunSteps.current(steps) : nil
        rows = steps.map { step in
            RunStepRow(key: RunSteps.key(step), name: texts.stepName(step.step, agent: step.agent), state: step.state,
                       note: note(step.state), isCurrent: step == current)
        }
        let shown = RunSteps.failed(steps) ?? current ?? steps.last { !$0.output.isEmpty }
        output = shown?.output.joined(separator: "\n") ?? ""
    }

    private func note(_ state: StepState?) -> String {
        switch state {
        case .skipped: texts.stepSkipped
        case .unavailable: texts.stepUnavailable
        default: ""
        }
    }
}
