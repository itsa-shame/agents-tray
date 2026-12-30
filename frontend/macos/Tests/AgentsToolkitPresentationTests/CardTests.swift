import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

struct TileLayoutTests {
    @Test func theNumberPicksTheViewUntilOneIsChosen() {
        #expect(TileLayout.defaultView(4) == .row)
        #expect(TileLayout.defaultView(5) == .twoRows)
        #expect(TileLayout.defaultView(17) == .list)
    }

    @Test func tilesTurnPagesOfFour() {
        let layout = TileLayout.of(count: 6, view: .row)
        #expect(layout.pageCount == 2)
        #expect(layout.pageRows(Array(1...6), page: 1) == [[5, 6]])
        #expect(layout.pageOf(5) == 1)
        #expect(layout.clampPage(9) == 1)
    }

    @Test func iconsSplitIntoTwoRowsTheLongerFirst() {
        let layout = TileLayout.of(count: 5, view: .twoRows)
        #expect(layout.rows == [3, 2])
        #expect(layout.split(Array(1...5)) == [[1, 2, 3], [4, 5]])
    }

    @Test func aLimitCrossedSwitchesTheViewOnce() {
        #expect(TileLayout.autoSwitch(previous: 4, count: 5, view: .row) == .twoRows)
        #expect(TileLayout.autoSwitch(previous: 16, count: 17, view: .twoRows) == .list)
        #expect(TileLayout.autoSwitch(previous: 5, count: 6, view: .row) == nil)
    }
}

struct CardRowsTests {
    private let now = Date(timeIntervalSince1970: 1_794_917_000)

    @Test func aSessionLineNamesItsContextStateAndFolder() {
        let session = ActiveSession(pid: 41, sessionId: "s1", title: "Add dark mode", status: .busy,
                                    cwd: "/home/user/Projects/site", accountId: "main", contextPercent: 85,
                                    usedTokens: 412_000, windowTokens: 1_000_000, startedAt: now, agent: .claude)
        let accounts = AccountsState(accounts: [], defaultAccountId: "main", defaultCodexAccountId: "codex",
                                     defaultAntigravityAccountId: "antigravity")

        let row = CardRows.session(session, texts: .english, accounts: accounts, showAgent: true)

        #expect(row.details == "Claude · 412k of 1M · \(Texts.english.working) · site")
        #expect(row.percentText == "85%")
        #expect(row.warn)
    }

    @Test func aLimitAtNinetyFivePercentIsCritical() {
        let account = Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude)
        let usage = AccountUsage(accountId: "main", windows: [
            UsageWindow(window: .fiveHour, state: WindowState(percent: 95, resetsAt: now.addingTimeInterval(3_600), isReset: false)),
            UsageWindow(window: .weekly, state: WindowState(percent: 40, isReset: false))
        ], observedAt: now)

        let row = CardRows.account(account, planLabel: "Max 5x", usage: usage, isDefault: true, texts: .english,
                                   now: now, showAgent: false)

        #expect(row.name == Texts.english.mainAccountName)
        #expect(row.fiveHourRing?.level == .critical)
        #expect(row.longRing?.percent == 40)
        #expect(row.launchName == "Claude · \(Texts.english.mainAccountName)")
    }

    @Test func pinsComeFirstWithoutLengtheningRecent() {
        let recent = (1...6).map {
            RecentSession(sessionId: "r\($0)", title: "t\($0)", cwd: "/p", lastActivity: now, agent: .claude,
                          promptText: "")
        }
        let pin = PinnedSession(id: "old", agent: .claude, title: "Pinned", cwd: "/p", lastActivity: now)

        let list = RecentList.compose(recent, pins: [pin], runningIds: ["r1"], count: 5)

        #expect(list.map(\.session.sessionId) == ["old", "r1", "r2", "r3", "r4"])
        #expect(list.first?.pinned == true)
    }

    @Test func rowsKeepTheirMachineAndSendItBack() {
        let accounts = AccountsState(accounts: [], defaultAccountId: "main", defaultCodexAccountId: "codex",
                                     defaultAntigravityAccountId: "antigravity")
        let active = ActiveSession(pid: 41, sessionId: "s1", title: "Add dark mode", status: .busy,
                                   cwd: "/home/user/Projects/site", accountId: "main", startedAt: now, agent: .claude,
                                   machineId: "build-server")
        let local = ActiveSession(pid: 42, sessionId: "s2", title: "Local", status: .idle, cwd: "/home/user/Projects/site",
                                  accountId: "main", startedAt: now, agent: .claude)
        let account = Account(id: "main", name: "Main", isMain: true, createdAt: now, agent: .claude,
                              machineId: "build-server")
        let finished = RecentSession(sessionId: "abc", title: "Release notes", cwd: "/home/user/site",
                                     lastActivity: now.addingTimeInterval(-7_200), agent: .claude, promptText: "",
                                     machineId: "build-server")

        let session = CardRows.session(active, texts: .english, accounts: accounts, showAgent: false)
        let tile = CardRows.account(account, planLabel: nil, usage: nil, isDefault: false, texts: .english, now: now,
                                    showAgent: false)
        let recent = CardRows.recent(finished, texts: .english, now: now, showAgent: false, pinned: false)

        #expect(session.machineId == "build-server")
        #expect(session.stop.machineId == "build-server")
        #expect(CardRows.session(local, texts: .english, accounts: accounts, showAgent: false).machineId == nil)
        #expect(tile.newAgentRequest(folder: "/home/user").machineId == "build-server")
        #expect(recent.session.machineId == "build-server")
    }
}

struct MarkPathTests {
    @Test func theRobotFillsItsBox() {
        let path = MarkPath.path(Marks.robot, designSize: Marks.robotSize, size: 32)
        let box = path.boundingBox
        #expect(box.minX >= 0 && box.maxX <= 32 && box.minY >= 0 && box.maxY <= 32)
        #expect(box.width > 24)
    }

    @Test func everyAgentHasAMark() {
        for agent in AgentKind.ordered {
            #expect(!MarkPath.path(Marks.agent(agent).path, designSize: Marks.agentSize, size: 24).isEmpty)
        }
    }
}
