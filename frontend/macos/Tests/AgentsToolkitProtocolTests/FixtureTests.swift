import Foundation
import Testing

@testable import AgentsToolkitProtocol

/// The JSON the C# backend writes (Tests/Fixtures: the protocol's samples, docs/protocol/samples.md) reads into the
/// models and is written back with the same keys, so neither end drops a field of the other's.
struct FixtureTests {
    static let folder = URL(fileURLWithPath: #filePath)
        .deletingLastPathComponent().deletingLastPathComponent()
        .appendingPathComponent("Fixtures", isDirectory: true)

    static let files: [URL] = {
        let all = (try? FileManager.default.contentsOfDirectory(at: folder, includingPropertiesForKeys: nil)) ?? []
        return all.filter { $0.pathExtension == "json" }.sorted { $0.lastPathComponent < $1.lastPathComponent }
    }()

    @Test func theFixturesAreThere() {
        #expect(Self.files.count >= 20)
    }

    @Test(arguments: files)
    func aFixtureReadsAndWritesBackWithTheSameKeys(file: URL) throws {
        let typeName = String(file.lastPathComponent.split(separator: ".")[0])
        let type = try #require(WireTypes.all[typeName], "no model \(typeName) in WireTypes")
        try roundTrip(type, try Data(contentsOf: file))
    }

    @Test func aSnapshotKeepsItsValues() throws {
        let snapshot = try read(SessionsSnapshot.self, "SessionsSnapshot.1.json")

        #expect(snapshot.sessions.count == 3)
        #expect(snapshot.sessions[0].status == .busy)
        #expect(snapshot.sessions[0].startedAt.timeIntervalSince1970 == 1_794_916_400)
        #expect(snapshot.sessions[1].contextPercent == nil)
        #expect(snapshot.sessions[1].agent == .codex)
        #expect(snapshot.usage["main"]?.windows.first?.window == .fiveHour)
        #expect(snapshot.installed == [.claude, .codex])
    }

    @Test func machinesAndMachineIdsReadAsTheBackendWritesThem() throws {
        let local = try read(Machine.self, "Machine.1.json")
        let server = try read(Machine.self, "Machine.2.json")
        let snapshot = try read(SessionsSnapshot.self, "SessionsSnapshot.1.json")

        #expect(local.isLocal)
        #expect(local.id == MachineIds.local)
        #expect(local.endpoint == nil)
        #expect(!server.isLocal)
        #expect(server.endpoint?.address == "203.0.113.10")
        #expect(server.endpoint?.port == 22)
        #expect(server.endpoint?.user == "agents-toolkit")
        #expect(snapshot.sessions[0].machineId == nil)
        #expect(snapshot.sessions[1].machineId == "build-server")
        #expect(MachineIds.isLocal(snapshot.sessions[0].machineId))
        #expect(try read(SessionStop.self, "SessionStop.2.json").machineId == "build-server")
        #expect(!String(decoding: try WireJSON.encoder().encode(snapshot.sessions[0]), as: UTF8.self)
            .contains("machineId"))
    }

    @Test func flagsReadFromTheirNames() throws {
        let welcome = try read(BackendWelcome.self, "BackendWelcome.1.json")
        let hotkey = try #require(welcome.state.config.hotkeys.toggleCard)

        #expect(hotkey.modifiers == [.win, .alt])
        #expect(WireFlagsCoding.text(of: hotkey.modifiers.rawValue, names: HotkeyModifiers.wireNames) == "win, alt")
    }

    @Test func aClosedHierarchyReadsItsCase() throws {
        let plan = try read(SwitchPlan.self, "SwitchPlan.1.json")

        guard case .run(let run) = plan else {
            Issue.record("not a run: \(plan)")
            return
        }
        #expect(run.spec.fileName == "/usr/bin/npm")
        #expect(run.spec.environment["REMOVED"] == .some(nil))
    }

    @Test func aStartedLaunchNamesItselfAndItsSettlementNamesIt() throws {
        let outcome = try read(LaunchOutcome.self, "LaunchOutcome.1.json")
        guard case .started(let started) = outcome else {
            Issue.record("not started: \(outcome)")
            return
        }
        let settled = try read(LaunchSettled.self, "LaunchSettled.1.json")

        #expect(started.launchId == "0123456789abcdef0123456789abcdef")
        #expect(settled.launch == started.launchId)
        #expect(settled.settlement == .opened)
        #expect(try read(HelperSilence.self, "HelperSilence.1.json").launch == started.launchId)
        #expect(String(decoding: try WireJSON.encoder().encode(LaunchOutcome.started(.init())), as: UTF8.self)
            == #"{"kind":"started"}"#)
    }

