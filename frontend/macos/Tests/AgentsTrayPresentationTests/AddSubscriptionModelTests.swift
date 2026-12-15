import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

/// The Add subscription window: the machine step and its path, Claude's token, a sign-in waited for, another folder, an
/// agent installed first, a new server set up inside (the Windows client's AddSubscriptionViewModelTests).
@MainActor
struct AddSubscriptionModelTests {
    private static let now = MachineSamples.now
    private static let plan = #"{"kind":"run","spec":{"fileName":"sh","arguments":["-c","install.sh"],"environment":{}}}"#
    private static let answers = [
        "installations.installMethods": #"["native","npm"]"#,
        "installations.planInstall": plan,
        "subscriptions.seedChoices": #"[{"key":"config","relativePath":"config.toml","isFolder":false}]"#,
        "launch.install": #"{"kind":"started"}"#,
        "subscriptions.rename": "{}"
    ]

    private let actions = RecordingActions()
    private let machines = FakeMachineActions()
    private let rpc = RecordingRpc(answers: answers)
    private let box = PasswordField()

    private func wizard(_ agent: AgentKind, _ facts: MachineFacts, rpc other: RecordingRpc? = nil)
        -> AddSubscriptionModel
    {
        let (machines, box) = (machines, box)
        let wizard = AddSubscriptionModel(
            agent: agent, actions: actions, api: BackendAPI(rpc: other ?? rpc), texts: .english,
            newServer: { embedding in
                let form = AddMachineModel(actions: machines, texts: .english, agentsHere: [.claude], embedding: embedding)
                form.address = "203.0.113.10"
                form.login = "admin"
                form.attachPassword(read: { box.text }, clear: { box.text = "" })
                return form
            },
            defaultFolder: { "/Users/user" })
        wizard.show(facts)
        return wizard
    }

