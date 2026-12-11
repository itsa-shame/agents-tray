import AgentsTrayProtocol

/// The card's subscriptions: every subscription of every agent installed on its machine (this computer's scan, a
/// server's part of it), Claude's first, this computer's before a server's. A main subscription that is not signed in
/// yet shows too ("New agent" on it starts the agent, which asks for the sign-in). A subscription is the default when its
/// agent is the default agent and it is that agent's default subscription (by key). What a server's tile shows comes
/// from that server: its usage, plan and launch configurations.
enum CardTiles {
    /// `apps`: the launch methods found (each tile's icon and tip line); nil while they are not known.
    static func rows(_ snapshot: SessionsSnapshot, state: PublishedState, texts: Texts, showAgent: Bool,
                     apps: LaunchAppsSnapshot? = nil) -> [AccountRow]
    {
        let accounts = state.accounts
        let defaultAgent = AgentKind.launchDefault(state.config.defaultAgent, installed: snapshot.installed)
        return AgentKind.ordered
            .flatMap(accounts.of)
            .filter { snapshot.installed(on: $0.machineId).contains($0.agent) }
            .map { account in
                let usage = snapshot.usage(of: account)
                let plan = account.agent == .claude
                    ? (account.isMain ? snapshot.mainPlan(on: account.machineId) : nil)
                    : usage?.plan
                let isDefault = defaultAgent == account.agent && account.key == accounts.defaultFor(account.agent)?.key
                let config = state.launchConfigs(on: account.machineId, agent: account.agent)
                    .forSubscription(account.id)?.name ?? ""
                var row = CardRows.account(account, planLabel: plan, usage: usage, isDefault: isDefault, texts: texts,
                                           now: snapshot.now, showAgent: showAgent)
                row.configName = config
                row.configTip = config.isEmpty ? "" : Texts.format(texts.configurationTip, config)
                if let apps {
                    let app = apps.find(apps.resolve(state.config.launchMethods.forSubscription(account.agent, account.key)))
                    row.launchApp = app
                    row.launchTip = app.map { Texts.format(texts.launchMethodTip, texts.appName($0)) } ?? ""
                }
                return row
            }
    }
}
