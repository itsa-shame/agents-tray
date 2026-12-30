import AgentsToolkitPresentation
import AgentsToolkitProtocol

/// This computer's browsers (docs/chrome-profiles/PLAN.md): listed for the Subscriptions page and the Add subscription
/// window, a profile opened (the tile's menu, the page) or made, a subscription's profile saved. Failures are told in
/// an alert (the Windows client's AgentActions.Browsers).
extension AppActions {
    func listBrowsers() async -> BrowserInventory {
        do {
            return try await backend.api.browsers.list()
        } catch {
            ClientLog.shared.error("browsers: could not list them: \(error.localizedDescription)")
            return .none
        }
    }

    func openBrowser(_ profile: BrowserProfile) {
        run(texts.actionError) { [backend] in try await backend.api.browsers.open(profile: profile) }
    }

    func createBrowserProfile(browser: BrowserKind, agent: AgentKind, accountId: String) async -> BrowserProfile? {
        let created: NewBrowserProfile
        do {
            created = try await backend.api.browsers.create(browser: browser, agent: agent, accountId: accountId)
        } catch {
            ClientLog.shared.error("browsers: could not make a profile: \(error.localizedDescription)")
            created = NewBrowserProfile(outcome: .failed(LaunchOutcome.Failed(error: error.localizedDescription)))
        }
        if created.profile == nil { await tell(created.outcome, errorTitle: texts.actionError) }
        return created.profile
    }

    /// The profile of a subscription of this computer (its key is its id), saved with the others.
    func setBrowserProfile(accountId: String, profile: BrowserProfile) {
        change { [backend] in
            try await backend.api.settings.apply(
                draft: SettingsDraft(browsers: backend.state.config.browsers.with(accountId, profile)))
        }
    }
}
