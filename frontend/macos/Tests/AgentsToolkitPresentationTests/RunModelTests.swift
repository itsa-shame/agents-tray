import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A run's planned steps, the reports applied to them, its output and the way it ended (the Windows client's
/// RunViewModelTests).
@MainActor
struct RunModelTests {
    @Test func aSetupPlansEachStepAndAnAgentStepPerAgentInOrder() {
        let steps = RunSteps.setUp([.claude, .codex])

        #expect(steps.map(\.step) == [.prepare, .packages, .serviceUser, .linger, .helper, .upload, .agent, .agent,
                                      .record, .verify])
        #expect(steps.compactMap(\.agent) == [.claude, .codex])
        #expect(RunSteps.update().map(\.step) == [.probe, .upload, .record, .verify])
        #expect(RunSteps.clean().map(\.step) == [.clean, .confirm])
    }

    @Test func reportsFillTheirStepAnAgentsItsAgentAndAnUnplannedOneGoesLast() {
        var steps = RunSteps.setUp([.claude, .codex])

        steps = RunSteps.apply(steps, MachineProgress(run: "r", step: .agent, state: .done, agent: .codex))
        steps = RunSteps.apply(steps, MachineProgress(run: "r", step: .packages, state: .running, output: "Get:1"))
        steps = RunSteps.apply(steps, MachineProgress(run: "r", step: .confirm, state: .done))

        #expect(steps.first { $0.agent == .codex }?.state == .done)
        #expect(steps.first { $0.agent == .claude }?.state == nil)
        #expect(steps.first { $0.step == .packages }?.output == ["Get:1"])
        #expect(steps.last?.step == .confirm)
        #expect(RunSteps.current(steps)?.step == .packages)
    }

    @Test func aStepKeepsItsLastLinesOnly() {
        var step = RunStep(step: .packages)
        for index in 0..<(RunStep.maxLines + 5) {
            step = step.with(MachineProgress(run: "r", step: .packages, state: .running, output: "line \(index)"))
        }

        #expect(step.output.count == RunStep.maxLines)
        #expect(step.output.first == "line 5")
    }

    @Test func theListFollowsItsOwnRunOnlyAndShowsTheRunningStepsOutput() {
        let run = RunModel(texts: .english)
        run.start(id: "add-1", planned: RunSteps.clean())

        run.apply(MachineProgress(run: "other", step: .clean, state: .done))
        run.apply(MachineProgress(run: "add-1", step: .clean, state: .running, output: "stopping sessions"))

        #expect(run.isRunning)
        #expect(run.rows[0].isRunning)
        #expect(run.rows[0].isCurrent)
        #expect(run.rows[1].isWaiting)
        #expect(run.output == "stopping sessions")
        #expect(run.rows[0].key == "clean")
    }

    @Test func aFailureNamesItsStepSaysWhatToDoAndKeepsTheRawDetailApart() {
        let run = RunModel(texts: .english)
        run.start(id: "add-1", planned: RunSteps.setUp([.claude]))
        let failure = SetupFailure(reason: .stepFailed, detail: "E: Hash Sum mismatch\n", step: .packages)
        run.apply(MachineProgress(run: "add-1", step: .packages, state: .failed, failure: failure))

        run.end(failure)

        #expect(!run.isRunning)
        #expect(run.failureTitle == "Stopped at “Packages”:")
        #expect(run.failureText == Texts.english.failStepFailed)
        #expect(run.failureDetail == "E: Hash Sum mismatch")
        #expect(run.failureReason == .stepFailed)
        #expect(run.rows.first { $0.key == "packages" }?.isFailed == true)
        #expect(run.rows.first { $0.key == "agent:Claude" } != nil)

        run.showTexts(.russian)
        #expect(run.failureTitle == "Остановлено на шаге «Пакеты»:")
        #expect(run.failureText == Texts.russian.failStepFailed)
        #expect(run.failureDetail == "E: Hash Sum mismatch")
    }

    @Test func skippedAndUnavailableStepsSaySo() {
        let run = RunModel(texts: .english)
        run.start(id: "add-1", planned: RunSteps.setUp([]))
        run.apply(MachineProgress(run: "add-1", step: .linger, state: .unavailable))
        run.apply(MachineProgress(run: "add-1", step: .packages, state: .skipped))

        #expect(run.rows.first { $0.key == "linger" }?.note == "not available on this server")
        #expect(run.rows.first { $0.key == "packages" }?.note == "nothing to do")
        #expect(run.rows.first { $0.key == "linger" }?.isPassed == true)
    }

    @Test func theFeedHandsReportsToTheRunsStillFollowed() {
        let feed = RunProgressFeed()
        let followed = RunModel(texts: .english)
        let dropped = RunModel(texts: .english)
        followed.start(id: "a", planned: RunSteps.clean())
        dropped.start(id: "a", planned: RunSteps.clean())
        feed.follow(followed)
        feed.follow(dropped)
        feed.stopFollowing(dropped)

        feed.report(MachineProgress(run: "a", step: .clean, state: .done))

        #expect(followed.rows[0].isDone)
        #expect(dropped.rows[0].isWaiting)
    }
}
