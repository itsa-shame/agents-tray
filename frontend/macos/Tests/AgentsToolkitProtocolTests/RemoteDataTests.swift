import Foundation
import Testing

@testable import AgentsToolkitProtocol

/// Protocol 4's samples (Tests/Fixtures, docs/protocol/samples.md) read with their values: a server's connection, its
/// part of a scan, its own settings, its subscriptions by key, its pins, the commands its terminals would run, its
/// sessions in the tray's tmux and their focus.
struct RemoteDataTests {
    @Test func theProtocolIsFive() throws {
        #expect(BackendProtocol.version == 5)
        #expect(try read(BackendHello.self, "BackendHello.1.json").protocol == 5)
        #expect(try read(BackendWelcome.self, "BackendWelcome.1.json").protocol == 5)
    }

    @Test func aServersConnectionSaysWhyItIsUnreachableAndWhenItIsTriedAgain() throws {
        let server = try read(Machine.self, "Machine.2.json")
        let connection = try #require(server.connection)

        #expect(connection.state == .unreachable)
        #expect(!connection.isConnected)
        #expect(connection.problem == .unreachable)
        #expect(connection.detail?.contains("Connection timed out") == true)
        #expect(connection.retryAt.map { $0 > connection.since } == true)
        #expect(try read(Machine.self, "Machine.1.json").connection == nil)
        #expect(try read(MachinesChange.self, "MachinesChange.1.json").machines[1].connection == connection)
        #expect(try read(MachineConnection.self, "MachineConnection.1.json") == connection)
    }

    @Test func aScanHoldsAServersPartAndItsUsageByKey() throws {
        let snapshot = try read(SessionsSnapshot.self, "SessionsSnapshot.1.json")
        let server = try #require(snapshot.servers.first)

        #expect(server.machineId == "build-server")
        #expect(server.installed == [.claude, .codex])
        #expect(server.signedIn == [.codex])
        #expect(server.mainPlan == "Pro")
        #expect(server.stale)
        #expect(snapshot.usage["build-server/codex"]?.machineId == "build-server")
        #expect(snapshot.usage["build-server/codex"]?.plan == "Plus")
        #expect(snapshot.usage["main"]?.machineId == nil)
        #expect(try read(ServerScan.self, "ServerScan.1.json") == server)
    }

    @Test func thePublishedStateCarriesAServersSettingsSubscriptionsKeysAndPins() throws {
        let state = try read(PublishedState.self, "PublishedState.1.json")
        let server = try #require(state.servers.first)
        let codex = try #require(server.launchConfigs[.codex])

        #expect(server.machineId == "build-server")
        #expect(codex.machineId == "build-server")
        #expect(codex.subscriptions["codex"] == "fast")
        #expect(server.versions[.codex]?.pinned == "0.172.0")
        #expect(state.accounts.defaultCodexAccountId == "build-server/codex")
        #expect(state.config.tiles["build-server/main"]?.color == .blue)
        #expect(state.config.launchMethods.subscriptions.contains {
            $0.accountId == "build-server/main" && $0.appId == "foot"
        })
        #expect(state.config.pinnedSessions.first { $0.machineId == "build-server" }?.id
            == "11111111-2222-4333-8444-555555555569")
        #expect(try read(ServerSettings.self, "ServerSettings.1.json") == server)
        #expect(try read(BackendWelcome.self, "BackendWelcome.1.json").state == state)
    }

    @Test func aServersSessionInTheTraysTmuxNamesItsLaunchAndSaysWhenItIsDetached() throws {
        let snapshot = try read(SessionsSnapshot.self, "SessionsSnapshot.1.json")
        let local = snapshot.sessions[0]
        let server = snapshot.sessions[1]

        #expect(server.machineId == "build-server")
        #expect(server.launch == "0123456789abcdef0123456789abcdef")
        #expect(server.detached == true)
        #expect(local.launch == nil)
        #expect(local.detached == nil)
        let written = String(decoding: try WireJSON.encoder().encode(local), as: UTF8.self)
        #expect(!written.contains("launch"))
        #expect(!written.contains("detached"))
        #expect(local.headless == nil)
        #expect(snapshot.sessions[2].headless == true)
        let untyped = try read(UntypedPrompt.self, "UntypedPrompt.1.json")
        #expect(untyped.outcome == .notTyped)
        #expect(untyped.prompt == "Fix the\nlogin page")
    }

    @Test func aFocusOfAServersSessionNamesTheLocalProcessWhoseTerminalShowsIt() throws {
        let handled = try read(SessionFocusOutcome.self, "SessionFocusOutcome.1.json")
        let shownHere = try read(SessionFocusOutcome.self, "SessionFocusOutcome.3.json")

        #expect(shownHere == SessionFocusOutcome(handled: false, localPid: 52010))
        #expect(handled.localPid == nil)
        #expect(handled.window == 2_753_736)
        #expect(!String(decoding: try WireJSON.encoder().encode(handled), as: UTF8.self).contains("localPid"))
        #expect(BackendMethod.sessionsAttach == "sessions.attach")
    }

    @Test func aLaunchCommandIsACommandOrARefusal() throws {
        let command = try read(LaunchCommand.self, "LaunchCommand.1.json")
        let refused = try read(LaunchCommand.self, "LaunchCommand.2.json")

        #expect(command.spec?.fileName == "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli")
        #expect(command.spec?.arguments.last == "--device-auth")
        #expect(command.spec?.environment["PATH"]??.hasPrefix("/home/agents-toolkit/.local/bin:") == true)
        #expect(command.refusal == nil)
        #expect(refused.spec == nil)
        guard case .cliMissing(let missing) = refused.refusal else {
            Issue.record("not cliMissing: \(String(describing: refused.refusal))")
            return
        }
        #expect(missing.path == "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli")
    }

    private func read<T: WireModel>(_ type: T.Type, _ name: String) throws -> T {
        try WireJSON.decoder().decode(T.self, from: Data(contentsOf: FixtureTests.folder.appendingPathComponent(name)))
    }
}
