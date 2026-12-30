// The launch methods' types (docs/protocol/types.md), kept in step with C#'s AgentsToolkit.Domain.Launch.Methods by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Launch.Methods.LaunchAppKind
public enum LaunchAppKind: String, WireEnum {
    case terminal
    case vsCode
    case jetBrains
    case neovim
}

/// AgentsToolkit.Domain.Launch.Methods.LaunchHelperState
public enum LaunchHelperState: String, WireEnum {
    case notNeeded
    case missing
    case outdated
    case installed
}

/// AgentsToolkit.Domain.Launch.Methods.LaunchApp
public struct LaunchApp: WireModel {
    public let id: String
    public let kind: LaunchAppKind
    public let name: String
    public let path: String
    public let icon: String?
    public let version: String?
    public let helper: LaunchHelperState
    /// True while the IDE has not loaded the plugin just installed (a JetBrains IDE, until its next start); else nil.
    public let restartPending: Bool?

    public init(id: String, kind: LaunchAppKind, name: String, path: String, icon: String? = nil,
                version: String? = nil, helper: LaunchHelperState = .notNeeded, restartPending: Bool? = nil) {
        self.id = id
        self.kind = kind
        self.name = name
        self.path = path
        self.icon = icon
        self.version = version
        self.helper = helper
        self.restartPending = restartPending
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case kind
        case name
        case path
        case icon
        case version
        case helper
        case restartPending
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        kind = try container.decode(LaunchAppKind.self, forKey: .kind)
        name = try container.decode(String.self, forKey: .name)
        path = try container.decode(String.self, forKey: .path)
        icon = try container.decodeIfPresent(String.self, forKey: .icon)
        version = try container.decodeIfPresent(String.self, forKey: .version)
        helper = try container.decodeIfPresent(LaunchHelperState.self, forKey: .helper) ?? .notNeeded
        restartPending = try container.decodeIfPresent(Bool.self, forKey: .restartPending)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(kind, forKey: .kind)
        try container.encode(name, forKey: .name)
        try container.encode(path, forKey: .path)
        try container.encodeIfPresent(icon, forKey: .icon)
        try container.encodeIfPresent(version, forKey: .version)
        try container.encode(helper, forKey: .helper)
        try container.encodeIfPresent(restartPending, forKey: .restartPending)
    }
}

/// AgentsToolkit.Domain.Launch.Methods.LaunchAppsSnapshot
public struct LaunchAppsSnapshot: WireModel {
    public let apps: [LaunchApp]
    public let systemId: String

    public init(apps: [LaunchApp], systemId: String) {
        self.apps = apps
        self.systemId = systemId
    }

    private enum CodingKeys: String, CodingKey {
        case apps
        case systemId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        apps = try container.decodeIfPresent([LaunchApp].self, forKey: .apps) ?? []
        systemId = try container.decode(String.self, forKey: .systemId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(apps, forKey: .apps)
        try container.encode(systemId, forKey: .systemId)
    }
}

/// AgentsToolkit.Domain.Launch.Methods.LaunchMethodChoice
public struct LaunchMethodChoice: WireModel {
    public let agent: AgentKind
    public let accountId: String
    public let appId: String

    public init(agent: AgentKind, accountId: String, appId: String) {
        self.agent = agent
        self.accountId = accountId
        self.appId = appId
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case accountId
        case appId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        accountId = try container.decode(String.self, forKey: .accountId)
        appId = try container.decode(String.self, forKey: .appId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(accountId, forKey: .accountId)
        try container.encode(appId, forKey: .appId)
    }
}

/// AgentsToolkit.Protocol.Json.DomainWire.LaunchMethodsWire (AgentsToolkit.Domain.Launch.Methods.LaunchMethods): the default
/// method's code and the subscriptions' own methods, one per subscription, by agent then id.
public struct LaunchMethods: WireModel {
    public let defaultId: String?
    public let subscriptions: [LaunchMethodChoice]

    public static let none = LaunchMethods()

    public init(defaultId: String? = nil, subscriptions: [LaunchMethodChoice] = []) {
        self.defaultId = defaultId
        self.subscriptions = subscriptions
    }

    private enum CodingKeys: String, CodingKey {
        case defaultId
        case subscriptions
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        defaultId = try container.decodeIfPresent(String.self, forKey: .defaultId)
        subscriptions = try container.decodeIfPresent([LaunchMethodChoice].self, forKey: .subscriptions) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(defaultId, forKey: .defaultId)
        try container.encode(subscriptions, forKey: .subscriptions)
    }
}

/// AgentsToolkit.Domain.Launch.Methods.HelperInstallOutcome
public struct HelperInstallOutcome: WireModel {
    public let state: LaunchHelperState
    public let restartNeeded: Bool
    public let error: String?

    public init(state: LaunchHelperState, restartNeeded: Bool, error: String? = nil) {
        self.state = state
        self.restartNeeded = restartNeeded
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case state
        case restartNeeded
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        state = try container.decode(LaunchHelperState.self, forKey: .state)
        restartNeeded = try container.decodeIfPresent(Bool.self, forKey: .restartNeeded) ?? false
        error = try container.decodeIfPresent(String.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(state, forKey: .state)
        try container.encode(restartNeeded, forKey: .restartNeeded)
        try container.encodeIfPresent(error, forKey: .error)
    }
}

/// AgentsToolkit.Domain.Launch.PromptOutcome
public enum PromptOutcome: String, WireEnum {
    case typed
    case folded
    case waiting
    case notTyped
    case notOpened
    case unsupported
    case sent
}

/// AgentsToolkit.Domain.Launch.UntypedPrompt: a prompt that did not get into the input of the session an agent asked for
/// (`launch.promptNotTyped`); the user can copy it.
public struct UntypedPrompt: WireModel {
    public let agent: AgentKind
    public let accountId: String
    public let folder: String
    public let outcome: PromptOutcome
    /// The whole prompt.
    public let prompt: String
    /// The machine of the session; nil = this computer.
    public let machineId: String?

    public init(agent: AgentKind, accountId: String, folder: String, outcome: PromptOutcome, prompt: String,
                machineId: String? = nil)
    {
        self.agent = agent
        self.accountId = accountId
        self.folder = folder
        self.outcome = outcome
        self.prompt = prompt
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case agent
        case accountId
        case folder
        case outcome
        case prompt
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        accountId = try container.decode(String.self, forKey: .accountId)
        folder = try container.decode(String.self, forKey: .folder)
        outcome = try container.decode(PromptOutcome.self, forKey: .outcome)
        prompt = try container.decode(String.self, forKey: .prompt)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(agent, forKey: .agent)
        try container.encode(accountId, forKey: .accountId)
        try container.encode(folder, forKey: .folder)
        try container.encode(outcome, forKey: .outcome)
        try container.encode(prompt, forKey: .prompt)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Launch.Methods.HelperSilence
public struct HelperSilence: WireModel {
    public let appId: String
    public let folder: String
    /// The launch's id (`started`'s `launchId`).
    public let launch: String?

    public init(appId: String, folder: String, launch: String? = nil) {
        self.appId = appId
        self.folder = folder
        self.launch = launch
    }

    private enum CodingKeys: String, CodingKey {
        case appId
        case folder
        case launch
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        appId = try container.decode(String.self, forKey: .appId)
        folder = try container.decode(String.self, forKey: .folder)
        launch = try container.decodeIfPresent(String.self, forKey: .launch)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(appId, forKey: .appId)
        try container.encode(folder, forKey: .folder)
        try container.encodeIfPresent(launch, forKey: .launch)
    }
}
