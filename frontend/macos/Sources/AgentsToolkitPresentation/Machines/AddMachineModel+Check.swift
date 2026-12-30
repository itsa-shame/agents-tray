import AgentsToolkitProtocol
import Foundation

/// The check step: the probe with the setup login (the password read from the view's field for this one call), then
/// what it found. A login the server or sudo refused goes back to the server step with the reason; a server that
/// cannot be set up as it is stays here with its refusal; a server part there already offers decision 20's choice
/// (update in place or set up again, else only Clean first, which cleans through the setup session and goes on).
extension AddMachineModel {
    /// The reasons that are the login's or the way to the server: fixed on the server step.
    static let loginReasons: Set<SetupFailureReason> = [
        .sshMissing, .hostKeyUnknown, .hostKeyChanged, .authenticationFailed, .passwordExpired, .unreachable,
        .sudoMissing, .sudoPasswordNeeded, .wrongPassword, .notAllowed, .requireTty
    ]

    public var findings: [ProbeFinding] {
        shownProbe.map { ProbeFindings.of($0, agents: chosenAgentList, texts: texts) } ?? []
    }

    /// Why the server cannot be set up as it is, worded; empty for none.
    public var refusalText: String { refusal.map { texts.failureText($0.reason) } ?? "" }
    public var refusalDetail: String { refusal?.detail.trimmingCharacters(in: .whitespacesAndNewlines) ?? "" }
    public var hasRefusal: Bool { refusal != nil }

    /// Decision 20's text about the server part there; empty for none.
    public var existingText: String { existing.map { texts.existingText($0, thisBuild: actions.thisBuild) } ?? "" }
    public var hasExisting: Bool { existing != nil }

    /// What the set-up button says: Set up, Update in place, Set up again.
    public var setUpText: String {
        switch setUpAction {
        case .updateInPlace: texts.updateInPlace
        case .setUpAgain: texts.setUpAgain
        default: texts.setUp
        }
    }

    public var canSetUp: Bool {
        !isBusy && session != nil && setUpAllowed && clean?.run.isRunning != true
    }

    /// Clean first is offered: a server part is there and the session can clean it.
    public var canCleanFirst: Bool { session != nil && hasExisting && clean == nil }

    public var isCleaningFirst: Bool { clean != nil }

    /// "Check the server": the name and key checked, then the probe with the setup login.
    public func check() async {
        guard canCheck, let server = checkedServer() else { return }
        guard Machine.checkedName(name) != nil else {
            error = texts.machineNameInvalid
            return
        }
        let password = readPassword()
        if password.isEmpty && isPasswordAuth && passwordUsed {
            // The field was cleared after the last probe: it needs the password again.
            passwordAgain = true
            step = .server
            error = texts.retryNeedsPassword
            return
        }
        await probe(server, password: password)
    }

    /// Clean first: the clean's choices and run in place of the existing-install choice.
    public func startCleanFirst() {
        guard canCleanFirst, let session else { return }
        let model = CleanMachineModel(actions: actions, texts: texts,
                                      name: name.trimmingCharacters(in: .whitespacesAndNewlines),
                                      machineId: nil, session: session)
        model.onCleaned = { [weak self] in
            // The session stays open after a clean that ended well: the setup follows through it.
            self?.existing = nil
            self?.refusal = nil
            self?.setUpAllowed = true
            self?.setUpAction = nil
        }
        model.onRunEnded = { [weak self, weak model] in
            // A clean through the session that failed ends the session: a new probe opens another.
            if model?.succeeded == false { self?.session = nil }
        }
        clean = model
    }

    func probe(_ server: CheckedServer, password: String) async {
        endSession()
        forgetCheck()
        step = .check
        busy(texts.checking)
        let identity = isKeyFileAuth ? keyFile.trimmingCharacters(in: .whitespacesAndNewlines) : nil
        let found: MachineProbe
        do {
            // The login (and the password in it) lives for this call only.
            found = try await actions.probe(SetupLogin(address: server.address, port: server.port, user: server.user,
                                                       auth: auth, identityFile: identity,
                                                       password: password.isEmpty ? nil : password))
        } catch {
            found = MachineProbe(failure: SetupFailure(reason: .failed, detail: error.localizedDescription))
        }
        clearPassword()
        passwordUsed = passwordUsed || !password.isEmpty
        isBusy = false
        show(found)
    }

    private func show(_ found: MachineProbe) {
        session = found.session
        passwordAgain = false
        if found.session == nil, let failure = found.failure, Self.loginReasons.contains(failure.reason) {
            step = .server
            passwordAgain = passwordUsed && isPasswordAuth
            return showFailure(failure)
        }
        shownProbe = found.session == nil ? nil : found
        refusal = found.failure
        existing = ExistingInstallChoices.asksForChoice(found) ? found.existing : nil
        setUpAction = existing.map { ExistingInstallChoices.setUpAction($0.kind) }
        setUpAllowed = found.session != nil && found.failure == nil && setUpAction != .cleanOnly
    }

    private func forgetCheck() {
        shownProbe = nil
        refusal = nil
        existing = nil
        setUpAllowed = false
        // Greyed out while the check runs, with its usual text rather than an empty button.
        setUpAction = nil
        clean?.detach()
        clean = nil
    }
}
