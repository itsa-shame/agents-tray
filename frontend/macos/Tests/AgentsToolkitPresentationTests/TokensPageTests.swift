import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Agents › MCP server: the tokens table and a token's sheet (docs/mcp-tokens/PLAN.md; the Windows client's
/// TokensPageTests).
@MainActor
struct TokensPageTests {
    private static let en = Texts.english
    private static let tiles = [
        tile("main", "Main", .claude), tile("team", "Team", .claude), tile("codex", "Main", .codex),
    ]
    private static let work = AgentToken(id: "t1", name: "Work",
                                         allowed: AgentSessions(open: true, headless: true, send: true),
                                         subscriptions: ["main", "codex"])
    private static let review = AgentToken(id: "t2", name: "Review", allowed: AgentSessions(open: true, headless: false),
                                           subscriptions: [])

    @Test func aRowSaysWhatTheTokenAllowsAndWhoHasIt() {
        let rows = TokensPage.rows([Self.work, Self.review], selected: "t2", tiles: Self.tiles, Self.en)

        #expect(rows.map(\.name) == ["Work", "Review"])
        #expect(rows.map(\.rights) == ["open and send; run without a terminal", "open"])
        #expect(rows.map(\.subscriptions) == ["Claude · Main, Codex · Main", "none"])
        #expect(rows.map(\.isSelected) == [false, true])
        #expect(rows[0].rowId == "token:Work")
    }

    @Test func aTokenTakesItsSubscriptionsFromTheOthers() {
        let moved = AgentToken(id: "t2", name: "Review", allowed: Self.review.allowed, subscriptions: ["codex"])

        #expect([Self.work, Self.review].with(moved).map(\.subscriptions) == [["main"], ["codex"]])
        let new = TokensPage.new([Self.work], Self.en)
        #expect(new.name == "Token 1" && new.skill)
        #expect(![new].isSame(as: [AgentToken(id: new.id, name: new.name, allowed: new.allowed, subscriptions: [])]))
    }

    @Test func sendingGoesWithOpening() {
        let sheet = Self.sheet(Self.work) { _ in }

        sheet.toggleOpen()
        #expect(!sheet.allowed.send)
        sheet.toggleSend()
        #expect(!sheet.allowed.send)
        sheet.toggleOpen()
        sheet.toggleSend()
        #expect(sheet.allowed.send)
    }

    @Test func theSheetDraftsTheTokenAndCancelDraftsNothing() {
        var kept: [AgentToken] = []
        let sheet = Self.sheet(Self.review) { kept.append($0) }
        #expect(sheet.primaryText == Self.en.configDone)
        #expect(sheet.subscriptionRows.map(\.note) == ["now has the token \"Work\"", "", "now has the token \"Work\""])

        sheet.name = " Second opinion "
        sheet.toggleHeadless()
        #expect(!sheet.skill)
        sheet.toggleSkill()
        sheet.toggle(subscription: "main")
        #expect(sheet.subscriptionRows[0].isChecked)
        sheet.primary()

        #expect(kept == [AgentToken(id: "t2", name: "Second opinion", allowed: AgentSessions(open: true, headless: true),
                                    subscriptions: ["main"], skill: true)])
        Self.sheet(Self.review) { kept.append($0) }.close()
        #expect(kept.count == 1)
    }

    @Test func aTokenNeedsANameOfItsOwnAndSomethingToAllow() {
        let sheet = Self.sheet(Self.review) { _ in }

        sheet.name = "work"
        #expect(sheet.problem == Self.en.tokenNameTaken && !sheet.canPrimary)
        sheet.name = "  "
        #expect(sheet.problem.isEmpty && !sheet.canPrimary)
        sheet.name = "Review"
        sheet.toggleOpen()
        #expect(sheet.problem == Self.en.tokenNothingAllowed && !sheet.canPrimary)
    }

    @Test func aNewTokenIsDraftedAndCannotBeCopiedBeforeItIsSaved() async throws {
        let model = SettingsModel(actions: RecordingActions(), api: BackendAPI(rpc: RecordingRpc()),
                                  machines: FakeMachineActions(), folders: FakeFolderActions(),
                                  memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        var copied: [String] = []
        model.copySecret = { copied.append($0); return true }

        model.addToken()
        try #require(model.sheet as? TokenSheet).primary()
        #expect(model.tokenRows.map(\.name) == ["Token 1"])
        #expect(model.canEditToken && !model.canCopyToken)
        await model.copySelectedToken(entry: false)
        #expect(copied.isEmpty && model.tokenNote.isEmpty)

        model.removeToken()
        #expect(model.tokenRows.isEmpty)
    }

    private static func sheet(_ token: AgentToken, keep: @escaping (AgentToken) -> Void) -> TokenSheet {
        TokenSheet(token, tokens: [work, review], subscriptions: tiles, texts: { en }, keep: keep)
    }

    private static func tile(_ id: String, _ name: String, _ agent: AgentKind) -> AccountRow {
        var row = AccountRow(id: id, name: name, plan: "", isDefault: false, canRemove: true, limits: [], noDataText: nil,
                             updatedText: "")
        row.agent = agent
        return row
    }
}
