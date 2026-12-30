import Foundation

/// The backend in its own process, as the app sees it: the settings and subscriptions as last published (the welcome,
/// then every `state.changed`), and the API. A call to a backend that has gone connects again first (starting it when
/// the options name an executable), and the state it then publishes replaces the mirror (C#'s RemoteBackend).
@MainActor
public final class RemoteBackend: RpcCalling {
    public private(set) var state: PublishedState
    public private(set) var info: BackendInfo
    /// The backend's build as its welcome said it (`<Version>+<commit>`): the server part an update puts on a server.
    public private(set) var build: String?

    /// After the state changed (both values are the new ones).
    public var onStateChanged: (() -> Void)?

    /// macOS: osascript failed after a launch had been reported as started.
    public var onScriptFailed: ((ScriptFailure) -> Void)?

    /// An IDE launch no helper picked up in time (the request was withdrawn).
    public var onHelperSilent: ((HelperSilence) -> Void)?

    /// A launch answered as started has come out: its agent opened, its IDE launch was dropped, or its time is up.
    public var onLaunchSettled: ((LaunchSettled) -> Void)?

    /// The prompt of a session an agent asked for did not get into its input: the user is offered to copy it.
    public var onPromptNotTyped: ((UntypedPrompt) -> Void)?

    /// A step of a server's setup, update or clean as it goes (`machines.progress`).
    public var onMachinesProgress: ((MachineProgress) -> Void)?

    /// The stored servers changed (`machines.changed`): the machines as `machines.list` gives them now.
    public var onMachinesChanged: ((MachinesChange) -> Void)?

    /// A folder mapping changed (`folders.changed`): every mapping as `folders.list` gives them now.
    public var onFoldersChanged: ((FoldersChange) -> Void)?

    /// The shared memory's store changed (`memory.changed`): a download's progress, a start, a stop, a failure.
    public var onMemoryChanged: ((MemoryInfo) -> Void)?

    /// The shared toolkit changed (`toolkit.changed`): a pass, its start, the setting.
    public var onToolkitChanged: ((ToolkitInfo) -> Void)?

    /// The connection was made again (a new backend, maybe): what was waited on before is not coming.
    public var onReconnected: (() -> Void)?

    public nonisolated var api: BackendAPI { BackendAPI(rpc: self) }

    private let connector: BackendConnector
    private var connection: RpcConnection
    private var reconnecting: Task<RpcConnection, any Error>?
    private var listening: Task<Void, Never>?
    private let decoder = WireJSON.decoder()

    private init(connector: BackendConnector, connection: RpcConnection, welcome: BackendWelcome) {
        self.connector = connector
        self.connection = connection
        state = welcome.state
        info = welcome.info
        build = welcome.build
        listen(to: connection)
    }

    /// Connects (starting the backend when the options say how) and mirrors its state.
    public static func connect(options: BackendClientOptions) async throws -> RemoteBackend {
        let connector = BackendConnector(options: options)
        let (connection, welcome) = try await connector.connect()
        ClientLog.shared.information(
            "backend: connected, protocol \(welcome.protocol), build \(welcome.build ?? "?"), data \(welcome.info.dataDir)")
        return RemoteBackend(connector: connector, connection: connection, welcome: welcome)
    }

    public func call<Result: Decodable & Sendable>(_ method: String, params: (any Encodable & Sendable)?) async throws
        -> Result
    {
        let current = try await currentConnection()
        return try await current.call(method, params: params)
    }

    public func perform(_ method: String, params: (any Encodable & Sendable)?) async throws {
        let current = try await currentConnection()
        try await current.perform(method, params: params)
    }

    /// Asks the backend to exit (the tray quits) and lets the connection go; one that does not answer within `wait`
    /// ends by itself once its last client has gone.
    public func shutdown(wait: Duration) async {
        let current = connection
        if await current.isOpen {
            do {
                try await withTimeout(wait) { try await ConnectionAPI(rpc: current).exit() }
            } catch {
                ClientLog.shared.information("backend: it did not confirm the exit (\(error.localizedDescription))")
            }
        }
        listening?.cancel()
        await current.close()
    }

    /// The connection, made again when the backend has gone; concurrent callers share one attempt.
    private func currentConnection() async throws -> RpcConnection {
        if await connection.isOpen { return connection }
        if let reconnecting { return try await reconnecting.value }

        ClientLog.shared.warning("backend: the connection was lost; connecting again")
        let connector = connector
        let attempt = Task { () throws -> (RpcConnection, BackendWelcome) in try await connector.connect() }
        let shared = Task { @MainActor [weak self] () throws -> RpcConnection in
            defer { self?.reconnecting = nil }
            let (fresh, welcome) = try await attempt.value
            self?.adopt(fresh, welcome: welcome)
            return fresh
        }
        reconnecting = shared
        return try await shared.value
    }

    private func adopt(_ fresh: RpcConnection, welcome: BackendWelcome) {
        connection = fresh
        build = welcome.build
        listen(to: fresh)
        onReconnected?()
        publish(welcome.state, info: welcome.info)
    }

    private func listen(to connection: RpcConnection) {
        listening?.cancel()
        let notifications = connection.notifications
        listening = Task { [weak self] in
            for await notification in notifications {
                guard !Task.isCancelled else { return }
                self?.receive(notification)
            }
        }
    }

    private func receive(_ notification: RpcNotificationLine) {
        do {
            switch try BackendNotification.decode(method: notification.method, line: notification.line,
                                                  using: decoder)
            {
            case .stateChanged(let published):
                publish(published, info: info)
            case .scriptFailed(let failure):
                onScriptFailed?(failure)
            case .helperSilent(let silence):
                onHelperSilent?(silence)
            case .launchSettled(let settled):
                onLaunchSettled?(settled)
            case .promptNotTyped(let untyped):
                onPromptNotTyped?(untyped)
            case .machinesProgress(let progress):
                onMachinesProgress?(progress)
            case .machinesChanged(let change):
                onMachinesChanged?(change)
            case .foldersChanged(let change):
                onFoldersChanged?(change)
            case .memoryChanged(let info):
                onMemoryChanged?(info)
            case .toolkitChanged(let info):
                onToolkitChanged?(info)
            case nil:
                ClientLog.shared.debug("backend: a \(notification.method) notification this client does not know")
            }
        } catch {
            ClientLog.shared.error("backend: a \(notification.method) notification does not read: \(error)")
        }
    }

    private func publish(_ published: PublishedState, info: BackendInfo) {
        state = published
        self.info = info
        onStateChanged?()
    }
}
