import Foundation
import Testing

@testable import AgentsToolkitProtocol

/// The folder mappings (stage R6; Tests/Fixtures, docs/protocol/samples.md): a mapping's state, its conflicts and
/// problems, the review a launch or `folders.map` gives, the answers and outcomes, the notification and the calls.
struct FolderTests {
    @Test func aMappingInStepCarriesItsConflictsProblemsAndRules() throws {
        let folder = try read(FolderState.self, "FolderState.1.json")

        #expect(folder.machineId == "build-server")
        #expect(folder.localFolder == "/home/user/Projects/site")
        #expect(folder.serverFolder == "/home/agents-toolkit/projects/site-0a1b2c3d")
        #expect(folder.activity == .inStep)
        #expect(folder.conflicts.map(\.kind) == [.bothChanged, .kindsDiffer])
        #expect(folder.conflicts[1].local == FolderSide(kind: .directory))
        #expect(folder.conflicts[1].server.executable)
        #expect(folder.problems.map(\.kind) == [.diverged, .scan])
        #expect(folder.problems[0].ref == "refs/heads/main")
        #expect(folder.problems[0].local == "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3")
        #expect(folder.problems[1].path == "link-abs")
        #expect(folder.ignores == ["!/.env.example"])
        #expect(folder.lineEndings == .crlf)
        #expect(folder.repository)
        #expect(folder.exchangedAt == WireDate.parse("2026-11-17T12:03:20+00:00"))
    }

    @Test func aMappingSaysWhenItsFilesAndHistoryLastMovedAndFromWhichSide() throws {
        let folder = try read(FolderState.self, "FolderState.1.json")
        let fresh = try read(FolderState.self, "FolderState.2.json")

        #expect(folder.syncedAt == WireDate.parse("2026-11-17T12:00:20+00:00"))
        #expect(folder.syncedFrom == .server)
        #expect(folder.historyMovedAt == WireDate.parse("2026-11-17T10:03:20+00:00"))
        #expect(folder.historyMovedFrom == .local)
        #expect(try text(of: folder).contains(#""syncedFrom":"server""#))
        #expect(fresh.syncedAt == nil)
        #expect(fresh.syncedFrom == nil)
        #expect(fresh.historyMovedFrom == nil)
        #expect(!(try text(of: fresh)).contains("synced"))
        #expect(try WireJSON.decoder().decode(FolderSource.self, from: Data(#""both""#.utf8)) == .both)
    }

    @Test func mutagenSaysWhatRunsHereAndWhichMappingASessionKeeps() throws {
        let mutagen = try read(MutagenInfo.self, "MutagenInfo.1.json")

        #expect(mutagen.version == "0.18.1")
        #expect(mutagen.installed)
        #expect(mutagen.daemonRunning)
        #expect(mutagen.error == nil)
        #expect(mutagen.sessions.map(\.status) == ["watching", "staging-beta", "halted-on-root-deletion"])
        #expect(mutagen.sessions[0].machineId == "build-server")
        #expect(mutagen.sessions[0].localFolder == "/home/user/Projects/site")
        #expect(mutagen.sessions[0].successfulCycles == 42)
        #expect(mutagen.sessions[1].serverBytes == 925_575_213)
        #expect(mutagen.sessions[2].machineId == nil)
        #expect(mutagen.sessions[2].paused)
        #expect(mutagen.sessions[2].lastError == "root deleted")
        let bare = try WireJSON.decoder().decode(MutagenInfo.self, from: Data(#"{"version":"0.18.1"}"#.utf8))
        #expect(bare == MutagenInfo(version: "0.18.1"))
        #expect(!(try text(of: bare)).contains("error"))
    }

    @Test func aPassAndADownloadSayHowFarTheyCame() throws {
        let pass = try read(FolderState.self, "FolderState.2.json")
        let paused = try read(FolderState.self, "FolderState.3.json")
        let download = try read(FolderState.self, "FolderState.4.json")

        #expect(pass.activity == .firstPass)
        #expect(pass.progress == FolderProgress(files: 6000, bytes: 925_575_213, totalFiles: 30_002,
                                                totalBytes: 1_101_000_000))
        #expect(paused.activity == .paused)
        #expect(paused.problems.first?.kind == .connection)
        #expect(!paused.repository)
        #expect(paused.ignores.contains(".DS_Store"))
        #expect(download.activity == .preparing)
        #expect(download.preparing == .download)
        #expect(download.progress?.totalFiles == nil)
        let written = try text(of: download)
        #expect(!written.contains("exchangedAt"))
        #expect(!written.contains("totalFiles"))
        #expect(written.contains(#""conflicts":[]"#))
    }

