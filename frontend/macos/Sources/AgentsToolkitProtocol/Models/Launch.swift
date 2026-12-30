// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Launch.AgentLaunchConfigs
public struct AgentLaunchConfigs: WireModel {
    public let items: [LaunchConfig]
    public let defaultId: String?
    public let subscriptions: [String: String]
    public let machineId: String?

    public init(items: [LaunchConfig] = [], defaultId: String? = nil, subscriptions: [String: String] = [:], machineId: String? = nil) {
        self.items = items
        self.defaultId = defaultId
        self.subscriptions = subscriptions
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case items
        case defaultId
        case subscriptions
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        items = try container.decodeIfPresent([LaunchConfig].self, forKey: .items) ?? []
        defaultId = try container.decodeIfPresent(String.self, forKey: .defaultId)
        subscriptions = try container.decodeIfPresent([String: String].self, forKey: .subscriptions) ?? [:]
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(items, forKey: .items)
        try container.encodeIfPresent(defaultId, forKey: .defaultId)
        try container.encode(subscriptions, forKey: .subscriptions)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Launch.LaunchCommand: what a server's backend would run in a terminal (`launch.*Command`; the local
/// backend asks it, clients do not), the command or why there is none.
public struct LaunchCommand: WireModel {
    public let spec: ProcessStartSpec?
    public let refusal: LaunchOutcome?

    public init(spec: ProcessStartSpec? = nil, refusal: LaunchOutcome? = nil) {
        self.spec = spec
        self.refusal = refusal
    }

    private enum CodingKeys: String, CodingKey {
        case spec
        case refusal
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        spec = try container.decodeIfPresent(ProcessStartSpec.self, forKey: .spec)
        refusal = try container.decodeIfPresent(LaunchOutcome.self, forKey: .refusal)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(spec, forKey: .spec)
        try container.encodeIfPresent(refusal, forKey: .refusal)
    }
}

/// AgentsToolkit.Domain.Launch.AutomationPermission
public enum AutomationPermission: String, WireEnum {
    case granted
    case denied
    case notDetermined
    case notRunning
    case noAnswer
    case failed
}

/// AgentsToolkit.Domain.Launch.EnvVariable
public struct EnvVariable: WireModel {
    public let name: String
    public let value: String

    public init(name: String, value: String) {
        self.name = name
        self.value = value
    }

    private enum CodingKeys: String, CodingKey {
        case name
        case value
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        name = try container.decode(String.self, forKey: .name)
        value = try container.decode(String.self, forKey: .value)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(name, forKey: .name)
        try container.encode(value, forKey: .value)
    }
}

/// AgentsToolkit.Domain.Launch.LaunchArgument
public struct LaunchArgument: WireModel {
    public let flag: String
    public let value: String?

    public init(flag: String, value: String? = nil) {
        self.flag = flag
        self.value = value
    }

    private enum CodingKeys: String, CodingKey {
        case flag
        case value
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        flag = try container.decode(String.self, forKey: .flag)
        value = try container.decodeIfPresent(String.self, forKey: .value)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(flag, forKey: .flag)
        try container.encodeIfPresent(value, forKey: .value)
    }
}

/// AgentsToolkit.Domain.Launch.LaunchConfig
public struct LaunchConfig: WireModel {
    public let id: String
    public let name: String
    public let arguments: [LaunchArgument]
    public let environment: [EnvVariable]

    public init(id: String, name: String, arguments: [LaunchArgument] = [], environment: [EnvVariable] = []) {
        self.id = id
        self.name = name
        self.arguments = arguments
        self.environment = environment
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case name
        case arguments
        case environment
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        name = try container.decode(String.self, forKey: .name)
        arguments = try container.decodeIfPresent([LaunchArgument].self, forKey: .arguments) ?? []
        environment = try container.decodeIfPresent([EnvVariable].self, forKey: .environment) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(name, forKey: .name)
        try container.encode(arguments, forKey: .arguments)
        try container.encode(environment, forKey: .environment)
    }
}

/// AgentsToolkit.Domain.Launch.LaunchConfigs
public typealias LaunchConfigs = [AgentKind: AgentLaunchConfigs]

/// AgentsToolkit.Domain.Launch.LaunchOutcome
public enum LaunchOutcome: WireModel {
    case started(Started)
    case folderMissing(FolderMissing)
    case cliMissing(CliMissing)
    case agentNotFound(AgentNotFound)
    case appMissing(AppMissing)
    case helperMissing(HelperMissing)
    case failed(Failed)
    case folderNotMapped(FolderNotMapped)
    case accessNotGiven(AccessNotGiven)

    private enum KindKey: String, CodingKey {
        case kind = "kind"
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: KindKey.self)
        let kind = try container.decode(String.self, forKey: .kind)
        switch kind {
        case "started": self = .started(try Started(from: decoder))
        case "folderMissing": self = .folderMissing(try FolderMissing(from: decoder))
        case "cliMissing": self = .cliMissing(try CliMissing(from: decoder))
        case "agentNotFound": self = .agentNotFound(try AgentNotFound(from: decoder))
        case "appMissing": self = .appMissing(try AppMissing(from: decoder))
        case "helperMissing": self = .helperMissing(try HelperMissing(from: decoder))
        case "failed": self = .failed(try Failed(from: decoder))
        case "folderNotMapped": self = .folderNotMapped(try FolderNotMapped(from: decoder))
        case "accessNotGiven": self = .accessNotGiven(try AccessNotGiven(from: decoder))
        default:
            throw DecodingError.dataCorruptedError(
                forKey: .kind, in: container, debugDescription: "LaunchOutcome: unknown kind \(kind)")
        }
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: KindKey.self)
        switch self {
        case .started(let value):
            try container.encode("started", forKey: .kind)
            try value.encode(to: encoder)
        case .folderMissing(let value):
            try container.encode("folderMissing", forKey: .kind)
            try value.encode(to: encoder)
        case .cliMissing(let value):
            try container.encode("cliMissing", forKey: .kind)
            try value.encode(to: encoder)
        case .agentNotFound(let value):
            try container.encode("agentNotFound", forKey: .kind)
            try value.encode(to: encoder)
        case .appMissing(let value):
            try container.encode("appMissing", forKey: .kind)
            try value.encode(to: encoder)
        case .helperMissing(let value):
            try container.encode("helperMissing", forKey: .kind)
            try value.encode(to: encoder)
        case .failed(let value):
            try container.encode("failed", forKey: .kind)
            try value.encode(to: encoder)
        case .folderNotMapped(let value):
            try container.encode("folderNotMapped", forKey: .kind)
            try value.encode(to: encoder)
        case .accessNotGiven(let value):
            try container.encode("accessNotGiven", forKey: .kind)
            try value.encode(to: encoder)
        }
    }
}

