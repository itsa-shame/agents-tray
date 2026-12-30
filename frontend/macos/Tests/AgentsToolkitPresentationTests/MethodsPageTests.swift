import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// The Method page's rules (the Windows client's MethodsPageTests).
struct MethodsPageTests {
    private let t = Texts.english
    private let apps = LaunchAppsSnapshot(apps: [
        LaunchApp(id: LaunchAppIds.macTerminal, kind: .terminal, name: "Terminal",
                  path: "/System/Applications/Utilities/Terminal.app"),
        LaunchApp(id: "iterm2", kind: .terminal, name: "iTerm2", path: "/Applications/iTerm.app"),
        LaunchApp(id: "vscode", kind: .vsCode, name: "Visual Studio Code", path: "/Applications/Visual Studio Code.app",
                  version: "1.106.0", helper: .installed),
        LaunchApp(id: "webstorm", kind: .jetBrains, name: "WebStorm 2026.3", path: "/Applications/WebStorm.app",
                  version: "2026.3", helper: .missing)
    ], systemId: LaunchAppIds.macTerminal)

    private var work: AccountRow {
        var tile = AccountRow(id: "work", name: "Work", plan: "", isDefault: false, canRemove: true, limits: [],
                              noDataText: nil, updatedText: "")
        tile.agent = .claude
        return tile
    }

    @Test func allSubscriptionsCheckTheSystemTerminalWhileNoDefaultIsChosen() {
        let rows = MethodsPage.rows(apps, .none, scope: MethodsPage.allScope, t, installing: [], notes: [:])

        #expect(rows.map(\.id) == [LaunchAppIds.macTerminal, "iterm2", "vscode", "webstorm"])
        #expect(rows[0].isDefault)
        #expect(rows[0].tag == t.methodSystemTag)
        #expect(rows[0].detail.hasPrefix("system · "))
        #expect(rows[1].needsNoPlugin)
        #expect(rows[2].version == "1.106.0")
        #expect(rows[2].hasHelperText)
        #expect(!rows[2].showInstall)
        #expect(rows[3].showInstall)
        #expect(!rows[3].hasHelperText)
        #expect(rows[3].installText == t.installPlugin)
        #expect(rows.filter(\.isDefault).count == 1)
    }

    @Test func theDefaultChosenIsCheckedAndAnInstallSaysSo() {
        let rows = MethodsPage.rows(apps, LaunchMethods.none.withDefault("vscode"), scope: MethodsPage.allScope, t,
                                    installing: ["webstorm"], notes: ["webstorm": "Restart WebStorm"])

        #expect(rows.filter(\.isDefault).map(\.id) == ["vscode"])
        #expect(rows[3].installText == t.installingPlugin)
        #expect(!rows[3].canInstall)
        #expect(rows[3].note == "Restart WebStorm")
    }

    @Test func anIdeThatHasNotLoadedItsNewPluginAsksForARestartInsteadOfItsState() {
        let restarting = LaunchAppsSnapshot(apps: [
            LaunchApp(id: "webstorm", kind: .jetBrains, name: "WebStorm 2026.3", path: "/Applications/WebStorm.app",
                      version: "2026.3", helper: .installed, restartPending: true),
            LaunchApp(id: "rider", kind: .jetBrains, name: "Rider 2026.3", path: "/Applications/Rider.app",
                      version: "2026.3", helper: .missing, restartPending: true),
            LaunchApp(id: "vscode", kind: .vsCode, name: "Visual Studio Code", path: "/Applications/Code.app",
                      helper: .installed)
        ], systemId: LaunchAppIds.macTerminal)
        let rows = MethodsPage.rows(restarting, .none, scope: MethodsPage.allScope, t, installing: [], notes: [:])

        #expect(rows[0].isRestartPending)
        #expect(rows[0].restartText == "Restart needed")
        #expect(rows[0].restartTip == "Restart WebStorm 2026.3 to load the plugin.")
        #expect(!rows[0].hasHelperText)
        #expect(!rows[0].needsNoPlugin)
        #expect(!rows[1].isRestartPending)
        #expect(rows[1].showInstall)
        #expect(!rows[2].isRestartPending)
        #expect(rows[2].hasHelperText)
        #expect(rows[2].restartTip.isEmpty)
        #expect(Texts.russian.restartNeeded == "Нужен перезапуск")
    }