    @Test func anAppWaitingForItsRestartSaysSoAndOthersLeaveItOut() throws {
        let json = Data((#"{"id":"webstorm","kind":"jetBrains","name":"WebStorm","path":"/w","#
            + #""helper":"installed","restartPending":true}"#).utf8)

        try roundTrip(LaunchApp.self, json)
        #expect(try WireJSON.decoder().decode(LaunchApp.self, from: json).restartPending == true)
        let plain = String(decoding: try WireJSON.encoder().encode(LaunchApp(id: "kitty", kind: .terminal, name: "kitty",
                                                                             path: "/k")), as: UTF8.self)
        #expect(!plain.contains("restartPending"))
    }

    @Test func aSettledLaunchIsANotification() throws {
        let line = Data(#"{"jsonrpc":"2.0","method":"launch.settled","params":{"launch":"ab","settlement":"timedOut"}}"#
            .utf8)

        let decoded = try BackendNotification.decode(method: BackendMethod.launchSettled, line: line,
                                                     using: WireJSON.decoder())
        guard case .launchSettled(let settled) = decoded else {
            Issue.record("not a settled launch: \(String(describing: decoded))")
            return
        }
        #expect(settled.launch == "ab")
        #expect(settled.settlement == .timedOut)
    }

    @Test func theBrowsersReadAsTheBackendWritesThem() throws {
        let welcome = try read(BackendWelcome.self, "BackendWelcome.1.json")
        let inventory = try read(BrowserInventory.self, "BrowserInventory.1.json")
        let created = try read(NewBrowserProfile.self, "NewBrowserProfile.1.json")

        #expect(welcome.state.config.browsers == [
            SubscriptionBrowser(accountId: "work", profile: BrowserProfile(browser: .chrome, folder: "Profile 2"))
        ])
        #expect(welcome.state.config.browsers[0].machineId == nil)
        #expect(inventory.browsers.map(\.browser) == [.chrome])
        #expect(inventory.browsers[0].profiles.map(\.hasClaudeExtension) == [false, true])
        #expect(created.profile == BrowserProfile(browser: .edge, folder: "AgentsToolkit-work"))
        guard case .started = created.outcome else {
            Issue.record("not started: \(created.outcome)")
            return
        }
        // A refused profile has no folder: the key is left out.
        let refused = NewBrowserProfile(outcome: .failed(.init(error: "no browser")))
        #expect(!String(decoding: try WireJSON.encoder().encode(refused), as: UTF8.self).contains("profile"))
    }

    @Test func aConfigWithoutBrowsersAndWithKeysThisBuildDoesNotKnowStillReads() throws {
        let welcome = try read(BackendWelcome.self, "BackendWelcome.1.json")
        let config = try JSONSerialization.jsonObject(with: WireJSON.encoder().encode(welcome.state.config))
        var older = try #require(config as? [String: Any])
        older["browsers"] = nil
        older["somethingNew"] = ["a": 1]

        let decoded = try WireJSON.decoder().decode(AppConfig.self, from: JSONSerialization.data(withJSONObject: older))

        #expect(decoded.browsers.isEmpty)
        #expect(decoded.language == welcome.state.config.language)
        let draft = Data(#"{"browsers":[{"accountId":"a","profile":{"browser":"edge","folder":"Default"},"machineId":"m"}],"x":1}"#.utf8)
        let read = try WireJSON.decoder().decode(SettingsDraft.self, from: draft)
        #expect(read.browsers?.first?.machineId == "m")
        #expect(read.language == nil)
        try roundTrip(SettingsDraft.self, Data(#"{"browsers":[]}"#.utf8))
    }

    private func read<T: WireModel>(_ type: T.Type, _ name: String) throws -> T {
        try WireJSON.decoder().decode(T.self, from: Data(contentsOf: Self.folder.appendingPathComponent(name)))
    }
}

private func roundTrip<T: WireModel>(_ type: T.Type, _ data: Data) throws {
    let first = try WireJSON.decoder().decode(T.self, from: data)
    let written = try WireJSON.encoder().encode(first)
    let second = try WireJSON.decoder().decode(T.self, from: written)
    #expect(first == second)

    let original = try JSONSerialization.jsonObject(with: data, options: [.fragmentsAllowed])
    let rewritten = try JSONSerialization.jsonObject(with: written, options: [.fragmentsAllowed])
    #expect(KeyShape.of(original) == KeyShape.of(rewritten), "\(T.self): the keys differ")
}

/// A JSON value's keys, nested: what both ends must agree on whatever the scalars' spelling (a date's offset).
indirect enum KeyShape: Equatable {
    case object([String: KeyShape])
    case array([KeyShape])
    case null
    case value

    static func of(_ json: Any) -> KeyShape {
        switch json {
        case let object as [String: Any]: .object(object.mapValues(of))
        case let array as [Any]: .array(array.map(of))
        case is NSNull: .null
        default: .value
        }
    }
}
