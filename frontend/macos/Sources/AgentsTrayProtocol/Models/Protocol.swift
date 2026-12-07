// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsTray.Protocol.Models.BackendHello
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

/// AgentsTray.Protocol.Models.BackendInfo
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

/// AgentsTray.Protocol.Models.BackendWelcome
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

/// AgentsTray.Protocol.Models.PublishedState
public struct PublishedState: WireModel {
    public let config: AppConfig
    public let accounts: AccountsState

    public init(config: AppConfig, accounts: AccountsState) {
        self.config = config
        self.accounts = accounts
    }

    private enum CodingKeys: String, CodingKey {
        case config
        case accounts
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        config = try container.decode(AppConfig.self, forKey: .config)
        accounts = try container.decode(AccountsState.self, forKey: .accounts)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(config, forKey: .config)
        try container.encode(accounts, forKey: .accounts)
    }
}
