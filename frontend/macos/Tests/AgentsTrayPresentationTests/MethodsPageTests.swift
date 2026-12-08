import AgentsTrayProtocol
import Foundation
import Testing

@testable import AgentsTrayPresentation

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

    @Test func theSystemTerminalIsCheckedUntilADefaultIsChosenAndAnIdeWithoutThePluginOffersIt() {
        let rows = MethodsPage.rows(apps, .none, t, installing: [], notes: [:])

        #expect(rows[0].isDefault)
        #expect(rows[0].detail.hasPrefix("system · "))
        #expect(!rows[2].showInstall)
        #expect(rows[3].showInstall)
        #expect(rows[3].installText == t.installPlugin)
        #expect(rows[3].helperText == t.methodPluginMissing)
        #expect(MethodsPage.rows(apps, LaunchMethods.none.withDefault("vscode"), t, installing: ["webstorm"], notes: [:])
            .filter(\.isDefault).map(\.id) == ["vscode"])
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

    @Test func aSubscriptionsSelectListsTheDefaultTheAppsAndAChoiceThatIsGone() {
        var tile = AccountRow(id: "work", name: "Work", plan: "", isDefault: false, canRemove: true, limits: [],
                              noDataText: nil, updatedText: "")
        tile.agent = .claude
        let rows = MethodsPage.subscriptionRows([tile], apps,
                                                LaunchMethods.none.withSubscription(.claude, "work", "gone-app"), t)

        #expect(rows.count == 1)
        #expect(rows[0].key == "claude:work")
        #expect(rows[0].options[0].text == "Default (Terminal)")
        #expect(rows[0].options[4].text == "WebStorm 2026.3 (plugin needed)")
        #expect(rows[0].options.last?.text == "gone-app")
        #expect(rows[0].selected == "gone-app")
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
