import AgentsToolkitProtocol
import Foundation
import Observation

/// A token's sheet (docs/mcp-tokens/PLAN.md; the Windows client's TokenSheetViewModel), opened by "+", ✎ or a double
/// click on its row: its name, what an agent with it may do, whether it brings the skill, and the subscriptions that
/// have it. Add / Done drafts the token (OK / Apply save it, and a new one gets its text then); Cancel drops what was changed here.
@MainActor
@Observable
public final class TokenSheet: SettingsSheet {
    public let isNew: Bool
    /// The name as typed.
    public var name: String
    /// `send` only with `open`: there is no prompt to send without a session.
    public private(set) var allowed: AgentSessions
    /// The subscriptions' agents also get the skill that tells when and how to use the server.
    public private(set) var skill: Bool
    public var onClose: (() -> Void)?
    private var given: [String]
    @ObservationIgnored private let token: AgentToken
    @ObservationIgnored private let tokens: [AgentToken]
    @ObservationIgnored private let subscriptions: [AccountRow]
    @ObservationIgnored private let texts: () -> Texts
    @ObservationIgnored private let keep: (AgentToken) -> Void
    private var closed = false

    /// - Parameters:
    ///   - token: one of `tokens` (those the page shows), or a new one.
    ///   - subscriptions: this computer's.
    ///   - keep: drafts the token.
    public init(_ token: AgentToken, tokens: [AgentToken], subscriptions: [AccountRow], texts: @escaping () -> Texts,
                keep: @escaping (AgentToken) -> Void)
    {
        self.token = token
        self.tokens = tokens
        self.subscriptions = subscriptions
        self.texts = texts
        self.keep = keep
        isNew = tokens.find(token.id) == nil
        name = token.name
        allowed = token.allowed
        given = token.subscriptions
        skill = token.skill
    }

    public var subscriptionRows: [TokenSubscriptionRow] {
        subscriptions.map { tile in
            let other = tokens.token(for: tile.id).flatMap { $0.id == token.id ? nil : $0 }
            return TokenSubscriptionRow(id: tile.id, text: TokensPage.name(of: tile),
                                        note: other.map { Texts.format(texts().tokenTakenFrom, $0.name) } ?? "",
                                        isChecked: given.contains(tile.id))
        }
    }

    /// Why the token cannot be kept as it is; empty while it can, and for a name that is not typed yet.
    public var problem: String {
        if tokens.isTaken(name, except: token.id) { return texts().tokenNameTaken }
        return allowed.any ? "" : texts().tokenNothingAllowed
    }

    public var id: String { "token" }
    public var title: String { isNew ? texts().newTokenTitle : Texts.format(texts().editTokenTitle, token.name) }
    public var steps: [SheetStep] { [] }
    public var canGoBack: Bool { false }
    public var primaryText: String? { isNew ? texts().configAdd : texts().configDone }
    public var primaryId: String { "token-done" }
    public var canPrimary: Bool { !trimmedName.isEmpty && problem.isEmpty }
    public var closeText: String { texts().cancel }
    public var busyText: String? { nil }

    private var trimmedName: String { name.trimmingCharacters(in: .whitespacesAndNewlines) }

    public func toggleOpen() {
        allowed = AgentSessions(open: !allowed.open, headless: allowed.headless, send: allowed.send).normalized
    }

    public func toggleSend() {
        allowed = AgentSessions(open: allowed.open, headless: allowed.headless, send: !allowed.send).normalized
    }

    public func toggleHeadless() {
        allowed = AgentSessions(open: allowed.open, headless: !allowed.headless, send: allowed.send)
    }

    public func toggleSkill() { skill.toggle() }

    public func toggle(subscription id: String) {
        given = given.contains(id) ? given.filter { $0 != id } : given + [id]
    }

    public func back() {}

    public func primary() {
        guard canPrimary else { return }
        keep(AgentToken(id: token.id, name: trimmedName, allowed: allowed, subscriptions: given, skill: skill))
        close()
    }

    public func go(to key: String) {}

    public func close() {
        guard !closed else { return }
        closed = true
        onClose?()
    }
}
