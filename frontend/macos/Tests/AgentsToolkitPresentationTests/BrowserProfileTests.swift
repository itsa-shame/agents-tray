import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A subscription's browser profile (docs/chrome-profiles/PLAN.md): the select's options, the Subscriptions page's
/// section, the Add subscription window's last step, the tile's "Open browser" and the variable the tray sets (the
/// Windows client's BrowserProfilePageTests, SettingsViewModel.Browsers, AddSubscriptionViewModelTests, TrayMenusTests).
@MainActor
struct BrowserProfileTests {
    private static let now = RemoteSamples.now
    private static let en = Texts.english
    private static let found = BrowserInventory(browsers: [
        InstalledBrowser(browser: .chrome, profiles: [
            BrowserProfileInfo(folder: "Default", name: "Personal", hasClaudeExtension: false),
            BrowserProfileInfo(folder: "Profile 2", name: "Work", hasClaudeExtension: true)
        ]),
        InstalledBrowser(browser: .edge, profiles: [
            BrowserProfileInfo(folder: "Default", name: "Default", hasClaudeExtension: false)
        ])
    ])
    private static let work = BrowserProfile(browser: .chrome, folder: "Profile 2")
    private static let addedAnswer = #"""
    {"value":{"accounts":[
    {"id":"main","name":"Main","isMain":true,"createdAt":"2026-11-17T12:03:20+00:00","agent":"claude","isMaster":true},
    {"id":"team","name":"Team","isMain":false,"createdAt":"2026-11-17T12:03:20+00:00","agent":"claude"}],
    "defaultAccountId":"main","defaultCodexAccountId":"codex","defaultAntigravityAccountId":"antigravity"}}
    """#

    private let actions = RecordingActions()

    // MARK: The select

    @Test func noneComesFirstThenEachBrowsersProfilesAndClaudesRowsMarkTheExtension() {
        let claude = BrowserProfilePage.options(Self.found, chosen: nil, agent: .claude, texts: Self.en)
        let codex = BrowserProfilePage.options(Self.found, chosen: nil, agent: .codex, texts: Self.en)

        #expect(claude.map(\.value) == ["", "chrome/Default", "chrome/Profile 2", "edge/Default"])
        #expect(claude.map(\.text) == [
            "None", "Google Chrome · Personal (Default)", "Google Chrome · Work (Profile 2) · Claude in Chrome",
            "Microsoft Edge · Default"
        ])
        #expect(codex[2].text == "Google Chrome · Work (Profile 2)")
    }

    @Test func aChosenProfileTheBrowserNoLongerListsStaysAsAnOption() {
        let gone = BrowserProfile(browser: .chrome, folder: "AgentsToolkit-work")

        let options = BrowserProfilePage.options(.none, chosen: gone, agent: .claude, texts: Self.en)

        #expect(options.map(\.value) == ["", "chrome/AgentsToolkit-work"])
        #expect(options[1].text == "Google Chrome · AgentsToolkit-work (not found)")
    }

    @Test(arguments: [("chrome/Profile 2", BrowserKind.chrome, "Profile 2"), ("edge/Default", BrowserKind.edge, "Default")])
    func anOptionsValueReadsBackAsItsProfile(key: String, browser: BrowserKind, folder: String) {
        let profile = BrowserProfile(browser: browser, folder: folder)

        #expect(BrowserProfilePage.profileOf(key) == profile)
        #expect(BrowserProfilePage.keyOf(profile) == key)
    }

    @Test(arguments: ["", "firefox/Default", "chrome/../x", "chrome", "chrome/", "/Default", "chrome/a:b"])
    func noneOrAValueThatIsNotAProfileReadsAsNone(key: String) {
        #expect(BrowserProfilePage.profileOf(key) == nil)
    }

    @Test func theHelpSaysWhatTheProfileDoesForEachAgent() {
        #expect(BrowserProfilePage.help(.claude, Self.en).contains("CLAUDE_CODE_ENABLE_CFC"))
        #expect(BrowserProfilePage.help(.codex, Self.en).hasPrefix("The tray only opens this profile."))
        #expect(BrowserProfilePage.help(.antigravity, Self.en).contains("remote debugging"))
        #expect(BrowserProfilePage.help(nil, Self.en).isEmpty)
        #expect(BrowserProfilePage.help(.codex, .russian).hasPrefix("Трей только открывает этот профиль."))
    }

    @Test func aSubscriptionsProfileIsLookedUpAndSetByItsKey() {
        let profiles = [SubscriptionBrowser]().with("work", Self.work).with("build-server/main", Self.work)

        #expect(profiles.profile(for: "work") == Self.work)
        #expect(profiles.map(\.accountId) == ["main", "work"])
        #expect(profiles.first { $0.accountId == "main" }?.machineId == "build-server")
        #expect(profiles.with("work", nil).profile(for: "work") == nil)
        // Not a subscription's key or not a profile's folder: left as it is.
        #expect(profiles.with("a/b/c", Self.work) == profiles)
        #expect(profiles.with("work", BrowserProfile(browser: .chrome, folder: "../x")) == profiles)
    }

    // MARK: Settings › Subscriptions

    private func config(browsers: [SubscriptionBrowser] = []) -> AppConfig {
        AppConfig(language: .en, home: "/home/user", terminal: .newWindow, hotkeys: Hotkeys(), tiles: [:],
                  history: HistoryFolders(), pinnedSessions: [], versions: [:], launchConfigs: [:],
                  browsers: browsers)
    }

    private func settings(_ rpc: RecordingRpc, browsers: [SubscriptionBrowser] = []) -> SettingsModel {
        let accounts = AccountsState(accounts: [
            Account(id: "main", name: "Main", isMain: true, createdAt: Self.now, agent: .claude, isMaster: true),
            Account(id: "team", name: "Team", isMain: false, createdAt: Self.now, agent: .claude)
        ], defaultAccountId: "main", defaultCodexAccountId: "codex", defaultAntigravityAccountId: "antigravity")
        let model = SettingsModel(actions: actions, api: BackendAPI(rpc: rpc), machines: FakeMachineActions(),
                                  folders: FakeFolderActions(), memory: FakeMemoryActions(), toolkit: FakeToolkitActions())
        model.apply(PublishedState(config: config(browsers: browsers), accounts: accounts, servers: []),
                    info: BackendInfo(dataDir: "/Users/user/data", savesChanges: true),
                    snapshot: SessionsSnapshot(detailed: false, now: Self.now, installed: [.claude], signedIn: [.claude]))
        return model
    }

    @Test func theSectionShowsForASelectedSubscriptionOfThisComputerAfterReadingTheBrowsers() async {
        let model = settings(RecordingRpc())
        #expect(!model.showBrowser)

        model.selectRow("team")
        await settle { !model.browsers.browsers.isEmpty }

        #expect(model.showBrowser)
        #expect(model.browserOptions.map(\.value) == ["", "chrome/Default", "chrome/Profile 2"])
        #expect(model.browserOptions[2].text.hasSuffix("Claude in Chrome"))
        #expect(model.selectedBrowserOption == "")
        #expect(model.browserHelp.contains("CLAUDE_CODE_ENABLE_CFC"))
        #expect(!model.hasNoBrowsers && !model.canOpenBrowser && model.canCreateBrowserProfile)
    }

    @Test func noBrowsersFoundIsSaidAndNothingCanBeMade() async {
        actions.browsers = .none
        let model = settings(RecordingRpc())

        model.selectRow("team")
        await settle { model.hasNoBrowsers }

        #expect(model.hasNoBrowsers)
        #expect(!model.canCreateBrowserProfile)
    }

    @Test func aChoiceIsDraftedAndOkSendsTheWholeListAndBackToTheSavedOneLeavesNoDraft() async {
        let rpc = RecordingRpc()
        let saved = SubscriptionBrowser(accountId: "main", profile: BrowserProfile(browser: .edge, folder: "Default"))
        let model = settings(rpc, browsers: [saved])
        model.selectRow("team")
        await settle { !model.browsers.browsers.isEmpty }

        model.chooseBrowserProfile("chrome/Profile 2")

        #expect(model.selectedBrowserOption == "chrome/Profile 2")
        #expect(model.canOpenBrowser)
        #expect(model.draft.browsers?.count == 2)
        model.openBrowser()
        #expect(actions.openedBrowsers == [Self.work])
        model.applyChanges()
        await settle { rpc.calls.contains { $0.method == "settings.apply" } }

        let call = rpc.calls.first { $0.method == "settings.apply" }
        #expect(call?.params.contains(#""accountId":"main""#) == true)
        #expect(call?.params.contains(#""accountId":"team""#) == true)
        #expect(call?.params.contains(#""folder":"Profile 2""#) == true)

        // The choice stays shown until the saved settings arrive with it; Apply is off meanwhile.
        #expect(model.selectedBrowserOption == "chrome/Profile 2")
        #expect(!model.canApply)
        // Choosing a profile and then the saved state again (none) drafts nothing.
        let unchanged = settings(RecordingRpc(), browsers: [saved])
        unchanged.selectRow("team")
        unchanged.chooseBrowserProfile("chrome/Default")
        unchanged.chooseBrowserProfile("")
        #expect(unchanged.draft.isEmpty)
    }

    @Test func newProfileMakesOneInTheBrowserOfTheChosenOneAndDraftsIt() async {
        let model = settings(RecordingRpc(), browsers: [SubscriptionBrowser(
            accountId: "team", profile: BrowserProfile(browser: .edge, folder: "Default"))])
        model.selectRow("team")
        await settle { !model.browsers.browsers.isEmpty }

        model.newBrowserProfile()
        await settle { !model.creatingBrowserProfile && model.draft.browsers != nil }

        #expect(actions.createdProfiles == ["chrome|claude|team"])
        #expect(model.selectedBrowserOption == "chrome/AgentsToolkit-team")
        #expect(model.browserOptions.last?.text == "Google Chrome · AgentsToolkit-team (not found)")
    }

    @Test func theSettingsOpenedAgainReadTheBrowsersAgain() async {
        let model = settings(RecordingRpc())
        model.selectRow("team")
        await settle { !model.browsers.browsers.isEmpty }
        actions.browsers = .none

        model.closed()
        model.selectRow("team")
        await settle { model.hasNoBrowsers }

        #expect(model.hasNoBrowsers)
    }

    // MARK: The tile's menu

    @Test func aTileWithABrowserProfileOffersToOpenItAndOneWithoutDoesNot() {
        let state = RemoteSamples.state()
        let row = CardTiles.rows(RemoteSamples.snapshot(), state: state, texts: Self.en, showAgent: false)[0]
        let configs = state.launchConfigs(on: row.machineId, agent: row.agent)

        let with = CardMenus.tile(row, look: TileLook(), configs: configs, texts: Self.en, actions: actions,
                                  openBrowser: { self.actions.openBrowser(Self.work) })
        let without = CardMenus.tile(row, look: TileLook(), configs: configs, texts: Self.en, actions: actions)
        let open = with.compactMap(commandOf).first { $0.id == "open-browser" }
        open?.run()

        #expect(open?.text == "Open browser")
        #expect(actions.openedBrowsers == [Self.work])
        #expect(!without.compactMap(commandOf).contains { $0.id == "open-browser" })
        // After the launch method (none here), before the separator that opens the tile's own entries.
        let kinds = with.map { entry -> String in
            switch entry {
            case .command(let command): command.id ?? "command"
            case .submenu(let title, _): title
            case .separator: "-"
            }
        }
        #expect(Array(kinds.prefix(3)) == [Self.en.configurationMenu, "open-browser", "-"])
    }

    private func commandOf(_ entry: MenuEntry) -> MenuCommand? {
        if case .command(let command) = entry { return command }
        return nil
    }

    // MARK: Add subscription

    private let rpc = RecordingRpc(answers: [
        "subscriptions.seedChoices": #"[{"key":"config","relativePath":"config.toml","isFolder":false}]"#,
        "subscriptions.addWithFolder": BrowserProfileTests.addedAnswer
    ])

    private func wizard(_ agent: AgentKind = .claude) -> AddSubscriptionModel {
        let machines = FakeMachineActions()
        let wizard = AddSubscriptionModel(
            agent: agent, actions: actions, api: BackendAPI(rpc: rpc), texts: .english,
            newServer: { embedding in
                AddMachineModel(actions: machines, texts: .english, agentsHere: [.claude], embedding: embedding)
            },
            defaultFolder: { "/Users/user" })
        let scan = SessionsSnapshot(detailed: false, now: Self.now, installed: [.claude, .codex],
                                    signedIn: [.claude, .codex],
                                    servers: [ServerScan(machineId: "build-box", readAt: Self.now,
                                                         installed: [.claude, .codex], signedIn: [.claude, .codex])])
        wizard.show(MachineFacts(machines: [MachineSamples.local, MachineSamples.build], scan: scan))
        return wizard
    }

    private func addTeam(_ wizard: AddSubscriptionModel, machine: String = MachineIds.local) async {
        wizard.chooseMachine(machine)
        wizard.next()
        await settle { wizard.canAdd }
        wizard.folderName = "Team"
        wizard.add()
    }

    @Test func aSubscriptionAddedHereGoesOnToItsBrowserProfileAndClosingSkipsIt() async {
        let wizard = wizard()
        var closed = false
        wizard.onClose = { closed = true }

        await addTeam(wizard)
        await settle { wizard.showBrowserForm && wizard.browsersRead }

        // This computer's subscription goes on to its browser profile; its sign-in has started meanwhile.
        #expect(wizard.showBrowserForm && !closed)
        await settle { rpc.calls.contains { $0.method == "launch.launch" } }
        #expect(rpc.calls.first { $0.method == "launch.launch" }?.params.contains(#""accountId":"team""#) == true)
        #expect(wizard.closeText == Self.en.close && !wizard.canGoBack)
        wizard.close()
        #expect(closed)
        #expect(actions.savedProfiles.isEmpty)
    }

    @Test func aProfileIsChosenAndDoneSavesItForTheSubscriptionJustAdded() async {
        let wizard = wizard()
        var closed = false
        wizard.onClose = { closed = true }

        await addTeam(wizard)
        await settle { wizard.showBrowserForm && wizard.browsersRead }

        #expect(wizard.showAddButton && wizard.canAdd)
        #expect(wizard.addText == Self.en.browserStepDone)
        #expect(wizard.browserIntro.contains("Team"))
        #expect(wizard.browserHelp.contains("CLAUDE_CODE_ENABLE_CFC"))
        #expect(wizard.browserOptions.map(\.value) == ["", "chrome/Default", "chrome/Profile 2"])
        #expect(wizard.browserOptions[2].text.hasSuffix("Claude in Chrome"))
        wizard.chooseBrowserProfile("chrome/Profile 2")
        #expect(wizard.selectedBrowserOption == "chrome/Profile 2")
        wizard.add()

        #expect(actions.savedProfiles == ["team|chrome/Profile 2"])
        #expect(closed)
    }

    @Test func newProfileIsMadeInTheBrowserAndChosenForTheSubscription() async {
        let wizard = wizard()
        await addTeam(wizard)
        await settle { wizard.showBrowserForm && wizard.browsersRead }

        wizard.newBrowserProfile()
        await settle { !wizard.creatingBrowserProfile && wizard.browserProfile != nil }

        #expect(actions.createdProfiles == ["chrome|claude|team"])
        #expect(wizard.selectedBrowserOption == "chrome/AgentsToolkit-team")
    }

    @Test func aServersSubscriptionHasNoBrowserStepAndTheWindowCloses() async {
        let wizard = wizard(.codex)
        var closed = false
        wizard.onClose = { closed = true }

        await addTeam(wizard, machine: "build-box")
        await settle { closed }

        #expect(closed)
        #expect(!wizard.showBrowserForm)
    }

    // MARK: What the tray sets

    @Test func claudeGainsTheVariableThatTurnsClaudeInChromeOnForASubscriptionWithAProfile() {
        let claude = TrayVariable.of(.claude, codexHomeExample: "/x")

        #expect(claude.map(\.name) == ["CLAUDE_CONFIG_DIR", "CLAUDE_CODE_ENABLE_CFC", "AGENTS_TOOLKIT_ACCOUNT"])
        #expect(claude[1].value == "1" && claude[1].when == .browserProfile)
        #expect(Self.en.trayVariableHelp(claude[1]) == "Claude in Chrome on: the extension in the subscription's browser "
            + "profile connects to this session. (for a subscription with a browser profile)")
        #expect(Texts.russian.trayVariableHelp(claude[1]).hasSuffix("(для подписки с профилем браузера)"))
        #expect(TrayVariable.of(.codex, codexHomeExample: "/x").count == 1)
        #expect(LaunchData.reservedVariables.contains("CLAUDE_CODE_ENABLE_CFC"))
    }

    private func settle(_ condition: @MainActor () -> Bool) async {
        for _ in 0..<200 where !condition() {
            try? await Task.sleep(for: .milliseconds(10))
        }
    }
}
