import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The view's secure field as the model sees it: read and cleared through the hooks only.
@MainActor
final class PasswordField {
    var text = ""
}

/// Add machine's flow: the server's fields, the host key, the access, the probe with the password read once, decision
/// 20, the setup, its retry and cancel (the Windows client's AddMachineViewModelTests).
@MainActor
struct AddMachineModelTests {
    private let actions = FakeMachineActions()
    private let box = PasswordField()

    private func form(_ here: [AgentKind] = []) -> AddMachineModel {
        let form = AddMachineModel(actions: actions, texts: .english, agentsHere: here)
        form.address = "203.0.113.10"
        form.login = "admin"
        let box = box
        form.attachPassword(read: { box.text }, clear: { box.text = "" })
        return form
    }

    /// Server → host key → access, the key and the name as the form proposes them.
    private func atAccess(password: String = "pw") async -> AddMachineModel {
        let form = form([.claude])
        box.text = password
        await form.next()
        await form.trust()
        return form
    }

    @Test func theServerStepChecksAddressPortLoginAndKeyFileAsSshReadsThem() async {
        let form = form()
        form.address = "-oProxyCommand=x"
        await form.next()
        #expect(form.error == Texts.english.addressInvalid)

        form.address = "203.0.113.10"
        form.portText = "70000"
        await form.next()
        #expect(form.error == Texts.english.portInvalid)

        form.portText = "+22"
        await form.next()
        #expect(form.error == Texts.english.portInvalid)

        form.portText = "22"
        form.login = ""
        await form.next()
        #expect(form.error == Texts.english.loginInvalid)

        form.login = "admin"
        form.chooseAuth(.keyFile)
        await form.next()
        #expect(form.error == Texts.english.keyFileMissing)
        #expect(form.step == .server)
        #expect(form.passwordLabel == Texts.english.sudoPasswordField)
    }

