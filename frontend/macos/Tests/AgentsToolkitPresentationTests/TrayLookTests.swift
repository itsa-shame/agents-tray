import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The menu-bar icon's face, lamp and tip for what the agents do, and the turns the user has not seen the end of.
struct TrayLookTests {
    private func frames(_ look: TrayLook) -> [TrayLook] { (0..<40).map(look.at) }

    private func session(_ pid: Int, _ status: SessionStatus, machine: String? = nil) -> ActiveSession {
        ActiveSession(pid: pid, sessionId: "s-\(pid)", title: "Site", status: status, cwd: "/p", accountId: "main",
                      startedAt: Date(timeIntervalSince1970: 0), agent: .claude, machineId: machine)
    }

    @Test func withoutSessionsTheIconIsTheMarkAndIdleOnesMakeANeutralFace() {
        #expect(TrayLook(sessions: 0).still.face == .mark)
        #expect(TrayLook(sessions: 3).still.face == .neutral)
        #expect(TrayLook(sessions: 3).still.lampName == nil)
        #expect(!TrayLook(sessions: 3).moves)
    }

    @Test func aWorkingAgentRollsItsEyesAndRestsBetweenTheRolls() {
        let faces = frames(TrayLook(sessions: 3, working: 1)).map(\.face)

        #expect(faces.first == .eyesDown)
        #expect(Set(faces) == [.eyesDown, .eyesLeft, .eyesUpLeft, .eyesUp, .eyesUpRight, .eyesRight])
        #expect(faces.filter { $0 == .eyesDown }.count > faces.count / 3)
        #expect(Set(faces.map(\.name)) == ["rolling"])
    }

    @Test func aWaitingAgentIsSurprisedUnderAPulsingLampAlsoWhileAnotherWorks() {
        let shown = frames(TrayLook(sessions: 3, working: 1, waiting: 1, finished: 1))

        #expect(shown.allSatisfy { $0.face == .surprised && $0.lampName == "yellow" })
        #expect(Set(shown.map(\.lamp)).count > 2)
    }

    @Test func aFinishedTurnLightsASteadyLamp() {
        let look = TrayLook(sessions: 1, finished: 1)

        #expect(!look.moves && look.still.face == .neutral && look.still.lampName == "green")
        #expect(Set(frames(TrayLook(sessions: 2, working: 1, finished: 1)).map(\.lamp)).count == 1)
    }

    @Test func theTipNamesWhatIsThere() {
        let texts = Texts.for(.en)
        #expect(texts.tooltip(TrayLook(sessions: 0)) == "Agents · no active sessions")
        #expect(texts.tooltip(TrayLook(sessions: 3, working: 1, waiting: 2))
            == "Agents · 3 sessions · 1 working · 2 waiting for you")
        #expect(texts.tooltip(TrayLook(sessions: 1, finished: 1)) == "Agents · 1 session · 1 finished")
    }

    @Test func aTurnThatEndedCountsUntilTheUserLooksOrTheNextTurnStarts() {
        let ended = FinishedTurns.none.next([session(1, .busy), session(2, .idle)], seen: false)
            .next([session(1, .idle), session(2, .idle)], seen: false)

        #expect(ended.count == 1)
        #expect(ended.next([session(1, .idle)], seen: false).count == 1)
        #expect(ended.next([session(1, .busy)], seen: false).count == 0)
        #expect(ended.next([session(1, .waiting)], seen: false).count == 0)
        #expect(ended.next([], seen: false).count == 0)
        let seen = ended.next([session(1, .idle)], seen: true)
        #expect(seen.count == 0 && seen.next([session(1, .idle)], seen: false).count == 0)
    }

    @Test func theSameProcessNumberOnAServerIsAnotherSession() {
        let turns = FinishedTurns.none.next([session(1, .busy, machine: "build")], seen: false)

        #expect(turns.next([session(1, .idle)], seen: false).count == 0)
        #expect(turns.next([session(1, .idle, machine: "build")], seen: false).count == 1)
    }

    @Test func mcpFindsTheTraysOwnServerAndNotTheLaunchMethod() {
        let nodes = SettingsTree.nodes(shortcuts: false)
        let index = SettingsSearch.index(nodes, subscriptions: [])

        #expect(SettingsSearch.match(nodes, index, query: "mcp").hits.contains(.mcp))
        #expect(SettingsSearch.match(nodes, index, query: "без терминала").hits.contains(.mcp))
        #expect(!SettingsSearch.match(nodes, index, query: "mcp").hits.contains(.method))
    }
}
