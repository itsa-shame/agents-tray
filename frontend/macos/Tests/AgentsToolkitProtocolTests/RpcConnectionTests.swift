import Foundation
import Testing

@testable import AgentsToolkitProtocol

/// The JSON-RPC connection against a stand-in backend on a real Unix socket.
struct RpcConnectionTests {
    @Test func aCallGetsItsAnswerAndItsParametersAreNamed() async throws {
        let server = try TestSocketServer()
        let seen = Recorder()
        server.serve { request in
            seen.add(request)
            return #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":["/a","/b"]}"#
        }
        let connection = try await connect(server)

        let folders = try await BackendAPI(rpc: connection).sessions.recentFolders(max: 3)

        #expect(folders == ["/a", "/b"])
        let request = try #require(seen.all.first)
        #expect(request["method"] as? String == "sessions.recentFolders")
        #expect((request["params"] as? [String: Any])?["max"] as? Int == 3)
        #expect(request["jsonrpc"] as? String == "2.0")
    }

    @Test func aRefusalCarriesTheBackendsKind() async throws {
        let server = try TestSocketServer()
        server.serve { request in
            #"{"jsonrpc":"2.0","id":\#(request["id"]!),"error":{"code":-32000,"message":"disk full","data":{"kind":"storage"}}}"#
        }
        let connection = try await connect(server)

        await #expect(throws: BackendError(.storage, "disk full")) {
            try await BackendAPI(rpc: connection).settings.showAllTiles()
        }
    }

    @Test func aServerModeRefusalReadsAsUnsupported() async throws {
        let server = try TestSocketServer()
        server.serve { request in
            #"{"jsonrpc":"2.0","id":\#(request["id"]!),"error":{"code":-32000,"message":"no desktop","data":{"kind":"unsupported"}}}"#
        }
        let connection = try await connect(server)

        await #expect(throws: BackendError(.unsupported, "no desktop")) {
            _ = try await BackendAPI(rpc: connection).launch.automaticTerminal()
        }
    }

    // A kind added after this client was built must still fail the call, as the catch-all the protocol promises.
    @Test func aKindThisClientDoesNotKnowReadsAsFailed() async throws {
        let server = try TestSocketServer()
        server.serve { request in
            #"{"jsonrpc":"2.0","id":\#(request["id"]!),"error":{"code":-32000,"message":"later","data":{"kind":"someday"}}}"#
        }
        let connection = try await connect(server)

        await #expect(throws: BackendError(.failed, "later")) {
            try await BackendAPI(rpc: connection).settings.showAllTiles()
        }
    }

    @Test func nullIsNoneForAnOptionalResult() async throws {
        let server = try TestSocketServer()
        server.serve { request in #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":null}"# }
        let connection = try await connect(server)

        let feed = try await BackendAPI(rpc: connection).installations.cachedFeed(agent: .claude)

        #expect(feed == nil)
    }

    @Test func aCleanThroughASessionLeavesTheMachineOut() async throws {
        let server = try TestSocketServer()
        let seen = Recorder()
        server.serve { request in
            seen.add(request)
            return #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":{"keptPackages":["libssl3"]}}"#
        }
        let connection = try await connect(server)

        let outcome = try await BackendAPI(rpc: connection).machines.clean(
            run: "clean-1", session: "0123456789abcdef0123456789abcdef", data: .everything)

        #expect(outcome.succeeded)
        #expect(outcome.keptPackages == ["libssl3"])
        let request = try #require(seen.all.first)
        let params = try #require(request["params"] as? [String: Any])
        #expect(request["method"] as? String == "machines.clean")
        #expect(params["run"] as? String == "clean-1")
        #expect(params["session"] as? String == "0123456789abcdef0123456789abcdef")
        #expect(!params.keys.contains("machineId"))
        #expect((params["data"] as? [String: Any])?["signIns"] as? Bool == true)
    }

    @Test func aVersionListNamesAServerAndLeavesThisComputerOut() async throws {
        let server = try TestSocketServer()
        let seen = Recorder()
        server.serve { request in
            seen.add(request)
            return #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":null}"#
        }
        let connection = try await connect(server)
        let api = BackendAPI(rpc: connection)

        _ = try await api.installations.cachedFeed(agent: .codex)
        _ = try await api.installations.cachedFeed(machineId: "build-server", agent: .codex)

        let params = seen.all.compactMap { $0["params"] as? [String: Any] }
        #expect(params.count == 2)
        #expect(!params[0].keys.contains("machineId"))
        #expect(params[1]["machineId"] as? String == "build-server")
        #expect(params[1]["agent"] as? String == "codex")
    }

    @Test func anAttachNamesTheServersSessionAndIsAnsweredAsALaunch() async throws {
        let server = try TestSocketServer()
        let seen = Recorder()
        server.serve { request in
            seen.add(request)
            return #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":{"kind":"started","launchId":"ab12"}}"#
        }
        let connection = try await connect(server)

        let outcome = try await BackendAPI(rpc: connection).sessions.attach(machineId: "build-server", pid: 41004)

        #expect(outcome == .started(LaunchOutcome.Started(launchId: "ab12")))
        let request = try #require(seen.all.first)
        let params = try #require(request["params"] as? [String: Any])
        #expect(request["method"] as? String == "sessions.attach")
        #expect(params["machineId"] as? String == "build-server")
        #expect(params["pid"] as? Int == 41004)
    }

    @Test func aCancelSaysWhetherTheRunWasThere() async throws {
        let server = try TestSocketServer()
        server.serve { request in #"{"jsonrpc":"2.0","id":\#(request["id"]!),"result":false}"# }
        let connection = try await connect(server)

        let cancelled = try await BackendAPI(rpc: connection).machines.cancel(run: "add-1")

        #expect(!cancelled)
    }

    @Test func aNotificationIsHandedOn() async throws {
        let server = try TestSocketServer()
        server.serve { _ in nil }
        let connection = try await connect(server)
        let failure = #"{"jsonrpc":"2.0","method":"launch.scriptFailed","params":{"permission":"denied","error":"no"}}"#

        server.push(failure)
        var iterator = connection.notifications.makeAsyncIterator()
        let notification = try #require(await iterator.next())

        let decoded = try BackendNotification.decode(method: notification.method, line: notification.line,
                                                     using: WireJSON.decoder())
        guard case .scriptFailed(let script) = decoded else {
            Issue.record("not a script failure: \(String(describing: decoded))")
            return
        }
        #expect(script.permission == .denied)
    }

    @Test func aBackendThatGoesFailsTheWaitingCallAndTheNextOnes() async throws {
        let server = try TestSocketServer()
        server.serve { _ in
            server.hangUp()
            return nil
        }
        let connection = try await connect(server)

        await #expect(throws: BackendError.gone) {
            _ = try await BackendAPI(rpc: connection).launch.automaticTerminal()
        }
        await connection.waitClosed()
        #expect(await connection.isOpen == false)
        await #expect(throws: BackendError.gone) {
            _ = try await BackendAPI(rpc: connection).launch.automaticTerminal()
        }
    }

    private func connect(_ server: TestSocketServer) async throws -> RpcConnection {
        let socket = try #require(try UnixSocket.connect(path: server.path))
        let connection = RpcConnection(socket: socket)
        await connection.start()
        return connection
    }
}

/// The requests the stand-in saw, from its own thread.
private final class Recorder: @unchecked Sendable {
    private let lock = NSLock()
    private var requests: [[String: Any]] = []

    var all: [[String: Any]] { lock.withLock { requests } }

    func add(_ request: [String: Any]) {
        lock.withLock { requests.append(request) }
    }
}
