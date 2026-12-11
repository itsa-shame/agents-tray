// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsTray.Domain.Config.Machines.MachineIds
public enum MachineIds {
    /// This computer: always there, never stored. On the wire an absent machine id is this computer too.
    public static let local = "local"

    /// Whether `id` names this computer: `local`, or no id at all.
    public static func isLocal(_ id: String?) -> Bool {
        id == nil || id == local
    }
}

/// AgentsTray.Domain.Config.Machines.Machine
public struct Machine: WireModel {
    public let id: String
    public let name: String
    public let endpoint: SshEndpoint?
    public let knownBuild: String?

    public init(id: String, name: String, endpoint: SshEndpoint? = nil, knownBuild: String? = nil) {
        self.id = id
        self.name = name
        self.endpoint = endpoint
        self.knownBuild = knownBuild
    }

    /// Whether it is this computer (not written: the id says it).
    public var isLocal: Bool { MachineIds.isLocal(id) }

    private enum CodingKeys: String, CodingKey {
        case id
        case name
        case endpoint
        case knownBuild
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        name = try container.decode(String.self, forKey: .name)
        endpoint = try container.decodeIfPresent(SshEndpoint.self, forKey: .endpoint)
        knownBuild = try container.decodeIfPresent(String.self, forKey: .knownBuild)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(name, forKey: .name)
        try container.encodeIfPresent(endpoint, forKey: .endpoint)
        try container.encodeIfPresent(knownBuild, forKey: .knownBuild)
    }
}

/// AgentsTray.Domain.Config.Machines.SshEndpoint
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
