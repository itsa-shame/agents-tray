// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Config.Machines.MachineIds
public enum MachineIds {
    /// This computer: always there, never stored. On the wire an absent machine id is this computer too.
    public static let local = "local"

    /// Whether `id` names this computer: `local`, or no id at all.
    public static func isLocal(_ id: String?) -> Bool {
        id == nil || id == local
    }
}

/// AgentsToolkit.Domain.Config.Machines.Machine
public struct Machine: WireModel {
    public let id: String
    public let name: String
    public let endpoint: SshEndpoint?
    public let knownBuild: String?
    /// How the local backend's link to the server stands now; nil for this computer (and never stored).
    public let connection: MachineConnection?
    /// The server's part of the shared memory as it last answered; nil for this computer and before a server's first
    /// answer (never stored).
    public let memory: MachineMemory?

    public init(id: String, name: String, endpoint: SshEndpoint? = nil, knownBuild: String? = nil,
                connection: MachineConnection? = nil, memory: MachineMemory? = nil) {
        self.id = id
        self.name = name
        self.endpoint = endpoint
        self.knownBuild = knownBuild
        self.connection = connection
        self.memory = memory
    }

    /// Whether it is this computer (not written: the id says it).
    public var isLocal: Bool { MachineIds.isLocal(id) }

    private enum CodingKeys: String, CodingKey {
        case id
        case name
        case endpoint
        case knownBuild
        case connection
        case memory
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        name = try container.decode(String.self, forKey: .name)
        endpoint = try container.decodeIfPresent(SshEndpoint.self, forKey: .endpoint)
        knownBuild = try container.decodeIfPresent(String.self, forKey: .knownBuild)
        connection = try container.decodeIfPresent(MachineConnection.self, forKey: .connection)
        memory = try container.decodeIfPresent(MachineMemory.self, forKey: .memory)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(name, forKey: .name)
        try container.encodeIfPresent(endpoint, forKey: .endpoint)
        try container.encodeIfPresent(knownBuild, forKey: .knownBuild)
        try container.encodeIfPresent(connection, forKey: .connection)
        try container.encodeIfPresent(memory, forKey: .memory)
    }
}

/// AgentsToolkit.Domain.Machines.MachineConnectionState
public enum MachineConnectionState: String, WireEnum {
    case connecting
    case connected
    case unreachable
    case needsUpdate
}

/// AgentsToolkit.Domain.Machines.ServerProblem
public enum ServerProblem: String, WireEnum {
    case sshMissing
    case hostKeyUnknown
    case hostKeyChanged
    case authenticationFailed
    case unreachable
    case notInstalled
    case otherProtocol
    case otherBuild
    case failed
}

/// AgentsToolkit.Domain.Machines.MachineConnection
public struct MachineConnection: WireModel {
    public let state: MachineConnectionState
    public let since: Date
    public let problem: ServerProblem?
    public let detail: String?
    public let build: String?
    public let retryAt: Date?

    public init(state: MachineConnectionState, since: Date, problem: ServerProblem? = nil, detail: String? = nil,
                build: String? = nil, retryAt: Date? = nil) {
        self.state = state
        self.since = since
        self.problem = problem
        self.detail = detail
        self.build = build
        self.retryAt = retryAt
    }

    /// Whether the server's data in the answers is current (not written: the state says it).
    public var isConnected: Bool { state == .connected }

    private enum CodingKeys: String, CodingKey {
        case state
        case since
        case problem
        case detail
        case build
        case retryAt
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        state = try container.decode(MachineConnectionState.self, forKey: .state)
        since = try container.decode(Date.self, forKey: .since)
        problem = try container.decodeIfPresent(ServerProblem.self, forKey: .problem)
        detail = try container.decodeIfPresent(String.self, forKey: .detail)
        build = try container.decodeIfPresent(String.self, forKey: .build)
        retryAt = try container.decodeIfPresent(Date.self, forKey: .retryAt)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(state, forKey: .state)
        try container.encode(since, forKey: .since)
        try container.encodeIfPresent(problem, forKey: .problem)
        try container.encodeIfPresent(detail, forKey: .detail)
        try container.encodeIfPresent(build, forKey: .build)
        try container.encodeIfPresent(retryAt, forKey: .retryAt)
    }
}

/// AgentsToolkit.Domain.Config.Machines.SshEndpoint
public struct SshEndpoint: WireModel {
    public let address: String
    public let port: Int
    public let user: String
    public let identityFile: String?

    public init(address: String, port: Int = 22, user: String, identityFile: String? = nil) {
        self.address = address
        self.port = port
        self.user = user
        self.identityFile = identityFile
    }

    private enum CodingKeys: String, CodingKey {
        case address
        case port
        case user
        case identityFile
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        address = try container.decode(String.self, forKey: .address)
        port = try container.decode(Int.self, forKey: .port)
        user = try container.decode(String.self, forKey: .user)
        identityFile = try container.decodeIfPresent(String.self, forKey: .identityFile)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(address, forKey: .address)
        try container.encode(port, forKey: .port)
        try container.encode(user, forKey: .user)
        try container.encodeIfPresent(identityFile, forKey: .identityFile)
    }
}
