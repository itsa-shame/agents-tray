import Foundation
import Testing

@testable import AgentsTrayProtocol

/// The JSON the C# backend writes (Tests/Fixtures, written by codegen's AgentsTray.SwiftGen.Tests) reads into the
/// generated models and is written back with the same keys, so neither end drops a field of the other's.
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
        let type = try #require(WireTypes.all[typeName], "no generated type \(typeName)")
        try roundTrip(type, try Data(contentsOf: file))
    }

    @Test func aSnapshotKeepsItsValues() throws {
        let snapshot = try read(SessionsSnapshot.self, "SessionsSnapshot.1.json")

        #expect(snapshot.sessions.count == 2)
        #expect(snapshot.sessions[0].status == .busy)
        #expect(snapshot.sessions[0].startedAt.timeIntervalSince1970 == 1_794_916_400)
        #expect(snapshot.sessions[1].contextPercent == nil)
        #expect(snapshot.sessions[1].agent == .codex)
        #expect(snapshot.usage["main"]?.windows.first?.window == .fiveHour)
        #expect(snapshot.installed == [.claude, .codex])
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
