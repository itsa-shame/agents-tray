// What a server may have of this computer's (docs/protocol/types.md; docs/server-access/PLAN.md), kept in step with the
// C# Domain types by hand; the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Machines.ServerAccessAnswer: what the user lets a server have for one launch.
public struct ServerAccessAnswer: WireModel {
    public let servers: [String]
    public let guides: Bool
    public let memory: Bool
    public let agentSessions: Bool

    public init(servers: [String] = [], guides: Bool = false, memory: Bool = false, agentSessions: Bool = false) {
        self.servers = servers
        self.guides = guides
        self.memory = memory
        self.agentSessions = agentSessions
    }
}

/// AgentsToolkit.Domain.Machines.OfferedServer: an MCP server a server could have.
public struct OfferedServer: WireModel {
    public let name: String
    /// It holds a key, whose value is never told.
    public let hasSecrets: Bool

    public init(name: String, hasSecrets: Bool) {
        self.name = name
        self.hasSecrets = hasSecrets
    }
}

/// AgentsToolkit.Domain.Machines.ServerAccessOffer: what a server could have; `last` answers its last question.
public struct ServerAccessOffer: WireModel {
    public let machineId: String
    public let servers: [OfferedServer]
    public let guides: Int
    public let memory: Bool
    public let agentSessions: Bool
    public let last: ServerAccessAnswer

    public init(machineId: String, servers: [OfferedServer] = [], guides: Int = 0, memory: Bool = false,
                agentSessions: Bool = false, last: ServerAccessAnswer = ServerAccessAnswer()) {
        self.machineId = machineId
        self.servers = servers
        self.guides = guides
        self.memory = memory
        self.agentSessions = agentSessions
        self.last = last
    }
}
