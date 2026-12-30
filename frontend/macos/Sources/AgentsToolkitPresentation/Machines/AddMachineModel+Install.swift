import AgentsToolkitProtocol
import Foundation

/// The install step: the setup through the probe's session, its steps and output as they come, Cancel while it runs,
/// then how it ended. A failed setup ends its session (decision 10: the password is gone), so Retry probes again —
/// from the server step when the password has to be typed again — and the setup is run anew (it is idempotent).
extension AddMachineModel {
    public var canRetry: Bool { !run.isRunning && run.hasFailure && !succeeded }

    /// "build box is set up."; "" until it is.
    public var doneText: String { setUpName.map { Texts.format(texts.setUpDone, $0) } ?? "" }

    /// The window's last button: Close once the server is set up, else Cancel.
    public var closeText: String { succeeded ? texts.close : texts.cancel }

    /// Inside another flow, once the server is set up: Next goes on there with it.
    public var canContinue: Bool { isEmbedded && succeeded && added != nil }

    /// Next after the setup inside another flow.
    public func goOn() {
        guard canContinue, let added else { return }
        embedding?.goOn(added)
    }

    public func setUp() async {
        guard canSetUp, let session, let key = selectedKey, let checked = Machine.checkedName(name) else { return }
        let agents = chosenAgentList
        let id = "add-" + UUID().uuidString.lowercased()
        step = .install
        run.start(id: id, planned: RunSteps.setUp(agents))
        let outcome: MachineRunOutcome
        do {
            outcome = try await actions.setUp(run: id, session: session,
                                              request: SetupRequest(name: checked, publicKey: key, agents: agents,
                                                                    agentsSudo: agentsSudo ? true : nil))
        } catch {
            outcome = MachineRunOutcome(failure: SetupFailure(reason: .failed, detail: error.localizedDescription))
        }
        // A setup ends its session whatever the result.
        self.session = nil
        run.end(outcome.failure)
        added = outcome.succeeded ? outcome.machine : nil
        succeeded = outcome.succeeded
        setUpName = outcome.succeeded ? outcome.machine?.name ?? checked : nil
        if let machine = outcome.machine { onMachineAdded?(machine) }
    }

    public func cancelRun() async {
        guard run.canCancel, let id = run.id else { return }
        run.cancelling()
        if await !actions.cancel(run: id) { run.cancelRefused() }
    }

    /// Retry: a new probe (the password typed again where the login needs it), then Set up again.
    public func retry() async {
        guard canRetry else { return }
        run.reset()
        if isPasswordAuth || passwordUsed {
            passwordAgain = true
            step = .server
            error = texts.retryNeedsPassword
            return
        }
        if let server = checkedServer() { await probe(server, password: "") }
    }
}
