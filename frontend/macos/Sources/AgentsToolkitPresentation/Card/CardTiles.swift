import AgentsToolkitProtocol

/// The card's subscriptions: every subscription of every agent installed on its machine (this computer's scan, a
/// server's part of it), Claude's first, this computer's before a server's. A main subscription that is not signed in
/// yet shows too ("New agent" on it starts the agent, which asks for the sign-in). A subscription is the default when its
/// agent is the default agent and it is that agent's default subscription (by key). What a server's tile shows comes
/// from that server: its usage, plan and launch configurations.
enum CardTiles {
    /// `apps`: the launch methods found (each tile's icon and tip line); nil while they are not known. `machines`: the
    /// stored servers (a server's tile names its machine and is unavailable while the machine is not connected).
    /// A tile's plan: a Claude main one from its credentials, a Claude folder from its sign-in ("Not signed in" before
    /// one), a token none (the row says "token"), a Codex or Antigravity one as the agent reports it.
    static func plan(of account: Account, usage: AccountUsage?, snapshot: SessionsSnapshot, texts: Texts) -> String? {
        guard account.agent == .claude else { return usage?.plan }
        if account.isMain { return snapshot.mainPlan(on: account.machineId) }
        guard account.hasFolder else { return nil }
        guard let signedIn = snapshot.folderPlan(of: account) else { return texts.notSignedIn }
        return signedIn.isEmpty ? nil : signedIn
    }

    /// A server's main Codex or Antigravity subscription its scan does not report signed in: New agent there starts
    /// the agent's sign-in (a server's accounts carry each agent's main one, signed in or not). This computer's are
    /// started as they are.
    static func needsSignIn(_ account: Account, _ snapshot: SessionsSnapshot) -> Bool {
        !account.isLocal && account.isMain && (account.agent == .codex || account.agent == .antigravity)
            && !snapshot.signedIn(on: account.machineId).contains(account.agent)
    }

    static func rows(_ snapshot: SessionsSnapshot, state: PublishedState, texts: Texts, showAgent: Bool,
                     apps: LaunchAppsSnapshot? = nil, machines: [Machine] = []) -> [AccountRow]
    {
        let accounts = state.accounts
        let defaultAgent = AgentKind.launchDefault(state.config.defaultAgent, installed: snapshot.installed)
        return AgentKind.ordered
            .flatMap(accounts.of)
            .filter { snapshot.installed(on: $0.machineId).contains($0.agent) }
            .map { account in
                let usage = snapshot.usage(of: account)
                let plan = Self.plan(of: account, usage: usage, snapshot: snapshot, texts: texts)
                let isDefault = defaultAgent == account.agent && account.key == accounts.defaultFor(account.agent)?.key
                let config = state.launchConfigs(on: account.machineId, agent: account.agent)
                    .forSubscription(account.id)?.name ?? ""
                let machine = account.isLocal ? nil : machines.first { $0.id == account.machineId }
                var row = CardRows.account(account, planLabel: plan, usage: usage, isDefault: isDefault, texts: texts,
                                           now: snapshot.now, showAgent: showAgent, machineName: machine?.name ?? "")
                row.isAvailable = account.isLocal || MachineStates.isAvailable(machine)
                row.needsSignIn = Self.needsSignIn(account, snapshot)
                row.unavailableText = row.isAvailable ? "" : machine.map { MachineStates.unavailableText($0, texts) } ?? ""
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