    @Test func theMachineStepOffersThisComputerTheServersAndANewOneSayingWhereTheAgentIs() {
        let wizard = wizard(.codex, Self.facts(here: [.claude]))
        let options = wizard.machineOptions

        #expect(options.map(\.controlId) == ["add-subscription-machine:local", "add-subscription-machine:build-box",
                                             "add-subscription-machine:lab", "add-subscription-new-server"])
        #expect(options[0].text == "This computer (workstation)")
        #expect(options[0].detail == "Codex is not installed: the next step installs it")
        #expect(options[1].detail == "agents-tray@203.0.113.10 · Codex is installed")
        #expect(!options[2].isEnabled)
        #expect(options[2].detail.contains("lab is not connected"))
        // The first machine that has the agent is chosen until the person picks one.
        #expect(options[1].isChecked)
    }

    @Test func theHeaderShowsThePathTheChoiceTakes() {
        let wizard = wizard(.codex, Self.facts(here: [.claude]))
        #expect(wizard.steps.map(\.step) == [.machine, .subscription])

        wizard.chooseMachine(MachineIds.local)
        #expect(wizard.steps.map(\.step) == [.machine, .agent, .subscription])
        #expect(wizard.steps[1].name == "Install Codex")

        wizard.chooseMachine(MachineOption.newServer)
        #expect(wizard.steps.count == 7)
        #expect(wizard.steps.first { $0.isCurrent }?.controlId == "add-subscription-step:Machine")

        // A server that is not connected cannot be chosen.
        wizard.chooseMachine("lab")
        #expect(wizard.machineOptions.last?.isChecked == true)
    }

    @Test func claudeStartsWithAFolderFormThatCopiesFromTheMasterAndOffersTheTokenInstead() async {
        let wizard = wizard(.claude, Self.facts())
        wizard.chooseMachine(MachineIds.local)
        wizard.next()

        #expect(wizard.showFolderForm)
        #expect(wizard.canUseToken)
        #expect(wizard.copyField.contains("the master Claude subscription"))
        wizard.useToken()
        #expect(wizard.showTokenForm)
        #expect(wizard.canUseFolder)
        wizard.useFolder()
        #expect(wizard.showFolderForm)
    }

    @Test func claudeHereAddsItsTokenSubscriptionOnThisComputerAndCloses() async {
        let wizard = wizard(.claude, Self.facts())
        var closed = false
        wizard.onClose = { closed = true }
        wizard.chooseMachine(MachineIds.local)
        wizard.next()
        wizard.useToken()

        #expect(wizard.step == .subscription)
        #expect(wizard.showTokenForm)
        #expect(wizard.tokenNote.isEmpty)
        wizard.getToken()
        wizard.tokenName = "Work"
        wizard.token = "sk-ant-oat01-test"
        wizard.add()
        await settle { closed }

        #expect(actions.tokens == ["local|Work|sk-ant-oat01-test"])
        #expect(actions.setupTokens == ["local"])
        #expect(wizard.token.isEmpty)
    }

    @Test func aRefusedTokenStaysInTheFormWithItsError() async {
        actions.addError = "Name taken"
        let wizard = wizard(.claude, Self.facts())
        var closed = false
        wizard.onClose = { closed = true }
        wizard.chooseMachine(MachineIds.local)
        wizard.next()
        wizard.useToken()
        wizard.tokenName = "Work"
        wizard.token = "sk-ant-oat01-test"
        wizard.add()
        await settle { wizard.tokenError != nil }

        #expect(!closed)
        #expect(wizard.tokenError == "Name taken")
        #expect(wizard.token == "sk-ant-oat01-test")
    }

    @Test func claudeOnAServerAddsThereAndSaysWhereTheSubscriptionIsKept() async {
        let wizard = wizard(.claude, Self.facts())
        wizard.chooseMachine("build-box")
        wizard.next()
        wizard.useToken()
        wizard.getToken()
        wizard.tokenName = "Team"
        wizard.token = "sk-ant-oat01-test"
        wizard.add()
        await settle { !actions.tokens.isEmpty }

        #expect(wizard.tokenNote.contains("on build box"))
        #expect(actions.setupTokens == ["build-box"])
        #expect(actions.tokens == ["build-box|Team|sk-ant-oat01-test"])
    }

    @Test func codexNotSignedInThereSignsItsMainSubscriptionInAndWaitsForTheScanToSeeIt() {
        let wizard = wizard(.codex, Self.facts(serverSignedIn: [.claude]))
        wizard.chooseMachine("build-box")
        wizard.next()

        #expect(wizard.showSignIn)
        #expect(!wizard.showAddButton)
        #expect(wizard.signInIntro.contains("not signed in on build box"))
        wizard.signIn()
        #expect(actions.signIns == ["build-box|codex"])
        #expect(wizard.busyText == Texts.english.waitingForSignIn)
        #expect(wizard.closeText == Texts.english.cancel)

        wizard.show(Self.facts(serverSignedIn: [.claude, .codex]))

        #expect(wizard.signedIn)
        #expect(wizard.doneText == "Codex is signed in on build box.")
        #expect(wizard.closeText == Texts.english.close)
        #expect(!wizard.isBusy)
        #expect(!wizard.canSignIn)
    }

    @Test func aNameTypedForTheMainSubscriptionIsGivenBeforeTheSignInAndARefusalStopsIt() async {
        let wizard = wizard(.codex, Self.facts(serverSignedIn: [.claude]))
        wizard.chooseMachine("build-box")
        wizard.next()
        #expect(wizard.signInNameHint == "Main")

        wizard.signInName = " Work "
        wizard.signIn()
        await settle { !actions.signIns.isEmpty }

        let call = rpc.calls.first { $0.method == "subscriptions.rename" }
        #expect(call?.params.contains(#""machineId":"build-box""#) == true)
        #expect(call?.params.contains(#""id":"codex""#) == true)
        #expect(call?.params.contains(#""name":"Work""#) == true)
        #expect(actions.signIns == ["build-box|codex"])
        #expect(wizard.signInError == nil)

        let refusing = RecordingRpc(answers: ["subscriptions.rename": #"{"error":"nameTaken"}"#])
        let refused = self.wizard(.codex, Self.facts(serverSignedIn: [.claude]), rpc: refusing)
        refused.chooseMachine("build-box")
        refused.next()
        refused.signInName = "Work"
        refused.signIn()
        await settle { refused.signInError != nil }

        #expect(refused.signInError == Texts.english.errNameTaken)
        #expect(actions.signIns.count == 1)
        refused.signInName = "Work 2"
        #expect(refused.signInError == nil)
    }

    @Test func codexSignedInThereAddsAnotherSubscriptionWithAFolderOfItsOwn() async {
        let wizard = wizard(.codex, Self.facts())
        wizard.chooseMachine("build-box")
        wizard.next()
        await settle { wizard.canAdd }

        #expect(wizard.showFolderForm)
        #expect(wizard.addText == Texts.english.codexAddButton)
        #expect(wizard.seeds.map(\.item.key) == ["config"])
        wizard.folderName = "Second"
        wizard.add()
        await settle { rpc.calls.contains { $0.method == "subscriptions.addWithFolder" } }

        let call = rpc.calls.first { $0.method == "subscriptions.addWithFolder" }
        #expect(call?.params.contains(#""machineId":"build-box""#) == true)
        #expect(call?.params.contains(#""name":"Second""#) == true)
    }

    @Test func aMissingAgentIsInstalledWithTheRecommendedMethodThenTheWindowGoesOnOnceItIsFound() async {
        let wizard = wizard(.codex, Self.facts(here: [.claude]))
        wizard.chooseMachine(MachineIds.local)
        wizard.next()
        await settle { wizard.canInstall }

        #expect(wizard.step == .agent)
        #expect(wizard.methodOptions.map(\.controlId) == ["add-subscription-method:Native", "add-subscription-method:Npm"])
        #expect(wizard.methodOptions[0].text == "native installer (recommended)")
        #expect(wizard.methodOptions[0].isChecked)
        #expect(wizard.installHelp.contains("sh -c install.sh"))
        #expect(wizard.installIntro.contains("not installed on this computer"))

        wizard.install()
        await settle { rpc.calls.contains { $0.method == "launch.install" } }
        #expect(wizard.busyText == "Waiting for Codex to appear on this computer…")

        wizard.show(Self.facts(here: [.claude, .codex], hereSignedIn: [.claude]))

        #expect(wizard.step == .subscription)
        #expect(wizard.showSignIn)
    }

    @Test func aNewServerRunsAddMachineInsideWithTheAgentTickedAndGoesOnToTheSubscription() async {
        let wizard = wizard(.codex, Self.facts())
        wizard.chooseMachine(MachineOption.newServer)
        wizard.next()

        guard let server = wizard.server else {
            Issue.record("Add machine's steps did not start")
            return
        }
        #expect(wizard.isServerSteps)
        #expect(!server.showsStepHeader)
        #expect(wizard.step == .server)
        #expect(server.canGoBack)
        server.goBack()
        #expect(wizard.step == .machine)

        wizard.next()
        #expect(wizard.server === server)
        box.text = "pw"
        await server.next()
        await server.trust()
        #expect(wizard.step == .access)
        let codex = server.agentChoices.first { $0.agent == .codex }
        #expect(codex?.isChecked == true && codex?.isLocked == true)
        server.toggleAgent(.codex)
        #expect(server.agentChoices.first { $0.agent == .codex }?.isChecked == true)
        #expect(server.requiredAgentNote == "Codex stays ticked: the new subscription needs it.")

        let gate = RunGate()
        machines.gate = gate
        await server.check()
        let running = Task { await server.setUp() }
        await gate.asked()
        #expect(wizard.isRunning)
        let stored = Machine(id: "new-box", name: "new box", endpoint: SshEndpoint(address: "203.0.113.20", user: "agents-tray"))
        gate.answer(MachineRunOutcome(machine: stored))
        await running.value

        #expect(machines.setUps.first?.request.agents.contains(.codex) == true)
        #expect(server.canContinue)
        server.goOn()

        #expect(wizard.step == .subscription)
        #expect(wizard.form == .waiting)
        #expect(wizard.busyText == "Waiting for new box to connect…")
        let done = wizard.steps.filter { $0.step != .subscription }.allSatisfy { $0.isDone }
        #expect(done)

        let connected = Machine(id: "new-box", name: "new box",
                                connection: MachineConnection(state: .connected, since: Self.now))
        wizard.show(Self.facts(extra: connected, extraScan: ServerScan(machineId: "new-box", readAt: Self.now,
                                                                      installed: [.claude, .codex], signedIn: [.claude])))
        #expect(wizard.showSignIn)
    }

    @Test func closingTheWindowEndsANewServersSetupSessionAndEmptiesThePasswordBox() async {
        let wizard = wizard(.codex, Self.facts())
        wizard.chooseMachine(MachineOption.newServer)
        wizard.next()
        box.text = "pw"
        await wizard.server?.next()
        await wizard.server?.trust()
        await wizard.server?.check()

        wizard.closed()

        #expect(machines.ended == ["session-1"])
        #expect(box.text.isEmpty)
    }

    @Test func nothingCanGoOnBeforeTheScanSaysWhatIsInstalled() {
        let wizard = wizard(.codex, .none)

        #expect(wizard.machineOptions[0].text == "This computer")
        #expect(wizard.machineOptions[0].detail == Texts.english.readingMachine)
        #expect(!wizard.canNext)
    }

    @Test func theTextsFollowTheLanguage() {
        let wizard = wizard(.antigravity, Self.facts())

        wizard.showTexts(.russian)

        #expect(wizard.title == "Добавить подписку Antigravity")
        #expect(wizard.steps[0].name == "Машина")
        #expect(wizard.machineOptions.last?.text == "Новый сервер…")
    }

    /// Waits (up to two seconds) for the model's own tasks to bring `condition` about.
    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }

    /// This computer ("workstation"), build box (connected, Claude and Codex installed) and lab (unreachable); the scan
    /// with what is installed and signed in here and on build box.
    private static func facts(here: [AgentKind] = [.claude, .codex], hereSignedIn: [AgentKind] = [.claude, .codex],
                              serverSignedIn: [AgentKind] = [.claude, .codex], extra: Machine? = nil,
                              extraScan: ServerScan? = nil) -> MachineFacts
    {
        var servers = [ServerScan(machineId: "build-box", readAt: now, installed: [.claude, .codex], signedIn: serverSignedIn)]
        if let extraScan { servers.append(extraScan) }
        let scan = SessionsSnapshot(detailed: false, now: now, installed: here, signedIn: hereSignedIn, servers: servers)
        var machines = [MachineSamples.local, MachineSamples.build, MachineSamples.lab]
        if let extra { machines.append(extra) }
        return MachineFacts(machines: machines, scan: scan)
    }
}
