// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Protocol.Models.BackendHello
public struct BackendHello: WireModel {
    public let `protocol`: Int
    public let client: String
    public let build: String?

    public init(`protocol`: Int, client: String, build: String? = nil) {
        self.`protocol` = `protocol`
        self.client = client
        self.build = build
    }

    private enum CodingKeys: String, CodingKey {
        case `protocol`
        case client
        case build
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        `protocol` = try container.decode(Int.self, forKey: .`protocol`)
        client = try container.decode(String.self, forKey: .client)
        build = try container.decodeIfPresent(String.self, forKey: .build)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(`protocol`, forKey: .`protocol`)
        try container.encode(client, forKey: .client)
        try container.encodeIfPresent(build, forKey: .build)
    }
}

/// AgentsToolkit.Protocol.Models.BackendInfo
public struct BackendInfo: WireModel {
    public let dataDir: String
    public let savesChanges: Bool

    public init(dataDir: String, savesChanges: Bool) {
        self.dataDir = dataDir
        self.savesChanges = savesChanges
    }

    private enum CodingKeys: String, CodingKey {
        case dataDir
        case savesChanges
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        dataDir = try container.decode(String.self, forKey: .dataDir)
        savesChanges = try container.decode(Bool.self, forKey: .savesChanges)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(dataDir, forKey: .dataDir)
        try container.encode(savesChanges, forKey: .savesChanges)
    }
}

/// AgentsToolkit.Protocol.Models.BackendWelcome
public struct BackendWelcome: WireModel {
    public let `protocol`: Int
    public let info: BackendInfo
    public let state: PublishedState
    public let build: String?

    public init(`protocol`: Int, info: BackendInfo, state: PublishedState, build: String? = nil) {
        self.`protocol` = `protocol`
        self.info = info
        self.state = state
        self.build = build
    }

    private enum CodingKeys: String, CodingKey {
        case `protocol`
        case info
        case state
        case build
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        `protocol` = try container.decode(Int.self, forKey: .`protocol`)
        info = try container.decode(BackendInfo.self, forKey: .info)
        state = try container.decode(PublishedState.self, forKey: .state)
        build = try container.decodeIfPresent(String.self, forKey: .build)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(`protocol`, forKey: .`protocol`)
        try container.encode(info, forKey: .info)
        try container.encode(state, forKey: .state)
        try container.encodeIfPresent(build, forKey: .build)
    }
}

/// AgentsToolkit.Protocol.Models.PublishedState
public struct PublishedState: WireModel {
    /// This computer's settings.
    public let config: AppConfig
    /// This computer's subscriptions, then every server's the backend has, each with its machine id.
    public let accounts: AccountsState
    /// The own settings of each server whose subscriptions are listed.
    public let servers: [ServerSettings]

    public init(config: AppConfig, accounts: AccountsState, servers: [ServerSettings] = []) {
        self.config = config
        self.accounts = accounts
        self.servers = servers
    }

    private enum CodingKeys: String, CodingKey {
        case config
        case accounts
        case servers
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        config = try container.decode(AppConfig.self, forKey: .config)
        accounts = try container.decode(AccountsState.self, forKey: .accounts)
        servers = try container.decodeIfPresent([ServerSettings].self, forKey: .servers) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(config, forKey: .config)
        try container.encode(accounts, forKey: .accounts)
        try container.encode(servers, forKey: .servers)
    }
}

/// AgentsToolkit.Protocol.Models.ServerSettings
public struct ServerSettings: WireModel {
    public let machineId: String
    /// The server's launch configurations, each with its machine id; their subscriptions by the server's ids.
    public let launchConfigs: LaunchConfigs
    public let versions: AgentVersionPrefs

    public init(machineId: String, launchConfigs: LaunchConfigs = [:], versions: AgentVersionPrefs = [:]) {
        self.machineId = machineId
        self.launchConfigs = launchConfigs
        self.versions = versions
    }

    private enum CodingKeys: String, CodingKey {
        case machineId
        case launchConfigs
        case versions
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        machineId = try container.decode(String.self, forKey: .machineId)
        launchConfigs = try container.decodeIfPresent(LaunchConfigs.self, forKey: .launchConfigs) ?? [:]
        versions = try container.decodeIfPresent(AgentVersionPrefs.self, forKey: .versions) ?? [:]
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(machineId, forKey: .machineId)
        try container.encode(launchConfigs, forKey: .launchConfigs)
        try container.encode(versions, forKey: .versions)
    }
}
