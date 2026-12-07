import AgentsTrayProtocol

/// The card's subscriptions: every subscription of every installed agent, Claude's first. A main subscription that is
/// not signed in yet shows too ("New agent" on it starts the agent, which asks for the sign-in). A subscription is the
/// default when its agent is the default agent and it is that agent's default subscription.
enum CardTiles {
    static func rows(_ snapshot: SessionsSnapshot, state: PublishedState, texts: Texts, showAgent: Bool) -> [AccountRow] {
        let accounts = state.accounts
        let defaultAgent = AgentKind.launchDefault(state.config.defaultAgent, installed: snapshot.installed)
        return AgentKind.ordered.filter(snapshot.installed.contains)
            .flatMap(accounts.of)
            .map { account in
                let usage = snapshot.usage[account.id]
                let plan = account.agent == .claude ? (account.isMain ? snapshot.mainPlan : nil) : usage?.plan
                let isDefault = defaultAgent == account.agent && account.id == accounts.defaultFor(account.agent)?.id
                let config = state.config.launchConfigs.configs(for: account.agent).forSubscription(account.id)?.name ?? ""
                var row = CardRows.account(account, planLabel: plan, usage: usage, isDefault: isDefault, texts: texts,
                                           now: snapshot.now, showAgent: showAgent)
                row.configName = config
                row.configTip = config.isEmpty ? "" : Texts.format(texts.configurationTip, config)
                return row
            }
    }
}
