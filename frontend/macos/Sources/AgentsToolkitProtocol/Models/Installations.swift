// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Installations.AgentFeed
public struct AgentFeed: WireModel {
    public let agent: AgentKind
    public let list: VersionList
    public let fetchedAt: Date

    public init(agent: AgentKind, list: VersionList, fetchedAt: Date) {
        self.agent = agent
        self.list = list
        self.fetchedAt = fetchedAt
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case list
        case fetchedAt
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        list = try container.decode(VersionList.self, forKey: .list)
        fetchedAt = try container.decode(Date.self, forKey: .fetchedAt)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(list, forKey: .list)
        try container.encode(fetchedAt, forKey: .fetchedAt)
    }
}

/// AgentsToolkit.Domain.Installations.AgentInstall
public struct AgentInstall: WireModel {
    public let agent: AgentKind
    public let method: InstallMethod
    public let executable: String
    public let version: String?
    public let keptVersions: [String]
    public let packageId: String?
    public let machineId: String?

    public init(agent: AgentKind, method: InstallMethod, executable: String, version: String? = nil, keptVersions: [String] = [], packageId: String? = nil, machineId: String? = nil) {
        self.agent = agent
        self.method = method
        self.executable = executable
        self.version = version
        self.keptVersions = keptVersions
        self.packageId = packageId
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case method
        case executable
        case version
        case keptVersions
        case packageId
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        method = try container.decode(InstallMethod.self, forKey: .method)
        executable = try container.decode(String.self, forKey: .executable)
        version = try container.decodeIfPresent(String.self, forKey: .version)
        keptVersions = try container.decodeIfPresent([String].self, forKey: .keptVersions) ?? []
        packageId = try container.decodeIfPresent(String.self, forKey: .packageId)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(method, forKey: .method)
        try container.encode(executable, forKey: .executable)
        try container.encodeIfPresent(version, forKey: .version)
        try container.encode(keptVersions, forKey: .keptVersions)
        try container.encodeIfPresent(packageId, forKey: .packageId)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Installations.AgentInstalls
public struct AgentInstalls: WireModel {
    public let agent: AgentKind
    public let installs: [AgentInstall]
    public let onPath: String?
    public let daemonVersion: String?
    public let machineId: String?

    public init(agent: AgentKind, installs: [AgentInstall] = [], onPath: String? = nil, daemonVersion: String? = nil, machineId: String? = nil) {
        self.agent = agent
        self.installs = installs
        self.onPath = onPath
        self.daemonVersion = daemonVersion
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case installs
        case onPath
        case daemonVersion
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        installs = try container.decodeIfPresent([AgentInstall].self, forKey: .installs) ?? []
        onPath = try container.decodeIfPresent(String.self, forKey: .onPath)
        daemonVersion = try container.decodeIfPresent(String.self, forKey: .daemonVersion)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(installs, forKey: .installs)
        try container.encodeIfPresent(onPath, forKey: .onPath)
        try container.encodeIfPresent(daemonVersion, forKey: .daemonVersion)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Installations.FreezeState
public struct FreezeState: WireModel {
    public let isFrozen: Bool
    public let places: [String]

    public init(isFrozen: Bool, places: [String] = []) {
        self.isFrozen = isFrozen
        self.places = places
    }

    private enum CodingKeys: String, CodingKey {
        case isFrozen
        case places
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        isFrozen = try container.decode(Bool.self, forKey: .isFrozen)
        places = try container.decodeIfPresent([String].self, forKey: .places) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(isFrozen, forKey: .isFrozen)
        try container.encode(places, forKey: .places)
    }
}

/// AgentsToolkit.Domain.Installations.InstallMethod
public enum InstallMethod: String, WireEnum {
    case native
    case npm
    case bun
    case legacyLocal
    case homebrew
    case winGet
    case systemPackage
    case standalone
    case script
    case other
}

/// AgentsToolkit.Domain.Installations.SwitchBlock
public enum SwitchBlock: String, WireEnum {
    case homebrewKeepsNewest
    case systemPackage
    case unknownInstall
    case toolMissing
}

/// AgentsToolkit.Domain.Installations.SwitchPlan
public enum SwitchPlan: WireModel {
    case run(Run)
    case replaceAgy(ReplaceAgy)
    case removeFiles(RemoveFiles)
    case unsupported(Unsupported)

    private enum KindKey: String, CodingKey {
        case kind = "kind"
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: KindKey.self)
        let kind = try container.decode(String.self, forKey: .kind)
        switch kind {
        case "run": self = .run(try Run(from: decoder))
        case "replaceAgy": self = .replaceAgy(try ReplaceAgy(from: decoder))
        case "removeFiles": self = .removeFiles(try RemoveFiles(from: decoder))
        case "unsupported": self = .unsupported(try Unsupported(from: decoder))
        default:
            throw DecodingError.dataCorruptedError(
                forKey: .kind, in: container, debugDescription: "SwitchPlan: unknown kind \(kind)")
        }
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: KindKey.self)
        switch self {
        case .run(let value):
            try container.encode("run", forKey: .kind)
            try value.encode(to: encoder)
        case .replaceAgy(let value):
            try container.encode("replaceAgy", forKey: .kind)
            try value.encode(to: encoder)
        case .removeFiles(let value):
            try container.encode("removeFiles", forKey: .kind)
            try value.encode(to: encoder)
        case .unsupported(let value):
            try container.encode("unsupported", forKey: .kind)
            try value.encode(to: encoder)
        }
    }
}

extension SwitchPlan {
    public struct Run: WireModel {
        public let spec: ProcessStartSpec

        public init(spec: ProcessStartSpec) {
            self.spec = spec
        }

        private enum CodingKeys: String, CodingKey {
            case spec
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            spec = try container.decode(ProcessStartSpec.self, forKey: .spec)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(spec, forKey: .spec)
        }
    }

    public struct ReplaceAgy: WireModel {
        public let executable: String

        public init(executable: String) {
            self.executable = executable
        }

        private enum CodingKeys: String, CodingKey {
            case executable
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            executable = try container.decode(String.self, forKey: .executable)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(executable, forKey: .executable)
        }
    }

    public struct RemoveFiles: WireModel {
        public let paths: [String]

        public init(paths: [String] = []) {
            self.paths = paths
        }

        private enum CodingKeys: String, CodingKey {
            case paths
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            paths = try container.decodeIfPresent([String].self, forKey: .paths) ?? []
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(paths, forKey: .paths)
        }
    }

    public struct Unsupported: WireModel {
        public let reason: SwitchBlock
        public let tool: String?

        public init(reason: SwitchBlock, tool: String? = nil) {
            self.reason = reason
            self.tool = tool
        }

        private enum CodingKeys: String, CodingKey {
            case reason
            case tool
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            reason = try container.decode(SwitchBlock.self, forKey: .reason)
            tool = try container.decodeIfPresent(String.self, forKey: .tool)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(reason, forKey: .reason)
            try container.encodeIfPresent(tool, forKey: .tool)
        }
    }
}

/// AgentsToolkit.Domain.Installations.VersionList
public struct VersionList: WireModel {
    public let versions: [String]
    public let latest: String?
    public let stable: String?

    public init(versions: [String] = [], latest: String? = nil, stable: String? = nil) {
        self.versions = versions
        self.latest = latest
        self.stable = stable
    }

    private enum CodingKeys: String, CodingKey {
        case versions
        case latest
        case stable
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        versions = try container.decodeIfPresent([String].self, forKey: .versions) ?? []
        latest = try container.decodeIfPresent(String.self, forKey: .latest)
        stable = try container.decodeIfPresent(String.self, forKey: .stable)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(versions, forKey: .versions)
        try container.encodeIfPresent(latest, forKey: .latest)
        try container.encodeIfPresent(stable, forKey: .stable)
    }
}

/// AgentsToolkit.Domain.Installations.VersionsSnapshot
public struct VersionsSnapshot: WireModel {
    public let installs: [AgentInstalls]
    public let freezes: [AgentKind: FreezeState]

    public init(installs: [AgentInstalls] = [], freezes: [AgentKind: FreezeState] = [:]) {
        self.installs = installs
        self.freezes = freezes
    }

    private enum CodingKeys: String, CodingKey {
        case installs
        case freezes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        installs = try container.decodeIfPresent([AgentInstalls].self, forKey: .installs) ?? []
        freezes = try container.decodeIfPresent([AgentKind: FreezeState].self, forKey: .freezes) ?? [:]
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(installs, forKey: .installs)
        try container.encode(freezes, forKey: .freezes)
    }
}