    @Test func aSubscriptionStartsWithDefaultThenTheAppsAndKeepsAChoiceThisMacLacks() {
        let methods = LaunchMethods.none.withDefault("vscode").withSubscription(.claude, "work", "gone-app")
        let rows = MethodsPage.rows(apps, methods, scope: MethodsPage.keyOf(.claude, "work"), t, installing: [],
                                    notes: [:])

        #expect(rows[0].id == MethodsPage.inheritRowId)
        #expect(rows[0].name == "Default (Visual Studio Code)")
        #expect(rows[0].isNone)
        #expect(rows[0].needsNoPlugin)
        #expect(!rows[0].isDefault)
        #expect(rows.last?.id == "gone-app")
        #expect(rows.last?.isDefault == true)
        #expect(rows.filter(\.isDefault).count == 1)
    }

    @Test func aSubscriptionWithoutItsOwnMethodChecksDefault() {
        let rows = MethodsPage.rows(apps, LaunchMethods.none.withDefault("iterm2"), scope: "claude:work", t,
                                    installing: [], notes: [:])

        #expect(rows.count == apps.apps.count + 1)
        #expect(rows.filter(\.isDefault).map(\.id) == [MethodsPage.inheritRowId])
        #expect(rows[0].name == "Default (iTerm2)")
    }

    @Test func theSelectListsAllSubscriptionsFirstThenEachByItsKey() {
        let options = MethodsPage.scopeOptions([work], t)

        #expect(options.map(\.value) == [MethodsPage.allScope, "claude:work"])
        #expect(options[0].text == t.methodScopeAll)
        #expect(options[1].text == "Claude · Work")
        #expect(MethodsPage.parseKey("claude:work")?.agent == .claude)
        #expect(MethodsPage.parseKey("claude:work")?.accountId == "work")
        #expect(MethodsPage.parseKey("codex:a:b")?.accountId == "a:b")
        #expect(MethodsPage.parseKey(MethodsPage.allScope) == nil)
        #expect(MethodsPage.parseKey("nonsense") == nil)
        #expect(MethodsPage.parseKey("claude:") == nil)
        #expect(MethodsPage.parseKey(":work") == nil)
        #expect(MethodsPage.parseKey("cursor:work") == nil)
    }

    @Test func aChosenIdeWithoutThePluginBlocksSaving() {
        #expect(MethodsPage.blockedBy(apps, LaunchMethods.none.withDefault("vscode")) == nil)
        #expect(MethodsPage.blockedBy(apps, LaunchMethods.none.withDefault("webstorm"))?.id == "webstorm")
        #expect(MethodsPage.blockedBy(apps, LaunchMethods.none.withSubscription(.codex, "team", "webstorm"))?.id
            == "webstorm")
        #expect(MethodsPage.blockedBy(nil, LaunchMethods.none.withDefault("webstorm")) == nil)
    }

    @Test func aSubscriptionFollowsTheDefaultUntilItHasItsOwn() {
        let methods = LaunchMethods.none.withDefault("iterm2")

        #expect(methods.forSubscription(.claude, "work") == "iterm2")
        let own = methods.withSubscription(.claude, "work", "vscode")
        #expect(own.forSubscription(.claude, "work") == "vscode")
        #expect(own.forSubscription(.codex, "work") == "iterm2")
        #expect(own.withSubscription(.claude, "work", nil).choiceOf(.claude, "work") == nil)
        #expect(LaunchMethods.none.withDefault("Not A Code").defaultId == nil)
        #expect(own.withSubscription(.antigravity, "a", "kitty").withSubscription(.claude, "b", "kitty")
            .subscriptions.map(\.accountId) == ["b", "work", "a"])
    }

    @Test func anIdeWithoutThePluginIsNamedSoInMenus() {
        #expect(MethodsPage.optionText(apps.apps[3], t) == "WebStorm 2026.3 (plugin needed)")
        #expect(MethodsPage.optionText(apps.apps[2], t) == "Visual Studio Code")
    }

    @Test func codesAreLowerCaseWordsJoinedByDashes() {
        #expect(LaunchAppIds.isId("xfce4-terminal"))
        #expect(!LaunchAppIds.isId("VSCode"))
        #expect(!LaunchAppIds.isId("a--b"))
        #expect(!LaunchAppIds.isId("-x"))
        #expect(!LaunchAppIds.isId(""))
    }

    @Test func aTileNamesItsLaunchMethodInItsTip() {
        var row = AccountRow(id: "main", name: "Main", plan: "", isDefault: true, canRemove: false, limits: [],
                             noDataText: nil, updatedText: "")
        row.launchTip = Texts.format(t.launchMethodTip, "iTerm2")
        #expect(row.tooltip.hasSuffix("\nStarts in: iTerm2"))
    }
}
