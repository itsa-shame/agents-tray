import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Machines › Folder sync: the shown server's folders with their state and last synchronization, the
/// server select, what a session's Resolve opens, and what the times read (the Windows client's
/// FolderSyncViewModelTests and FolderTimesTests).
@MainActor
struct FolderSyncModelTests {
    private static let now = MachineSamples.now
    private static let site = "/Users/user/Projects/site"
    private static let api = "/Users/user/Projects/api"
    private static let docs = "/Users/user/Projects/docs"

    private let actions = FakeFolderActions()

    private static var folders: [FolderState] {
        [
            FolderState(machineId: "build-box", localFolder: site, serverFolder: "/home/agents-toolkit/projects/site-1",
                        activity: .inStep, repository: true, exchangedAt: now.addingTimeInterval(-120),
                        syncedAt: now.addingTimeInterval(-240), syncedFrom: .server,
                        historyMovedAt: now.addingTimeInterval(-2220), historyMovedFrom: .local),
            FolderState(machineId: "build-box", localFolder: api, serverFolder: "/home/agents-toolkit/projects/api-2",
                        activity: .paused),
            FolderState(machineId: "lab", localFolder: docs, serverFolder: "/home/agents-toolkit/projects/docs-3",
                        activity: .inStep, syncedAt: now.addingTimeInterval(-93_600), syncedFrom: .local)
        ]
    }

    private func page(_ servers: [Machine] = [MachineSamples.build, MachineSamples.lab]) -> FolderSyncModel {
        let page = FolderSyncModel(actions: actions, texts: .english, zone: .gmt)
        page.showMachines([MachineSamples.local] + servers)
        page.showFolders(Self.folders, now: Self.now)
        return page
    }

    @Test func theFirstServersFoldersListWithTheirStateAndLastSynchronization() {
        let page = page()

        #expect(page.hasServers)
        #expect(page.machineOptions.map(\.text) == ["build box", "lab"])
        #expect(page.selectedMachine == "build-box")
        #expect(page.rows.map(\.localFolder) == [Self.site, Self.api])
        #expect(page.rows.map(\.state) == ["in step", "paused: the server is unreachable"])
        #expect(page.rows.map(\.synced) == ["11:56, from the server", "—"])
        #expect(page.rows[0].isSelected)
        #expect(page.rows[0].id == "folder:" + Self.site)
        #expect(page.details.folder?.localFolder == Self.site)
        #expect(page.details.filesText == "11:56 (4m ago), changes came from the server")
        #expect(page.details.historyText
            == "11:23 (37m ago), branches and tags came from this computer; checked 2m ago")
    }

    @Test func anotherServerShowsItsFoldersAndSaysWhyNothingCanBeAddedWhileItIsAway() async {
        let page = page()
        #expect(page.canMapFolder)
        #expect(page.machineNote.isEmpty)

        page.select("lab")

        #expect(page.selectedMachine == "lab")
        #expect(page.rows.map(\.localFolder) == [Self.docs])
        #expect(page.rows.map(\.synced) == ["2026-11-16 10:00, from this computer"])
        #expect(!page.canMapFolder)
        #expect(page.machineNote.hasPrefix("lab is not connected: unreachable"))
        await page.addFolder()
        #expect(actions.mapped.isEmpty)

        page.select("build-box")
        await page.addFolder()
        #expect(actions.mapped == ["build-box"])
    }

    @Test func aSessionsResolveOpensItsMappingAndAClickSelectsAnother() {
        let page = page()

        page.showFolder(machineId: "build-box", localFolder: Self.api)
        #expect(page.rows.map(\.isSelected) == [false, true])
        #expect(page.details.folder?.localFolder == Self.api)
        #expect(page.details.filesText == Texts.english.filesNotSyncedYet)
        #expect(page.details.historyText == Texts.english.historyNotRepository)

        page.selectFolder(Self.site)
        #expect(page.rows.map(\.isSelected) == [true, false])

        page.showFolder(machineId: "lab", localFolder: Self.docs)
        #expect(page.selectedMachine == "lab")
        #expect(page.details.folder?.localFolder == Self.docs)
    }

    @Test func aServerThatWentLeavesTheFirstOneShownAndNoServerLeadsToMachines() {
        let page = page()
        var opened = 0
        page.openMachines = { opened += 1 }
        page.select("lab")

        page.showMachines([MachineSamples.local, MachineSamples.build])
        #expect(page.selectedMachine == "build-box")
        #expect(page.rows.count == 2)

        page.showMachines([MachineSamples.local])
        #expect(!page.hasServers)
        #expect(page.rows.isEmpty)
        #expect(!page.details.hasFolder)
        #expect(!page.canMapFolder)
        page.openMachines()
        #expect(opened == 1)
    }

    @Test func theTimesFollowTheLanguageTheDayAndTheZone() throws {
        let folder = Self.folders[0]
        let yesterday = Self.folders[2]
        let east = try #require(TimeZone(secondsFromGMT: 3 * 3600))

        #expect(FolderTimes.files(folder, .russian, now: Self.now, zone: .gmt)
            == "11:56 (4 мин назад), изменения пришли с сервера")
        #expect(FolderTimes.history(folder, .russian, now: Self.now, zone: .gmt)
            == "11:23 (37 мин назад), ветки и теги пришли с этого компьютера; проверено 2 мин назад")
        #expect(FolderTimes.files(yesterday, .english, now: Self.now, zone: .gmt)
            == "2026-11-16 10:00 (1d 2h ago), changes came from this computer")
        #expect(FolderTimes.syncedShort(yesterday, .english, now: Self.now, zone: east)
            == "2026-11-16 13:00, from this computer")
        #expect(FolderTimes.clock(Self.now.addingTimeInterval(-240), now: Self.now, zone: east) == "14:56")
        #expect(FolderTimes.history(FolderState(machineId: "build-box", localFolder: Self.site, serverFolder: "/x",
                                                activity: .inStep, repository: true),
                                    .english, now: Self.now, zone: .gmt) == "no branch or tag has moved yet")
    }

    @Test func aRefreshCountsTheTimesFromNow() {
        let page = page()

        page.refresh(now: Self.now.addingTimeInterval(600))

        #expect(page.details.filesText == "11:56 (14m ago), changes came from the server")
    }
}
