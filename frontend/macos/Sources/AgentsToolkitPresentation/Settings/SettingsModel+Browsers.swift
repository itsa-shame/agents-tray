import AgentsToolkitProtocol
import Foundation

/// The Subscriptions page's browser profile (docs/chrome-profiles/PLAN.md): under the table, for the selected
/// subscription of this computer, the Chrome or Edge profile the tray opens for it (drafted like the rest of the page),
/// Open browser and New profile. Claude in Chrome connects to the session of the account the extension is signed in to,
/// so a Claude subscription with a profile starts with the browser tools on; for Codex and Antigravity the profile is
/// only opened. The browsers are read when a subscription of this computer is first shown selected (the window opened
/// again reads them again) and after a new profile. The Windows client's SettingsViewModel.Browsers.
extension SettingsModel {
    /// A subscription of this computer is selected: a browser runs where the person sits.
    public var showBrowser: Bool { selectedSubscription?.isLocal == true }

    /// None, then each installed browser's profiles (Claude's rows mark where the extension is).
    public var browserOptions: [BrowserOption] {
        BrowserProfilePage.options(browsers, chosen: browserProfile(of: selectedSubscription),
                                   agent: selectedSubscription?.agent, texts: texts)
    }

    /// The select's value: the chosen profile's key, or none.
    public var selectedBrowserOption: String {
        browserProfile(of: selectedSubscription).map(BrowserProfilePage.keyOf) ?? BrowserProfilePage.none
    }

    /// What the profile does for the selected subscription's agent.
    public var browserHelp: String { BrowserProfilePage.help(selectedSubscription?.agent, texts) }

    /// Neither Chrome nor Edge was found (once they were read).
    public var hasNoBrowsers: Bool { showBrowser && browsersRead && browsers.browsers.isEmpty }

    public var canOpenBrowser: Bool { browserProfile(of: selectedSubscription) != nil }

    public var canCreateBrowserProfile: Bool {
        showBrowser && !browsers.browsers.isEmpty && !creatingBrowserProfile
    }

    /// The profiles the page shows: the drafted ones, else the saved ones.
    var shownBrowsers: [SubscriptionBrowser] { draft.browsers ?? config?.browsers ?? [] }

    /// The select: the profile is drafted for the selected subscription (none clears it).
    public func chooseBrowserProfile(_ key: String?) {
        guard let tile = selectedSubscription, tile.isLocal else { return }
        let profile = BrowserProfilePage.profileOf(key)
        change { $0.with(browsers: shownBrowsers.with(tile.key, profile)) }
    }

    public func openBrowser() {
        if let profile = browserProfile(of: selectedSubscription) { actions?.openBrowser(profile) }
    }

    /// A new profile in the browser of the chosen one (else the first found), drafted for the subscription.
    public func newBrowserProfile() {
        guard let tile = selectedSubscription, tile.isLocal, let first = browsers.browsers.first,
              !creatingBrowserProfile
        else { return }
        let browser = browserProfile(of: tile).map(\.browser).flatMap { chosen in
            browsers.browsers.contains { $0.browser == chosen } ? chosen : nil
        } ?? first.browser
        creatingBrowserProfile = true
        Task {
            if let profile = await actions?.createBrowserProfile(browser: browser, agent: tile.agent, accountId: tile.id) {
                change { $0.with(browsers: shownBrowsers.with(tile.key, profile)) }
                refreshBrowsers()
            }
            creatingBrowserProfile = false
        }
    }

    /// The first selection of a subscription of this computer reads the browsers.
    func loadBrowsersIfNeeded() {
        if !browsersRead, showBrowser { refreshBrowsers() }
    }

    func refreshBrowsers() {
        guard !loadingBrowsers, let actions else { return }
        loadingBrowsers = true
        Task {
            browsers = await actions.listBrowsers()
            loadingBrowsers = false
            browsersRead = true
        }
    }

    /// The settings closed: the browsers are read again at the next opening.
    func forgetBrowsers() {
        browsersRead = false
    }

    private func browserProfile(of tile: AccountRow?) -> BrowserProfile? {
        guard let tile, tile.isLocal else { return nil }
        return shownBrowsers.profile(for: tile.key)
    }
}
