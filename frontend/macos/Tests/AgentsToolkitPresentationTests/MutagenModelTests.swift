import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// Settings › Machines › Mutagen: the tool's facts and its sessions in words (the Windows client's
/// MutagenViewModelTests).
@MainActor
struct MutagenModelTests {
    private static let running = MutagenInfo(
        version: "0.18.1", installed: true,
        executable: "/Users/user/Library/Application Support/AgentsToolkit/mutagen/0.18.1/mutagen",
        dataFolder: "/Users/user/Library/Application Support/AgentsToolkit/mutagen/data", daemonRunning: true,
        sessions: [
            MutagenSessionInfo(name: "at-1111", identifier: "sync_aaaa", status: "watching", machineId: "build-box",
                               localFolder: "/Users/user/Projects/site", serverConnected: true, successfulCycles: 42,
                               localFiles: 1204, localBytes: 18_402_117, serverFiles: 1204, serverBytes: 18_402_117),
            MutagenSessionInfo(name: "at-2222", identifier: "sync_bbbb", status: "staging-beta", machineId: "build-box",
                               localFolder: "/Users/user/Projects/api", serverConnected: true, conflicts: 2,
                               localFiles: 300, localBytes: 12_000_000, serverFiles: 120, serverBytes: 3_400_000),
            MutagenSessionInfo(name: "at-3333", identifier: "sync_cccc", status: "connecting-beta", machineId: "away",
                               localFolder: "/Users/user/Projects/docs", lastError: "unable to connect"),
            MutagenSessionInfo(name: "at-4444", identifier: "sync_dddd", status: "watching", paused: true,
                               serverConnected: true)
        ])

    private let actions = FakeFolderActions()

    private func page() -> MutagenModel {
        let page = MutagenModel(actions: actions, texts: .english)
        page.showMachines([MachineSamples.local, MachineSamples.build])
        return page
    }

    @Test func theFactsShowOnceTheyAreRead() {
        let page = page()
        #expect(!page.hasInfo)
        #expect(!page.hasNoSessions)

        page.show(Self.running)

        #expect(page.hasInfo)
        #expect(page.versionText == "0.18.1")
        #expect(page.daemonText == "running")
        #expect(page.programText == Self.running.executable)
        #expect(page.dataFolderText == Self.running.dataFolder)
        #expect(page.error == nil)
        #expect(!page.hasNoSessions)
    }

    @Test func aSessionShowsItsFolderServerStatusAndWhatEachSideCounted() {
        let page = page()
        page.show(Self.running)
        let rows = page.rows

        #expect(rows.map(\.id) == ["mutagen-session:at-1111", "mutagen-session:at-2222", "mutagen-session:at-3333",
                                    "mutagen-session:at-4444"])
        #expect(rows.map(\.folder) == ["/Users/user/Projects/site", "/Users/user/Projects/api",
                                        "/Users/user/Projects/docs", "no folder in the tray"])
        // A server the list has shows by its name, another by its id.
        #expect(rows.map(\.server) == ["build box", "build box", "away", ""])
        #expect(rows.map(\.status) == ["watching", "staging-beta, 2 conflicts",
                                        "connecting-beta, server not connected", "watching, paused"])
        #expect(rows.map(\.level) == [.normal, .critical, .caution, .caution])
        #expect(rows.map(\.cycles) == ["42", "0", "0", "0"])
        #expect(rows[0].detail == "at-1111 · sync_aaaa · here: 1204 files, 18.4 MB · server: 1204 files, 18.4 MB")
        #expect(rows[2].detail.hasSuffix(" · unable to connect"))
    }

    @Test func beforeTheFirstFolderMutagenIsNotDownloadedAndItsDaemonDoesNotRun() {
        let page = page()

        page.show(MutagenInfo(version: "0.18.1", executable: "/x/mutagen"))

        #expect(page.versionText == "0.18.1 (not downloaded yet)")
        #expect(page.daemonText == Texts.english.mutagenDaemonStopped)
        #expect(page.hasNoSessions)
    }

    @Test func aReadShowsTheBackendsAnswerAndSaysWhenItHasNone() async {
        let page = page()
        actions.mutagenInfo = MutagenInfo(version: "0.18.1", installed: true, daemonRunning: true,
                                          sessions: Self.running.sessions, error: "daemon is busy\n")

        await page.read()
        #expect(page.rows.count == 4)
        #expect(page.error == "Mutagen's sessions could not be read: daemon is busy")
        page.showTexts(.russian)
        #expect(page.error == "Не удалось прочитать сессии Mutagen: daemon is busy")
        page.showTexts(.english)

        actions.mutagenInfo = nil
        await page.read()
        #expect(page.error?.hasPrefix(Texts.english.actionError + ": ") == true)
        // What was read before stays on the page.
        #expect(page.rows.count == 4)

        actions.mutagenInfo = Self.running
        await page.read()
        #expect(page.error == nil)
    }
}
