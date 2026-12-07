import Foundation

/// Where a client finds the backend and how it starts one (C#'s BackendClientOptions).
public struct BackendClientOptions: Sendable {
    /// The folder of the backend's lock and socket (the data folder's `backend`).
    public let backendDir: URL
    /// Who connects, for the backend's log.
    public let clientName: String
    /// The backend to start when its socket does not answer; nil: never start one.
    public let executable: URL?
    /// The started backend's switches (the CLI's path, made-up data…).
    public let arguments: [String]
    /// The build this client was made with (`Version+commit`); a backend of another one is started again. Nil (a build
    /// from the package, not the bundle script): any backend build is taken.
    public let build: String?
    /// How long a started backend has to open its socket.
    public var startTimeout: Duration = .seconds(20)

    public init(backendDir: URL, clientName: String, executable: URL? = nil, arguments: [String] = [],
                build: String? = nil)
    {
        self.backendDir = backendDir
        self.clientName = clientName
        self.executable = executable
        self.arguments = arguments
        self.build = build
    }

    var socketPath: String { backendDir.appendingPathComponent(BackendProtocol.socketName).path }
}

/// Opens a connection to the backend: its socket if it listens, else a backend started and waited for; then the hello.
/// A backend of another protocol, or of another build when this client may start one, is told to exit and started
/// again, once (C#'s BackendConnector).
public struct BackendConnector: Sendable {
    private static let pollEvery: Duration = .milliseconds(100)
    private static let exitWait: Duration = .seconds(5)

    public let options: BackendClientOptions

    public init(options: BackendClientOptions) {
        self.options = options
    }

    /// A connection that said hello, with the backend's welcome.
    public func connect() async throws -> (RpcConnection, BackendWelcome) {
        var attempt = 0
        while true {
            let connection = try await open()
            let welcome: BackendWelcome
            do {
                welcome = try await ConnectionAPI(rpc: connection).hello(
                    BackendHello(protocol: BackendProtocol.version, client: options.clientName, build: options.build))
            } catch {
                await connection.close()
                throw error
            }

            let otherBuild = options.executable != nil && options.build != nil && welcome.build != options.build
            if welcome.protocol == BackendProtocol.version && !otherBuild { return (connection, welcome) }

            ClientLog.shared.warning(
                "backend: it speaks protocol \(welcome.protocol) (build \(welcome.build ?? "?")), this client "
                    + "\(BackendProtocol.version) (\(options.build ?? "?")); starting it again")
            await retire(connection)
            if attempt > 0 || options.executable == nil {
                throw BackendError(
                    .unavailable,
                    "The backend speaks protocol \(welcome.protocol), this client \(BackendProtocol.version).")
            }
            attempt += 1
        }
    }

    private func open() async throws -> RpcConnection {
        var socket = try UnixSocket.connect(path: options.socketPath)
        if socket == nil, let executable = options.executable {
            try BackendProcess.start(executable, arguments: options.arguments)
            let deadline = ContinuousClock.now + options.startTimeout
            while socket == nil, ContinuousClock.now < deadline {
                try await Task.sleep(for: Self.pollEvery)
                socket = try UnixSocket.connect(path: options.socketPath)
            }
        }

        guard let socket else {
            throw BackendError(.unavailable, "No backend listens on \(options.socketPath).")
        }

        let connection = RpcConnection(socket: socket)
        await connection.start()
        return connection
    }

    /// Tells a backend to exit and waits until it has let its socket go.
    private func retire(_ connection: RpcConnection) async {
        _ = try? await withTimeout(Self.exitWait) { try await ConnectionAPI(rpc: connection).exit() }
        await connection.close()

        let deadline = ContinuousClock.now + Self.exitWait
        while ContinuousClock.now < deadline {
            guard let still = try? UnixSocket.connect(path: options.socketPath) else { break }
            still.close()
            try? await Task.sleep(for: Self.pollEvery)
        }

        // The socket goes before the process and its lock; a backend started at once would find the lock taken.
        try? await Task.sleep(for: Self.exitWait / 5)
    }
}

/// Runs `work`, failing with `unavailable` when it takes longer than `limit`.
public func withTimeout<T: Sendable>(_ limit: Duration, _ work: @escaping @Sendable () async throws -> T) async throws
    -> T
{
    try await withThrowingTaskGroup(of: T.self) { group in
        group.addTask { try await work() }
        group.addTask {
            try await Task.sleep(for: limit)
            throw BackendError(.unavailable, "The backend did not answer within \(limit).")
        }
        defer { group.cancelAll() }
        guard let first = try await group.next() else { throw BackendError.gone }
        return first
    }
}
