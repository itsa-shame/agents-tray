import AgentsToolkitProtocol
import Foundation

/// Settings › Agents › MCP server (docs/mcp-tokens/PLAN.md): the tokens that say what agents may do with other agents
/// through the tray's own MCP server. They are drafted like the other pages; a saved one can be copied.
extension SettingsModel {
    /// The tokens as the page shows them: drafted, else saved.
    public var shownTokens: [AgentToken] { draft.agentTokens ?? config?.agentTokens ?? [] }

    public var tokenRows: [TokenRow] {
        TokensPage.rows(shownTokens, selected: selectedTokenId, tiles: tiles, texts)
    }

    public var canEditToken: Bool { selectedToken != nil }

    /// A token has a text to copy once it is saved.
    public var canCopyToken: Bool { selectedToken.map { config?.agentTokens.find($0.id) != nil } ?? false }

    private var selectedToken: AgentToken? { shownTokens.find(selectedTokenId) }

    public func selectToken(_ id: String) {
        selectedTokenId = id
        tokenNote = ""
    }

    public func addToken() { openTokenSheet(TokensPage.new(shownTokens, texts)) }

    /// ✎ (the selected one) or a double click on a row.
    public func editToken(_ id: String? = nil) {
        if let id { selectToken(id) }
        if let selectedToken { openTokenSheet(selectedToken) }
    }

    public func removeToken() {
        if let selectedToken { changeTokens(shownTokens.without(selectedToken.id)) }
    }

    /// The token, or (`entry`) the server with it as JSON, for another program's MCP settings.
    public func copyToken(entry: Bool) {
        Task { await copySelectedToken(entry: entry) }
    }

    func copySelectedToken(entry: Bool) async {
        guard canCopyToken, let id = selectedTokenId else { return }
        let text = try? await api.settings.agentToken(id: id)
        let copied = text.flatMap { copySecret?(entry ? $0.entry : $0.token) } ?? false
        tokenNote = copied ? texts.tokenCopied : texts.tokenNotCopied
    }

    private func openTokenSheet(_ token: AgentToken) {
        openSheet(TokenSheet(token, tokens: shownTokens, subscriptions: TokensPage.local(tiles),
                             texts: { [weak self] in self?.texts ?? .english },
                             keep: { [weak self] kept in
                                 guard let self else { return }
                                 selectedTokenId = kept.id
                                 changeTokens(shownTokens.with(kept))
                             }))
    }

    private func changeTokens(_ tokens: [AgentToken]) {
        tokenNote = ""
        change { $0.with(agentTokens: tokens) }
    }
}
