// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsTray.Domain.Accounts.Account
public struct Account: WireModel {
    public let id: String
    public let name: String
    public let isMain: Bool
    public let protectedToken: String?
    public let createdAt: Date
    public let agent: AgentKind
    /// A Claude setup-token subscription (its token left out by the backend): runs on the main folder, never a master.
    public let isToken: Bool
    /// The agent's master on its machine (none marked: the main one is).
    public let isMaster: Bool
    public let machineId: String?

    public init(id: String, name: String, isMain: Bool, protectedToken: String? = nil, createdAt: Date, agent: AgentKind, isToken: Bool = false, isMaster: Bool = false, machineId: String? = nil) {
        self.id = id
        self.name = name
        self.isMain = isMain
        self.protectedToken = protectedToken
        self.createdAt = createdAt
        self.agent = agent
        self.isToken = isToken
        self.isMaster = isMaster
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case name
        case isMain
        case protectedToken
        case createdAt
        case agent
        case isToken
        case isMaster
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        name = try container.decode(String.self, forKey: .name)
        isMain = try container.decode(Bool.self, forKey: .isMain)
        protectedToken = try container.decodeIfPresent(String.self, forKey: .protectedToken)
        createdAt = try container.decode(Date.self, forKey: .createdAt)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        isToken = try container.decodeIfPresent(Bool.self, forKey: .isToken) ?? false
        isMaster = try container.decodeIfPresent(Bool.self, forKey: .isMaster) ?? false
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(name, forKey: .name)
        try container.encode(isMain, forKey: .isMain)
        try container.encodeIfPresent(protectedToken, forKey: .protectedToken)
        try container.encode(createdAt, forKey: .createdAt)
        try container.encode(agent, forKey: .agent)
        try container.encode(isToken, forKey: .isToken)
        try container.encode(isMaster, forKey: .isMaster)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsTray.Domain.Accounts.AccountError
public enum AccountError: String, WireEnum {
    case nameRequired
    case nameTooLong
    case nameTaken
    case tokenInvalid
    case notFound
    case mainImmutable
    case masterNeedsFolder
}

/// AgentsTray.Domain.Accounts.AccountsChange
public struct AccountsChange: WireModel {
    public let value: AccountsState?
    public let error: AccountError?

    public init(value: AccountsState? = nil, error: AccountError? = nil) {
        self.value = value
        self.error = error
    }

    private enum CodingKeys: String, CodingKey {
        case value
        case error
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        value = try container.decodeIfPresent(AccountsState.self, forKey: .value)
        error = try container.decodeIfPresent(AccountError.self, forKey: .error)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(value, forKey: .value)
        try container.encodeIfPresent(error, forKey: .error)
    }
}

/// AgentsTray.Domain.Accounts.AccountsState
public struct AccountsState: WireModel {
    public let accounts: [Account]
    public let defaultAccountId: String
    public let defaultCodexAccountId: String
    public let defaultAntigravityAccountId: String

    public init(accounts: [Account] = [], defaultAccountId: String, defaultCodexAccountId: String, defaultAntigravityAccountId: String) {
        self.accounts = accounts
        self.defaultAccountId = defaultAccountId
        self.defaultCodexAccountId = defaultCodexAccountId
        self.defaultAntigravityAccountId = defaultAntigravityAccountId
    }

    private enum CodingKeys: String, CodingKey {
        case accounts
        case defaultAccountId
        case defaultCodexAccountId
        case defaultAntigravityAccountId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        accounts = try container.decodeIfPresent([Account].self, forKey: .accounts) ?? []
        defaultAccountId = try container.decode(String.self, forKey: .defaultAccountId)
        defaultCodexAccountId = try container.decode(String.self, forKey: .defaultCodexAccountId)
        defaultAntigravityAccountId = try container.decode(String.self, forKey: .defaultAntigravityAccountId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(accounts, forKey: .accounts)
        try container.encode(defaultAccountId, forKey: .defaultAccountId)
        try container.encode(defaultCodexAccountId, forKey: .defaultCodexAccountId)
        try container.encode(defaultAntigravityAccountId, forKey: .defaultAntigravityAccountId)
    }
}

/// AgentsTray.Domain.Accounts.SeedItem
public struct SeedItem: WireModel {
    public let key: String
    public let relativePath: String
    public let isFolder: Bool
    public let skipChild: String?

    public init(key: String, relativePath: String, isFolder: Bool, skipChild: String? = nil) {
        self.key = key
        self.relativePath = relativePath
        self.isFolder = isFolder
        self.skipChild = skipChild
    }

    private enum CodingKeys: String, CodingKey {
        case key
        case relativePath
        case isFolder
        case skipChild
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        key = try container.decode(String.self, forKey: .key)
        relativePath = try container.decode(String.self, forKey: .relativePath)
        isFolder = try container.decode(Bool.self, forKey: .isFolder)
        skipChild = try container.decodeIfPresent(String.self, forKey: .skipChild)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(key, forKey: .key)
        try container.encode(relativePath, forKey: .relativePath)
        try container.encode(isFolder, forKey: .isFolder)
        try container.encodeIfPresent(skipChild, forKey: .skipChild)
    }
}

/// AgentsTray.Domain.Accounts.SyncDirection
public enum SyncDirection: String, WireEnum {
    case fromMaster
    case toMaster
}

/// AgentsTray.Domain.Accounts.SyncChangeKind
public enum SyncChangeKind: String, WireEnum {
    case added
    case replaced
    case removed
}

/// AgentsTray.Domain.Accounts.SyncChange
public struct SyncChange: WireModel {
    public let itemKey: String
    public let path: String
    public let kind: SyncChangeKind

    public init(itemKey: String, path: String, kind: SyncChangeKind) {
        self.itemKey = itemKey
        self.path = path
        self.kind = kind
    }
}

/// AgentsTray.Domain.Accounts.SyncReport
public struct SyncReport: WireModel {
    public let changes: [SyncChange]
    public let backupFolder: String?
    /// Every item of the agent, in its order: what a sync form offers to tick.
    public let items: [SeedItem]

    public init(changes: [SyncChange] = [], backupFolder: String? = nil, items: [SeedItem] = []) {
        self.changes = changes
        self.backupFolder = backupFolder
        self.items = items
    }

    private enum CodingKeys: String, CodingKey {
        case changes
        case backupFolder
        case items
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        changes = try container.decodeIfPresent([SyncChange].self, forKey: .changes) ?? []
        backupFolder = try container.decodeIfPresent(String.self, forKey: .backupFolder)
        items = try container.decodeIfPresent([SeedItem].self, forKey: .items) ?? []
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(changes, forKey: .changes)
        try container.encodeIfPresent(backupFolder, forKey: .backupFolder)
        try container.encode(items, forKey: .items)
    }
}