    @Test func aChangeCarriesEveryMappingAsTheListGivesThem() throws {
        let change = try read(FoldersChange.self, "FoldersChange.1.json")
        let list = try (1...4).map { try read(FolderState.self, "FolderState.\($0).json") }

        #expect(change.folders == list)
    }

    @Test func aMappingWithoutListsReadsThemAsEmptyAndAnUnknownActivityDoesNotRead() throws {
        let bare = Data((#"{"machineId":"build-server","localFolder":"/l","serverFolder":"/s","activity":"syncing","#
            + #""lineEndings":"none","repository":false}"#).utf8)
        let later = Data((#"{"machineId":"build-server","localFolder":"/l","serverFolder":"/s","activity":"someday","#
            + #""lineEndings":"none","repository":false}"#).utf8)

        let folder = try WireJSON.decoder().decode(FolderState.self, from: bare)

        #expect(folder.conflicts.isEmpty)
        #expect(folder.problems.isEmpty)
        #expect(folder.gitIgnores.isEmpty)
        #expect(folder.lineEndings == LineEndingChoice.none)
        #expect(throws: DecodingError.self) {
            _ = try WireJSON.decoder().decode(FolderState.self, from: later)
        }
    }

    @Test func everyMapOutcomeReadsItsCase() throws {
        let review = try read(FolderReview.self, "FolderReview.1.json")
        let pass = try read(FolderState.self, "FolderState.2.json")
        let outcomes = try (1...3).map { try read(FolderMapOutcome.self, "FolderMapOutcome.\($0).json") }
        let refused = try kind(of: outcomes[2])

        #expect(outcomes[0] == .review(FolderMapOutcome.Review(folder: review)))
        #expect(outcomes[1] == .mapped(FolderMapOutcome.Mapped(folder: pass)))
        #expect(outcomes[2] == .refused(FolderMapOutcome.Refused(reason: .uncommittedChanges, detail: " M README.md")))
        #expect(refused == "refused")
        #expect(review.crlf == CrlfFacts(files: 4550, uncommitted: false))
        #expect(review.ignores.isEmpty)
        #expect(review.ignoredNow.last == "src/web/node_modules/")
    }

    @Test func aLaunchInAFolderWithoutACopyCarriesItsReview() throws {
        let outcome = try read(LaunchOutcome.self, "LaunchOutcome.8.json")
        let review = try read(FolderReview.self, "FolderReview.1.json")
        let written = try kind(of: outcome)

        guard case .folderNotMapped(let missing) = outcome else {
            Issue.record("not folderNotMapped: \(outcome)")
            return
        }
        #expect(missing.review == review)
        #expect(written == "folderNotMapped")
    }

    @Test func aLaunchNobodyWasAskedAboutCarriesWhatTheServerCouldHave() throws {
        let outcome = try read(LaunchOutcome.self, "LaunchOutcome.9.json")
        let written = try kind(of: outcome)

        guard case .accessNotGiven(let missing) = outcome else {
            Issue.record("not accessNotGiven: \(outcome)")
            return
        }
        #expect(missing.offer.servers == [OfferedServer(name: "docs", hasSecrets: false),
                                          OfferedServer(name: "tracker", hasSecrets: true)])
        #expect(missing.offer.last == ServerAccessAnswer(servers: ["docs"], guides: true, agentSessions: true))
        #expect(written == "accessNotGiven")
    }

    @Test func theAnswersAndResolutionsWriteWhatTheyHold() throws {
        let answers = try read(FolderAnswers.self, "FolderAnswers.1.json")
        let file = try read(FolderResolution.self, "FolderResolution.1.json")
        let branch = try read(FolderResolution.self, "FolderResolution.2.json")

        #expect(answers == FolderAnswers(ignores: ["!/.env.example"], lineEndings: .crlf))
        #expect(file == FolderResolution(keep: .local, path: "src/app.ts"))
        #expect(branch == FolderResolution(keep: .server, ref: "refs/heads/main"))
        let fileText = try text(of: file)
        let branchText = try text(of: branch)
        #expect(!fileText.contains("ref"))
        #expect(!branchText.contains("path"))
    }

    @Test func aChangeIsANotification() throws {
        let line = Data((#"{"jsonrpc":"2.0","method":"folders.changed","params":{"folders":[{"machineId":"build-server","#
            + #""localFolder":"/l","serverFolder":"/s","activity":"firstPass","conflicts":[],"problems":[],"#
            + #""gitIgnores":[],"ignores":[],"lineEndings":"none","repository":true}]}}"#).utf8)

        let decoded = try BackendNotification.decode(method: BackendMethod.foldersChanged, line: line,
                                                     using: WireJSON.decoder())

        guard case .foldersChanged(let change) = decoded else {
            Issue.record("not a folders change: \(String(describing: decoded))")
            return
        }
        #expect(change.folders.map(\.activity) == [.firstPass])
    }

    /// C#'s BackendProtocol: both ends spell every name the same.
    @Test(arguments: [
        (BackendMethod.foldersChanged, "folders.changed"),
        (BackendMethod.foldersList, "folders.list"),
        (BackendMethod.foldersMap, "folders.map"),
        (BackendMethod.foldersUnmap, "folders.unmap"),
        (BackendMethod.foldersSetIgnores, "folders.setIgnores"),
        (BackendMethod.foldersResolve, "folders.resolve"),
        (BackendMethod.foldersExchange, "folders.exchange"),
        (BackendMethod.foldersMutagen, "folders.mutagen")
    ])
    func aFoldersMethodHasItsCSharpName(name: String, csharp: String) {
        #expect(name == csharp)
    }

    @Test func aMapNamesItsParametersAndLeavesOutAnswersItHasNot() async throws {
        let server = try TestSocketServer()
        let seen = FolderCalls()
        server.serve { request in
            seen.add(request)
            return #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":{"kind":"refused","reason":"gitFailed","detail":"x"}}"#
        }
        let socket = try #require(try UnixSocket.connect(path: server.path))
        let connection = RpcConnection(socket: socket)
        await connection.start()
        let api = BackendAPI(rpc: connection).folders

        _ = try await api.map(machineId: "build-server", folder: "/home/user/Projects/site")
        let outcome = try await api.map(machineId: "build-server", folder: "/home/user/Projects/site",
                                        answers: FolderAnswers(ignores: [], lineEndings: .crlf))

        #expect(outcome == .refused(FolderMapOutcome.Refused(reason: .gitFailed, detail: "x")))
        let params = seen.all.compactMap { $0["params"] as? [String: Any] }
        #expect(seen.all.map { $0["method"] as? String } == ["folders.map", "folders.map"])
        #expect(params.count == 2)
        #expect(Set(params[0].keys) == ["machineId", "folder"])
        #expect(params[1]["folder"] as? String == "/home/user/Projects/site")
        #expect((params[1]["answers"] as? [String: Any])?["lineEndings"] as? String == "crlf")
    }

    private func read<T: WireModel>(_ type: T.Type, _ name: String) throws -> T {
        try WireJSON.decoder().decode(T.self, from: Data(contentsOf: FixtureTests.folder.appendingPathComponent(name)))
    }

    private func text<T: WireModel>(of value: T) throws -> String {
        try String(decoding: WireJSON.encoder().encode(value), as: UTF8.self)
    }

    /// The `kind` a value writes (the encoder does not keep the keys' order).
    private func kind<T: WireModel>(of value: T) throws -> String? {
        let object = try JSONSerialization.jsonObject(with: WireJSON.encoder().encode(value)) as? [String: Any]
        return object?["kind"] as? String
    }
}

/// The requests the stand-in saw, from its own thread.
private final class FolderCalls: @unchecked Sendable {
    private let lock = NSLock()
    private var requests: [[String: Any]] = []

    var all: [[String: Any]] { lock.withLock { requests } }

    func add(_ request: [String: Any]) {
        lock.withLock { requests.append(request) }
    }
}
