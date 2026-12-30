import AgentsToolkitProtocol
import Foundation

/// A row of the tokens table: a click selects it, a double click opens its sheet.
public struct TokenRow: Identifiable, Equatable, Sendable {
    public let id: String
    public let name: String
    /// What it allows, in a few words.
    public let rights: String
    /// The subscriptions that have it, by agent and name.
    public let subscriptions: String
    public let isSelected: Bool

    /// The row's id for the test engine: tokens' own ids are made up anew each time.
    public var rowId: String { "token:\(name)" }
}

/// A subscription in a token's sheet: ticked when it has the token.
public struct TokenSubscriptionRow: Identifiable, Equatable, Sendable {
    public let id: String
    public let text: String
    /// Which other token it has now and would lose; empty otherwise.
    public let note: String
    public let isChecked: Bool

    public var rowId: String { "token-subscription:\(id)" }
}

/// What Settings › Agents › MCP server shows of the tokens (docs/mcp-tokens/PLAN.md; the Windows client's TokensPage).
public enum TokensPage {
    public static func rows(_ tokens: [AgentToken], selected: String?, tiles: [AccountRow], _ texts: Texts) -> [TokenRow] {
        tokens.map { token in
            TokenRow(id: token.id, name: token.name, rights: rights(token.allowed, texts),
                     subscriptions: subscriptions(of: token, tiles: tiles, texts), isSelected: token.id == selected)
        }
    }

    /// "open and send; run without a terminal".
    public static func rights(_ allowed: AgentSessions, _ texts: Texts) -> String {
        let open = allowed.open ? [allowed.send ? texts.tokenAllowsSend : texts.tokenAllowsOpen] : []
        return (open + (allowed.headless ? [texts.tokenAllowsHeadless] : [])).joined(separator: "; ")
    }

    /// The subscriptions a token can be given: this computer's.
    public static func local(_ tiles: [AccountRow]) -> [AccountRow] { tiles.filter(\.isLocal) }

    public static func name(of tile: AccountRow) -> String { "\(tile.agent.displayName) · \(tile.name)" }

    /// A token to start from: the first free "Token n", which may open sessions and brings the skill.
    public static func new(_ tokens: [AgentToken], _ texts: Texts) -> AgentToken {
        let names = (1...).lazy.map { Texts.format(texts.newTokenName, String($0)) }
        let name = names.first { !tokens.isTaken($0, except: "") } ?? ""
        return AgentToken(id: UUID().uuidString.replacingOccurrences(of: "-", with: "").lowercased(), name: name,
                          allowed: AgentSessions(open: true, headless: false), subscriptions: [], skill: true)
    }

    private static func subscriptions(of token: AgentToken, tiles: [AccountRow], _ texts: Texts) -> String {
        let names = local(tiles).filter { token.subscriptions.contains($0.id) }.map(name)
        return names.isEmpty ? texts.tokenNoSubscriptions : names.joined(separator: ", ")
    }
}

/// AgentsToolkit.Domain.Config.Tokens.AgentTokens: the user's tokens in the order they were made. A subscription has one
/// of them or none, since its settings hold one entry.
extension [AgentToken] {
    public func find(_ id: String?) -> AgentToken? { first { $0.id == id } }

    /// The token a subscription's settings hold; nil when it was given none.
    public func token(for accountId: String) -> AgentToken? { first { $0.subscriptions.contains(accountId) } }

    /// With the token, new or changed; the subscriptions it names are taken from the others.
    public func with(_ token: AgentToken) -> [AgentToken] {
        let others = map { item in
            item.id == token.id ? token : AgentToken(
                id: item.id, name: item.name, allowed: item.allowed,
                subscriptions: item.subscriptions.filter { !token.subscriptions.contains($0) }, skill: item.skill)
        }
        return find(token.id) == nil ? others + [token] : others
    }

    public func without(_ id: String) -> [AgentToken] { filter { $0.id != id } }

    /// Whether another token has the name.
    public func isTaken(_ name: String, except id: String) -> Bool {
        let name = name.trimmingCharacters(in: .whitespacesAndNewlines).lowercased()
        return contains { $0.id != id && $0.name.lowercased() == name }
    }

    /// By value, the subscriptions' order aside.
    public func isSame(as other: [AgentToken]) -> Bool {
        count == other.count && zip(self, other).allSatisfy { mine, theirs in
            mine.id == theirs.id && mine.name == theirs.name && mine.allowed == theirs.allowed
                && mine.skill == theirs.skill && Set(mine.subscriptions) == Set(theirs.subscriptions)
        }
    }
}
