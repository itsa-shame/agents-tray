import Foundation

/// A line the backend sent without being asked: its method, and the whole line to read its parameters from.
public struct RpcNotificationLine: Sendable {
    public let method: String
    public let line: Data
}

/// One JSON-RPC connection to the backend: calls matched to their answers by id, notifications handed on in the order
/// they came. When the backend goes, every waiting call fails as unavailable and so does every later one.
public actor RpcConnection: RpcCalling {
    public nonisolated let notifications: AsyncStream<RpcNotificationLine>

    private let socket: UnixSocket
    private let notify: AsyncStream<RpcNotificationLine>.Continuation
    private let encoder = WireJSON.encoder()
    private let decoder = WireJSON.decoder()
    private var nextId = 1
    private var pending: [Int: CheckedContinuation<Data, any Error>] = [:]
    private var closedWaiters: [CheckedContinuation<Void, Never>] = []
    private var isClosed = false

    init(socket: UnixSocket) {
        self.socket = socket
        let (stream, continuation) = AsyncStream.makeStream(of: RpcNotificationLine.self)
        notifications = stream
        notify = continuation
    }

    /// Whether the backend is still there.
    public var isOpen: Bool { !isClosed }

    /// Starts reading the socket; called once, right after the connection is made.
    func start() {
        let lines = socket.lines()
        Task {
            for await line in lines { self.receive(line) }
            self.close()
        }
    }

    public func call<Result: Decodable & Sendable>(_ method: String, params: (any Encodable & Sendable)?) async throws
        -> Result
    {
        let line = try await send(method, params: params)
        do {
            return try decoder.decode(RpcResultEnvelope<Result>.self, from: line).result
        } catch let error as DecodingError {
            throw BackendError(.failed, "\(method): the answer does not read (\(error))")
        }
    }

    public func perform(_ method: String, params: (any Encodable & Sendable)?) async throws {
        let _: RpcVoid = try await call(method, params: params)
    }

    /// Lets the backend go: waiting calls fail, the notifications end.
    public func close() {
        guard !isClosed else { return }

        isClosed = true
        socket.close()
        for waiting in pending.values { waiting.resume(throwing: BackendError.gone) }
        pending.removeAll()
        notify.finish()
        for waiter in closedWaiters { waiter.resume() }
        closedWaiters.removeAll()
    }

    /// Returns when the connection has closed (the backend went, or `close()`).
    public func waitClosed() async {
        if isClosed { return }
        await withCheckedContinuation { closedWaiters.append($0) }
    }

    private func send(_ method: String, params: (any Encodable & Sendable)?) async throws -> Data {
        guard !isClosed else { throw BackendError.gone }

        let id = nextId
        nextId += 1
        let message = try RpcMessages.request(id: id, method: method, params: params, encoder: encoder)
        return try await withCheckedThrowingContinuation { continuation in
            pending[id] = continuation
            do {
                try socket.write(message)
            } catch {
                pending.removeValue(forKey: id)
                continuation.resume(throwing: error)
            }
        }
    }

    private func receive(_ line: Data) {
        guard let header = try? decoder.decode(RpcMessages.Header.self, from: line) else {
            ClientLog.shared.warning("backend: a line that is not JSON-RPC (\(line.count) bytes)")
            return
        }

        if let method = header.method {
            // The backend sends notifications only; a request from it would have an id and gets no answer.
            if header.id == nil { notify.yield(RpcNotificationLine(method: method, line: line)) }
            return
        }

        guard let id = header.id, let waiting = pending.removeValue(forKey: id) else { return }

        if let error = header.error {
            waiting.resume(throwing: error.backendError)
        } else {
            waiting.resume(returning: line)
        }
    }
}