extension LaunchOutcome {
    /// The terminal or the IDE took the launch; an agent's launch names itself in `launch.settled`.
    public struct Started: WireModel {
        /// The launch's id in `launch.settled`; nil for the other terminals (a sign-in token, an install).
        public let launchId: String?

        public init(launchId: String? = nil) {
            self.launchId = launchId
        }

        private enum CodingKeys: String, CodingKey {
            case launchId
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            launchId = try container.decodeIfPresent(String.self, forKey: .launchId)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encodeIfPresent(launchId, forKey: .launchId)
        }
    }

    public struct FolderMissing: WireModel {
        public let folder: String

        public init(folder: String) {
            self.folder = folder
        }

        private enum CodingKeys: String, CodingKey {
            case folder
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            folder = try container.decode(String.self, forKey: .folder)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(folder, forKey: .folder)
        }
    }

    public struct CliMissing: WireModel {
        public let path: String

        public init(path: String) {
            self.path = path
        }

        private enum CodingKeys: String, CodingKey {
            case path
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            path = try container.decode(String.self, forKey: .path)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(path, forKey: .path)
        }
    }

    public struct AgentNotFound: WireModel {
        public let agent: AgentKind
        public let command: String

        public init(agent: AgentKind, command: String) {
            self.agent = agent
            self.command = command
        }

        private enum CodingKeys: String, CodingKey {
            case agent
            case command
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            agent = try container.decode(AgentKind.self, forKey: .agent)
            command = try container.decode(String.self, forKey: .command)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(agent, forKey: .agent)
            try container.encode(command, forKey: .command)
        }
    }

    public struct AppMissing: WireModel {
        public let appId: String

        public init(appId: String) {
            self.appId = appId
        }

        private enum CodingKeys: String, CodingKey {
            case appId
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            appId = try container.decode(String.self, forKey: .appId)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(appId, forKey: .appId)
        }
    }

    public struct HelperMissing: WireModel {
        public let appId: String
        public let name: String

        public init(appId: String, name: String) {
            self.appId = appId
            self.name = name
        }

        private enum CodingKeys: String, CodingKey {
            case appId
            case name
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            appId = try container.decode(String.self, forKey: .appId)
            name = try container.decode(String.self, forKey: .name)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(appId, forKey: .appId)
            try container.encode(name, forKey: .name)
        }
    }

    public struct Failed: WireModel {
        public let error: String

        public init(error: String) {
            self.error = error
        }

        private enum CodingKeys: String, CodingKey {
            case error
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            error = try container.decode(String.self, forKey: .error)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(error, forKey: .error)
        }
    }

    /// A launch on a server in a folder that has no copy there yet: nothing was started. The client answers the review
    /// (`folders.map` with answers) and launches again.
    public struct FolderNotMapped: WireModel {
        public let review: FolderReview

        public init(review: FolderReview) {
            self.review = review
        }

        private enum CodingKeys: String, CodingKey {
            case review
        }

