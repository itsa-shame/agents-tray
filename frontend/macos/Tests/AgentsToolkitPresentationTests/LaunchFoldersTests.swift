@testable import AgentsToolkitPresentation
import AgentsToolkitProtocol
import Foundation
import Testing

/// Hidden folders, telemetry choices, the folder menu and Settings › Launch › Folders' orders (HiddenFoldersTests.cs,
/// TelemetryChoicesTests.cs, FolderChoicesTests.cs, LaunchFolderSortsTests.cs).
@MainActor
struct LaunchFoldersTests {
    private static let site = "/home/user/projects/site"
    private static let shop = "/home/user/projects/shop"
    private static let old = "/home/user/old"

    private static func config(pinned: String? = nil, last: String? = nil, hidden: [String] = [],
                               telemetry: [String] = []) -> AppConfig
    {
        AppConfig(language: .en, home: "/home/user", terminal: .newWindow, pinnedFolder: pinned, lastFolder: last,
                  hotkeys: Hotkeys(), tiles: [:], history: HistoryFolders(), pinnedSessions: [], versions: [:],
                  launchConfigs: [:], hiddenFolders: hidden, telemetry: telemetry)
    }

    @Test func aFolderIsHiddenOnceByItsKeyCaseAside() {
        let hidden = HiddenFolders.hide([], "/home/user/site/")

        #expect(hidden == ["/home/user/site"])
        #expect(HiddenFolders.hide(hidden, "/HOME/USER/SITE") == hidden)
        #expect(HiddenFolders.show(hidden, "/home/user/site/").isEmpty)
        #expect(HiddenFolders.equal(["/tmp", "/home/user/site"], ["/home/user/site/", "/TMP"]))
    }

    @Test func hiddenFoldersLeaveTheMenusButNeverTheDefaultOne() {
        // As the backend sends them: by key, without a trailing separator.
        let saved = Self.config(pinned: Self.site, last: Self.shop, hidden: HiddenFolders.create([Self.site, Self.shop + "/"]))

        #expect(FolderChoices.startIn(saved, recentFolders: [Self.old, "/HOME/USER/PROJECTS/SHOP"]) == [Self.site, Self.old])
        #expect(FolderChoices.known(saved, recentFolders: [Self.old]) == [Self.site, Self.shop, Self.old])
    }

    @Test func telemetryIsOffUntilASwitchIsLeftOn() {
        let on = TelemetrySwitches.with([], TelemetrySwitches.claudeErrorReports, off: false)

        #expect(TelemetrySwitches.all.allSatisfy { TelemetrySwitches.isOff([], $0) })
        #expect(on == ["claude-error-reports"])
        #expect(TelemetrySwitches.with(on, TelemetrySwitches.claudeErrorReports, off: true).isEmpty)
        #expect(TelemetrySwitches.create(["codex-analytics", "gemini-usage", "claude-telemetry"])
            == ["claude-telemetry", "codex-analytics"])
        #expect(TelemetrySwitches.codexAnalytics.setting == "-c analytics.enabled=false")
        #expect(TelemetrySwitches.claudeErrorReports.labelKey == "TelemetryClaudeErrorReports")
        #expect(TelemetrySwitches.of(.antigravity).isEmpty)
        #expect(Texts.for(.ru).text(TelemetrySwitches.claudeErrorReports.labelKey) == "Отчёты об ошибках")
    }

    @Test func choicesEqualToTheSavedOnesAreNoChange() {
        let saved = Self.config(hidden: ["/tmp"], telemetry: ["codex-analytics"])
        let same = SettingsDraft(hidden: ["/TMP/"], telemetry: ["codex-analytics"])
        let changed = SettingsDraft(hidden: [], telemetry: [])

        #expect(same.against(saved, savedDefault: nil).isEmpty)
        #expect(changed.against(saved, savedDefault: nil) == changed)
    }

    @Test func theFolderMenuSearchesAndLeavesTheHiddenOut() {
        var rows: [FolderMenuRow] = []
        for (index, folder) in ["/home/user", Self.site, Self.shop].enumerated() {
            var hide: (@MainActor () -> Void)?
            if index > 0 { hide = { @MainActor in } }
            rows.append(FolderMenuRow(index: index, folder: folder, isDefault: index == 0, start: {}, hide: hide))
        }
        let menu = FolderMenuModel(folders: rows, rest: [], searchPlaceholder: "", hideTip: "", noMatch: "")

        #expect(menu.matching("SHOP", hidden: []).map(\.index) == [2])
        #expect(menu.matching("", hidden: [Self.site]).map(\.index) == [0, 2])
        #expect(menu.matching("nothing", hidden: []).isEmpty)
    }

    @Test func theUseOrdersKeepFoldersWithoutAUseLastInTheMenusOrder() {
        let now = Date()
        func row(_ folder: String, _ used: Date?) -> LaunchFolderRow {
            LaunchFolderRow(folder: folder, isDefault: false, isShown: true, lastUsed: used, lastUsedText: "")
        }
        let rows = [row("a", nil), row("b", now.addingTimeInterval(-86400)), row("c", nil), row("d", now)]

        #expect(LaunchFolderSorts.apply(rows, .usedNewest).map(\.folder) == ["d", "b", "a", "c"])
        #expect(LaunchFolderSorts.apply(rows, .usedOldest).map(\.folder) == ["b", "d", "a", "c"])
        #expect(LaunchFolderSorts.apply(rows, .folderDescending).map(\.folder) == ["d", "c", "b", "a"])
    }
}
