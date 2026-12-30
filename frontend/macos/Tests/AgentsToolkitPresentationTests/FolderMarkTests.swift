import AgentsToolkitProtocol
import Foundation
import Testing

@testable import AgentsToolkitPresentation

/// A server session's line says what its folder's copy is doing: the mapping on its machine whose copy is its folder.
struct FolderMarkTests {
    private static let copy = "/home/agents-toolkit/projects/site-0a1b2c3d"
    private static let problem = FolderProblem(kind: .connection, detail: "unexpected EOF")
    private static let conflict = FolderConflict(path: "src/app.ts", kind: .bothChanged, local: FolderSide(kind: .file),
                                                 server: FolderSide(kind: .file))

    static let byActivity: [(FolderActivity, FolderMark?)] = [
        (.preparing, .preparing), (.firstPass, .firstPass), (.stopped, .stopped), (.paused, .paused), (.inStep, nil),
        (.syncing, nil)
    ]

    @Test(arguments: byActivity)
    func aMappingWithoutTroubleIsMarkedByWhatItDoes(activity: FolderActivity, mark: FolderMark?) {
        #expect(FolderMark.of(Self.folder(activity)) == mark)
    }

    @Test func pausedComesFirstThenAProblemThenAConflict() {
        let everything = Self.folder(.paused, problems: [Self.problem], conflicts: [Self.conflict])

        #expect(FolderMark.of(everything) == .paused)
        #expect(FolderMark.of(Self.folder(.inStep, problems: [Self.problem], conflicts: [Self.conflict])) == .problem)
        #expect(FolderMark.of(Self.folder(.stopped, problems: [Self.problem])) == .problem)
        #expect(FolderMark.of(Self.folder(.syncing, conflicts: [Self.conflict])) == .conflicts)
        #expect(FolderMark.of(Self.folder(.firstPass, conflicts: [Self.conflict])) == .conflicts)
    }

    /// U19: right after the server's name (here none), before what a narrow card cuts off.
    @Test func aServersSessionInTheCopyShowsItsMarkFirst() {
        let texts = Texts.english

        let row = CardRows.session(Self.session(machineId: "build-server", detached: true), texts: texts,
                                   accounts: RemoteSamples.state().accounts, showAgent: false,
                                   folders: [Self.folder(.firstPass)])

        #expect(row.details == "files: copying · \(texts.noContext) · \(texts.working) · site-0a1b2c3d · Box · detached")
    }

    @Test func onlyTheMappingOfTheSessionsMachineAndFolderCounts() {
        let accounts = RemoteSamples.state().accounts
        let folders = [Self.folder(.paused, machineId: "other-server"),
                       Self.folder(.stopped, serverFolder: "/home/agents-toolkit/projects/shop-api-9f8e7d6c")]

        let server = CardRows.session(Self.session(machineId: "build-server", detached: nil), texts: .english,
                                      accounts: accounts, showAgent: false, folders: folders)
        let local = CardRows.session(Self.session(machineId: nil, detached: nil), texts: .english, accounts: accounts,
                                     showAgent: false, folders: [Self.folder(.paused, machineId: MachineIds.local)])

        #expect(!server.details.contains("files:"))
        #expect(!local.details.contains("files:"))
        #expect(FolderMark.of(machineId: "build-server", cwd: Self.copy, in: folders) == nil)
        #expect(FolderMark.of(machineId: "build-server", cwd: Self.copy, in: [Self.folder(.syncing)]) == nil)
    }

    @Test func theMarksAreWordedInBothLanguages() {
        let english = FolderMark.allCases.map(Texts.english.folderMark)
        let russian = FolderMark.allCases.map(Texts.russian.folderMark)

        #expect(english == ["files: paused", "files: problem", "files: conflicts", "files: preparing",
                            "files: copying", "files: stopped"])
        #expect(russian == ["файлы: пауза", "файлы: ошибка", "файлы: конфликты", "файлы: подготовка",
                            "файлы: копирование", "файлы: остановлены"])
        let row = CardRows.session(Self.session(machineId: "build-server", detached: nil), texts: .russian,
                                   accounts: RemoteSamples.state().accounts, showAgent: false,
                                   folders: [Self.folder(.inStep, conflicts: [Self.conflict])])
        #expect(row.details.hasPrefix("файлы: конфликты · "))
    }

    @Test func aListAskedBeforeAChangeIsOlderThanIt() {
        let first = [Self.folder(.firstPass)]
        let second = [Self.folder(.inStep)]
        let asked = FolderMappings.none.changes

        let changed = FolderMappings.none.changed(second)

        #expect(changed.listed(first, askedAt: asked) == changed)
        #expect(changed.listed(first, askedAt: changed.changes).folders == first)
        #expect(FolderMappings.none.listed(first, askedAt: asked).folders == first)
        #expect(changed.changed([]).folders.isEmpty)
    }

    private static func folder(_ activity: FolderActivity, machineId: String = "build-server",
                               serverFolder: String? = nil, problems: [FolderProblem] = [],
                               conflicts: [FolderConflict] = []) -> FolderState {
        FolderState(machineId: machineId, localFolder: "/home/user/Projects/site", serverFolder: serverFolder ?? copy,
                    activity: activity, conflicts: conflicts, problems: problems, repository: true)
    }

    private static func session(machineId: String?, detached: Bool?) -> ActiveSession {
        ActiveSession(pid: 41, sessionId: "s1", title: "Remote", status: .busy, cwd: copy, accountId: "main",
                      startedAt: RemoteSamples.now, agent: .claude, machineId: machineId,
                      launch: machineId == nil ? nil : "0123456789abcdef0123456789abcdef", detached: detached)
    }
}