        public init(from decoder: any Decoder) throws {
            let container = try decoder.container(keyedBy: CodingKeys.self)
            review = try container.decode(FolderReview.self, forKey: .review)
        }

        public func encode(to encoder: any Encoder) throws {
            var container = encoder.container(keyedBy: CodingKeys.self)
            try container.encode(review, forKey: .review)
        }
    }

    /// A launch on a server without the user's word on what the server may have of this computer's: nothing was started.
    /// The client asks and launches again with the answer (`LaunchRequest.access`).
    public struct AccessNotGiven: WireModel {
        public let offer: ServerAccessOffer

        public init(offer: ServerAccessOffer) {
            self.offer = offer
        }
    }
}

/// AgentsToolkit.Domain.Launch.LaunchRequest
public struct LaunchRequest: WireModel {
    public let folder: String
    public let accountId: String
    public let resumeSessionId: String?
    public let agent: AgentKind
    public let signIn: Bool
    public let configId: String?
    public let machineId: String?
    /// Names the call for launch.cancel while it waits (a server's first copy).
    public let callId: String?
    /// A launch on a server: what the user lets the server have; nil = not asked yet (`accessNotGiven`).
    public let access: ServerAccessAnswer?

    public init(folder: String, accountId: String, resumeSessionId: String? = nil, agent: AgentKind = .claude, signIn: Bool = false, configId: String? = nil, machineId: String? = nil, callId: String? = nil, access: ServerAccessAnswer? = nil) {
        self.folder = folder
        self.accountId = accountId
        self.resumeSessionId = resumeSessionId
        self.agent = agent
        self.signIn = signIn
        self.configId = configId
        self.machineId = machineId
        self.callId = callId
        self.access = access
    }

    /// The same request named by `callId` (the client's mark of a server's call, for launch.cancel).
    public func with(callId: String) -> LaunchRequest {
        LaunchRequest(folder: folder, accountId: accountId, resumeSessionId: resumeSessionId, agent: agent,
                      signIn: signIn, configId: configId, machineId: machineId, callId: callId, access: access)
    }

    /// The same request with the user's answer on what the server may have.
    public func with(access: ServerAccessAnswer) -> LaunchRequest {
        LaunchRequest(folder: folder, accountId: accountId, resumeSessionId: resumeSessionId, agent: agent,
                      signIn: signIn, configId: configId, machineId: machineId, callId: callId, access: access)
    }

    private enum CodingKeys: String, CodingKey {
        case folder
        case accountId
        case resumeSessionId
        case agent
        case signIn
        case configId
        case machineId
        case callId
        case access
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folder = try container.decode(String.self, forKey: .folder)
        accountId = try container.decode(String.self, forKey: .accountId)
        resumeSessionId = try container.decodeIfPresent(String.self, forKey: .resumeSessionId)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        signIn = try container.decode(Bool.self, forKey: .signIn)
        configId = try container.decodeIfPresent(String.self, forKey: .configId)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
        callId = try container.decodeIfPresent(String.self, forKey: .callId)
        access = try container.decodeIfPresent(ServerAccessAnswer.self, forKey: .access)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(folder, forKey: .folder)
        try container.encode(accountId, forKey: .accountId)
        try container.encodeIfPresent(resumeSessionId, forKey: .resumeSessionId)
        try container.encode(agent, forKey: .agent)
        try container.encode(signIn, forKey: .signIn)
        try container.encodeIfPresent(configId, forKey: .configId)
        try container.encodeIfPresent(machineId, forKey: .machineId)
        try container.encodeIfPresent(callId, forKey: .callId)
        try container.encodeIfPresent(access, forKey: .access)
    }
}

/// AgentsToolkit.Domain.Launch.LaunchSettlement
public enum LaunchSettlement: String, WireEnum {
    case opened
    case dropped
    case timedOut
}

/// AgentsToolkit.Domain.Launch.LaunchSettled: a launch answered as started has come out (`launch.settled`).
public struct LaunchSettled: WireModel {
    /// The launch's id, as `started`'s `launchId` gave it.
    public let launch: String
    public let settlement: LaunchSettlement

    public init(launch: String, settlement: LaunchSettlement) {
        self.launch = launch
        self.settlement = settlement
    }

    private enum CodingKeys: String, CodingKey {
        case launch
        case settlement
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        launch = try container.decode(String.self, forKey: .launch)
        settlement = try container.decode(LaunchSettlement.self, forKey: .settlement)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(launch, forKey: .launch)
        try container.encode(settlement, forKey: .settlement)
    }
}

/// AgentsToolkit.Domain.Launch.ScriptFailure
public struct ScriptFailure: WireModel {
    public let permission: AutomationPermission
    public let error: String

    public init(permission: AutomationPermission, error: String) {
        self.permission = permission
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case permission
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        permission = try container.decode(AutomationPermission.self, forKey: .permission)
        error = try container.decode(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(permission, forKey: .permission)
        try container.encode(error, forKey: .error)
    }
}
