import AgentsToolkitProtocol
import Foundation

/// After a subscription of this computer is added (docs/chrome-profiles/PLAN.md): its browser profile, chosen among
/// Chrome's and Edge's or made new (Claude's with the extension's store page). Done saves the choice; closing the window
/// skips it, and Settings › Subscriptions has it later. A server's subscription closes the window as before. The
/// Windows client's AddSubscriptionViewModel.Browser.
extension AddSubscriptionModel {
    public var showBrowserForm: Bool { form == .browser }

    /// "Choose a browser profile for Work, …"
    public var browserIntro: String { Texts.format(texts.browserStepIntro, addedName) }

    public var browserHelp: String { BrowserProfilePage.help(agent, texts) }

    /// None, then each installed browser's profiles (a Claude subscription's rows mark where the extension is).
    public var browserOptions: [BrowserOption] {
        BrowserProfilePage.options(browsers, chosen: browserProfile, agent: agent, texts: texts)
    }

    public var selectedBrowserOption: String {
        browserProfile.map(BrowserProfilePage.keyOf) ?? BrowserProfilePage.none
    }

    /// Neither Chrome nor Edge was found (once they were read).
    public var hasNoBrowsers: Bool { browsersRead && browsers.browsers.isEmpty }

    public var canCreateBrowserProfile: Bool { !browsers.browsers.isEmpty && !creatingBrowserProfile }

    /// The subscription `id` (named `name`) was added here: its browser profile next.
    func startBrowserForm(id: String, name: String) {
        addedId = id
        addedName = name
        browserProfile = nil
        browsersRead = false
        form = .browser
        Task {
            browsers = await actions.listBrowsers()
            browsersRead = true
        }
    }

    public func chooseBrowserProfile(_ key: String?) {
        browserProfile = BrowserProfilePage.profileOf(key)
    }

    /// A new profile in the chosen profile's browser (else the first found), chosen for the subscription.
    public func newBrowserProfile() {
        guard canCreateBrowserProfile, showBrowserForm, let first = browsers.browsers.first else { return }
        let browser = browserProfile.map(\.browser).flatMap { chosen in
            browsers.browsers.contains { $0.browser == chosen } ? chosen : nil
        } ?? first.browser
        creatingBrowserProfile = true
        Task {
            if let profile = await actions.createBrowserProfile(browser: browser, agent: agent, accountId: addedId) {
                browserProfile = profile
                browsers = await actions.listBrowsers()
            }
            creatingBrowserProfile = false
        }
    }

    /// Done: the chosen profile saved for the subscription, then the window closes.
    func finishBrowserForm() {
        if let profile = browserProfile { actions.setBrowserProfile(accountId: addedId, profile: profile) }
        close()
    }
}
