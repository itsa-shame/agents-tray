import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Decision 21's clean: the three kinds of data, the button naming the server, the result with the kept packages (the
/// Windows client's CleanMachineViewModelTests).
@MainActor
struct CleanMachineModelTests {
    private let actions = FakeMachineActions()

    @Test func everyKindOfDataIsTickedAndTheButtonNamesTheServer() {
        let clean = CleanMachineModel(actions: actions, texts: .english, name: "build box", machineId: "build-box",
                                      session: nil)

        #expect(clean.signIns && clean.transcripts && clean.projects)
        #expect(clean.removesAccount)
        #expect(!clean.keepsSome)
        #expect(clean.buttonText == "Clean build box")
        #expect(clean.intro.contains("build box"))
    }

    @Test func untickingSaysWhatStaysAndTheCleanSendsWhatIsTicked() async {
        let clean = CleanMachineModel(actions: actions, texts: .english, name: "build box", machineId: "build-box",
                                      session: nil)
        clean.toggleSignIns()
        #expect(clean.keepsSome)

        await clean.clean()

        #expect(actions.cleans.count == 1)
        #expect(actions.cleans[0].machineId == "build-box")
        #expect(actions.cleans[0].session == nil)
        #expect(actions.cleans[0].data == CleanData(signIns: false, transcripts: true, projects: true))
        #expect(!clean.isChoosing)
        #expect(clean.resultText == "build box is clean. The tray has forgotten it.")
    }

    @Test func packagesKeptForSomethingElseAreNamed() async {
        let gate = RunGate()
        actions.gate = gate
        let clean = CleanMachineModel(actions: actions, texts: .english, name: "build box", machineId: nil,
                                      session: "session-1")
        var cleaned = 0
        clean.onCleaned = { cleaned += 1 }

        let running = Task { await clean.clean() }
        await gate.asked()
        #expect(clean.run.isRunning)
        gate.answer(MachineRunOutcome(keptPackages: ["git", "curl"]))
        await running.value

        #expect(clean.keptText == "Kept, because something else needs them: git, curl")
        #expect(clean.resultText == Texts.english.cleanDoneContinue)
        #expect(cleaned == 1)

        clean.showTexts(.russian)
        #expect(clean.resultText == Texts.russian.cleanDoneContinue)
        #expect(clean.keptText == Texts.format(Texts.russian.cleanKeptPackages, "git, curl"))
    }

    @Test func aFailedCleanIsToldAndRaisesNoCleaned() async {
        let gate = RunGate()
        actions.gate = gate
        let clean = CleanMachineModel(actions: actions, texts: .english, name: "build box", machineId: "build-box",
                                      session: nil)
        var cleaned = false
        clean.onCleaned = { cleaned = true }

        let running = Task { await clean.clean() }
        await gate.asked()
        gate.answer(MachineRunOutcome(failure: SetupFailure(reason: .helperRefused, detail: "sudo: a password is required")))
        await running.value

        #expect(!cleaned)
        #expect(clean.run.failureTitle == Texts.english.failHelperRefused)
        #expect(clean.resultText == "")
    }
}