    @Test func theKeyFileIsPickedAndTheStepsHeaderFollows() async {
        let form = form()
        form.chooseAuth(.keyFile)
        await form.browseKey()

        #expect(form.keyFile == "/Users/user/.ssh/admin_key")
        #expect(form.steps.map(\.step.wireName) == ["Server", "HostKey", "Access", "Check", "Install"])
        #expect(form.steps[0].isCurrent && !form.steps[1].isCurrent)
        #expect(form.steps.flatMap(\.shownTexts) == ["1", "Server", "2", "Host key", "3", "Access", "4", "Check", "5",
                                                     "Install"])
    }

    @Test func theHostKeyIsShownThenTrustedAndAMovedKeyIsShownAgain() async {
        let form = form()
        await form.next()

        #expect(form.step == .hostKey)
        #expect(form.fingerprint == "SHA256:abc")
        #expect(!form.hostKeyTrusted)

        actions.trustAnswers = false
        actions.offer = HostKeyOffer(address: "203.0.113.10", port: 22, trusted: false, keyType: "ssh-ed25519",
                                     fingerprint: "SHA256:other")
        await form.trust()
        #expect(form.step == .hostKey)
        #expect(form.hostKeyMoved)
        #expect(form.fingerprint == "SHA256:other")

        actions.trustAnswers = true
        await form.trust()
        #expect(form.step == .access)
        #expect(form.steps[1].isDone)
        // A done step shows a check mark instead of its number.
        #expect(form.steps.flatMap(\.shownTexts).prefix(5) == ["Server", "Host key", "3", "Access", "4"])
    }

    @Test func backFromAccessShowsTheKeyJustTrustedAsTrustedAndGoesOnWithoutAskingAgain() async {
        let form = await atAccess()

        form.goBack()

        #expect(form.step == .hostKey)
        #expect(form.hostKeyTrusted)
        #expect(form.trustText == Texts.english.next)
        await form.trust()
        #expect(form.step == .access)
    }

    @Test func theAccessStepProposesTheAddressAsNameAnEd25519KeyAndTheAgentsUsedHere() async {
        let form = await atAccess()

        #expect(form.name == "203.0.113.10")
        #expect(form.selectedKey == "/Users/user/.ssh/id_ed25519.pub")
        #expect(form.agentChoices.map(\.isChecked) == [true, false, false])
        #expect(form.agentChoices.map(\.id) == ["add-machine-agent:Claude", "add-machine-agent:Codex",
                                                "add-machine-agent:Antigravity"])

        form.toggleAgent(.codex)
        #expect(form.agentChoices[1].isChecked)
        await form.newKey()
        #expect(form.selectedKey == "/Users/user/.ssh/id_ed25519_agents_toolkit.pub")
        #expect(form.keyOptions.count == 3)
    }

    @Test func thePasswordIsReadForTheProbeOnlyAndTheFieldIsClearedAfterIt() async {
        let form = await atAccess(password: "s3cret pass")

        await form.check()

        #expect(actions.logins.count == 1)
        #expect(actions.logins[0].password == "s3cret pass")
        #expect(actions.logins[0].auth == .password)
        #expect(!String(describing: actions.logins[0]).contains("s3cret"))
        #expect(box.text == "")
        #expect(form.step == .check)
        #expect(form.canSetUp)
        #expect(form.findings.contains { $0.value.contains("tmux") })
        let stored = Mirror(reflecting: form).children.compactMap { $0.value as? String }
        #expect(!stored.contains("s3cret pass"))
    }

    @Test func aRefusedLoginGoesBackToTheServerStepWithWhatToDo() async {
        actions.probeAnswer = MachineProbe(failure: SetupFailure(reason: .authenticationFailed, detail: "Permission denied"))
        let form = await atAccess()

        await form.check()

        #expect(form.step == .server)
        #expect(form.error == Texts.english.failAuthenticationFailed)
        #expect(form.errorDetail == "Permission denied")
        #expect(form.passwordAgain)
    }

    @Test func aServerThatCannotBeSetUpStaysOnTheCheckWithItsRefusal() async {
        actions.probeAnswer = MachineProbe(session: "s", failure: SetupFailure(reason: .unsupportedOs, detail: "debian 11"),
                                           osName: "Debian 11")
        let form = await atAccess()

        await form.check()

        #expect(form.step == .check)
        #expect(form.refusalText == Texts.english.failUnsupportedOs)
        #expect(!form.canSetUp)
    }

    @Test func anOlderPartOfThisInstallIsUpdatedInPlace() async {
        actions.probeAnswer = MachineProbe(session: "session-1", osName: "Ubuntu 26.04 LTS",
                                           existing: ExistingInstall(kind: .older, build: "0.9.0+old"))
        let form = await atAccess()

        await form.check()

        #expect(form.setUpText == Texts.english.updateInPlace)
        #expect(form.canSetUp)
        #expect(form.canCleanFirst)
        #expect(form.existingText.contains("0.9.0+old"))
    }

    @Test func anotherInstallsPartIsCleanedFirstThroughTheSessionThenSetUp() async {
        actions.probeAnswer = MachineProbe(session: "session-1", failure: SetupFailure(reason: .foreignInstall,
                                                                                       detail: "owner"),
                                           existing: ExistingInstall(kind: .foreign))
        let form = await atAccess()
        await form.check()
        #expect(!form.canSetUp)

        form.startCleanFirst()
        #expect(form.clean?.removesAccount == true)
        await form.clean?.clean()

        #expect(actions.cleans.count == 1)
        #expect(actions.cleans[0].session == "session-1")
        #expect(actions.cleans[0].data == CleanData(signIns: true, transcripts: true, projects: true))
        #expect(form.canSetUp)
        #expect(form.setUpText == Texts.english.setUp)
    }

    @Test func theSetupSendsNameKeyAndAgentsReportsItsStepsAndEndsItsSession() async {
        let gate = RunGate()
        actions.gate = gate
        let form = await atAccess()
        form.name = "  build box "
        await form.check()

        let running = Task { await form.setUp() }
        await gate.asked()
        let call = actions.setUps[0]
        actions.report(MachineProgress(run: call.run, step: .prepare, state: .done))

        #expect(form.step == .install)
        #expect(call.session == "session-1")
        #expect(call.request == SetupRequest(name: "build box", publicKey: "/Users/user/.ssh/id_ed25519.pub",
                                             agents: [.claude]))
        #expect(form.run.isRunning)
        #expect(form.run.rows[0].isDone)

        gate.answer(MachineRunOutcome())
        await running.value
        #expect(form.succeeded)
        #expect(form.doneText == "build box is set up.")
        #expect(form.closeText == Texts.english.close)
        form.showTexts(.russian)
        #expect(form.doneText == Texts.format(Texts.russian.setUpDone, "build box"))
        form.closed()
        #expect(actions.ended.isEmpty)
    }

    @Test func aFailedSetupRetriesFromTheServerStepWithThePasswordTypedAgain() async {
        let gate = RunGate()
        actions.gate = gate
        let form = await atAccess()
        await form.check()
        let running = Task { await form.setUp() }
        await gate.asked()

        gate.answer(MachineRunOutcome(failure: SetupFailure(reason: .stepFailed, detail: "apt", step: .packages)))
        await running.value
        #expect(form.canRetry)
        await form.retry()

        #expect(form.step == .server)
        #expect(form.passwordAgain)
        #expect(form.error == Texts.english.retryNeedsPassword)
    }

    @Test func aCheckWithAnEmptiedFieldAsksForThePasswordAgain() async {
        let form = await atAccess()
        await form.check()
        form.goBack()

        await form.check()

        #expect(form.step == .server)
        #expect(form.error == Texts.english.retryNeedsPassword)
        #expect(actions.logins.count == 1)
    }

    @Test func closingEndsAnUnusedSessionAndEmptiesTheField() async {
        let form = await atAccess()
        await form.check()
        box.text = "typed again"

        form.closed()

        #expect(actions.ended == ["session-1"])
        #expect(box.text == "")
    }

    @Test func aCancelAsksTheBackendAndWaitsForTheRunsAnswer() async {
        let gate = RunGate()
        actions.gate = gate
        let form = await atAccess()
        await form.check()
        let running = Task { await form.setUp() }
        await gate.asked()

        await form.cancelRun()

        #expect(actions.cancelled.count == 1)
        #expect(form.run.isCancelling)
        gate.answer(MachineRunOutcome(failure: SetupFailure(reason: .cancelled, detail: "")))
        await running.value
        #expect(form.run.failureTitle == Texts.english.failCancelled)
    }
}
