// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Config.AgentVersionPref
public struct AgentVersionPref: WireModel {
    public let install: String?
    public let pinned: String?

    public init(install: String? = nil, pinned: String? = nil) {
        self.install = install
        self.pinned = pinned
    }

    private enum CodingKeys: String, CodingKey {
        case install
        case pinned
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        install = try container.decodeIfPresent(String.self, forKey: .install)
        pinned = try container.decodeIfPresent(String.self, forKey: .pinned)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(install, forKey: .install)
        try container.encodeIfPresent(pinned, forKey: .pinned)
    }
}

/// AgentsToolkit.Domain.Config.AgentVersionPrefs
public typealias AgentVersionPrefs = [AgentKind: AgentVersionPref]

/// AgentsToolkit.Domain.Config.AgentSessions
public struct AgentSessions: WireModel {
    /// Open a session with a prompt typed into its input, which the user sends.
    public let open: Bool
    /// Run an agent without a terminal: the prompt is sent at once.
    public let headless: Bool
    /// Also send the prompt of a session it opens; nothing without `open`.
    public let send: Bool

    public init(open: Bool, headless: Bool, send: Bool = false) {
        self.open = open
        self.headless = headless
        self.send = send
    }

    public var any: Bool { open || headless }

    /// Without a right that says nothing: who may not open a session cannot send its prompt.
    public var normalized: AgentSessions {
        send && !open ? AgentSessions(open: open, headless: headless) : self
    }
}

/// AgentsToolkit.Domain.Config.Tokens.AgentToken: a token for the tray's MCP server (docs/mcp-tokens/PLAN.md); its text
/// stays with the backend.
public struct AgentToken: WireModel {
    public let id: String
    public let name: String
    public let allowed: AgentSessions
    /// The ids of this computer's subscriptions whose settings the tray writes it into.
    public let subscriptions: [String]
    /// Their agents also get the skill that tells when and how to use the server.
    public let skill: Bool

    public init(id: String, name: String, allowed: AgentSessions, subscriptions: [String], skill: Bool = false) {
        self.id = id
        self.name = name
        self.allowed = allowed
        self.subscriptions = subscriptions
        self.skill = skill
    }
}

/// AgentsToolkit.Protocol.Models.AgentTokenText: a token's text for the user to copy (`settings.agentToken`).
public struct AgentTokenText: WireModel {
    public let token: String
    /// The tray's MCP server with the token as JSON; empty while the token allows nothing.
    public let entry: String

    public init(token: String, entry: String) {
        self.token = token
        self.entry = entry
    }
}

/// AgentsToolkit.Domain.Config.AppConfig
public struct AppConfig: WireModel {
    public let language: Language
    public let home: String
    public let terminal: TerminalTarget
    public let terminalApp: String?
    public let defaultAgent: AgentKind
    public let pinnedFolder: String?
    public let lastFolder: String?
    public let hotkeys: Hotkeys
    public let subscriptionView: TileMode?
    public let tiles: TileLooks
    public let history: HistoryFolders
    public let pinnedSessions: PinnedSessions
    public let versions: AgentVersionPrefs
    public let launchConfigs: LaunchConfigs
    public let launchMethods: LaunchMethods
    public let stopAction: StopAction
    /// The tokens for the tray's MCP server: what this computer's agents may do with other agents.
    public let agentTokens: [AgentToken]
    /// Folders left out of "New agent in"; the default folder never is.
    public let hiddenFolders: [String]
    /// The telemetry switches left on, by id; every other one is off at launch.
    public let telemetry: [String]
    /// Each subscription's browser profile; a Claude subscription of this computer with one starts with Claude in Chrome on.
    public let browsers: [SubscriptionBrowser]
    /// Shared memory is wanted on this computer: the backend runs the store while it is set. Changed by
    /// `memory.setEnabled`, not by `settings.apply`.
    public let sharedMemory: Bool
    /// The shared toolkit is enabled on this computer (docs/shared-toolkit/PLAN.md).
    public let sharedToolkit: Bool

    public init(language: Language, home: String, terminal: TerminalTarget, terminalApp: String? = nil, defaultAgent: AgentKind = .claude, pinnedFolder: String? = nil, lastFolder: String? = nil, hotkeys: Hotkeys, subscriptionView: TileMode? = nil, tiles: TileLooks, history: HistoryFolders, pinnedSessions: PinnedSessions, versions: AgentVersionPrefs, launchConfigs: LaunchConfigs, launchMethods: LaunchMethods = .none, stopAction: StopAction = .closeTab, agentTokens: [AgentToken] = [], hiddenFolders: [String] = [], telemetry: [String] = [], browsers: [SubscriptionBrowser] = [], sharedMemory: Bool = false, sharedToolkit: Bool = false) {
        self.language = language
        self.home = home
        self.terminal = terminal
        self.terminalApp = terminalApp
        self.defaultAgent = defaultAgent
        self.pinnedFolder = pinnedFolder
        self.lastFolder = lastFolder
        self.hotkeys = hotkeys
        self.subscriptionView = subscriptionView
        self.tiles = tiles
        self.history = history
        self.pinnedSessions = pinnedSessions
        self.versions = versions
        self.launchConfigs = launchConfigs
        self.launchMethods = launchMethods
        self.stopAction = stopAction
        self.agentTokens = agentTokens
        self.hiddenFolders = hiddenFolders
        self.telemetry = telemetry
        self.browsers = browsers
        self.sharedMemory = sharedMemory
        self.sharedToolkit = sharedToolkit
    }

    private enum CodingKeys: String, CodingKey {
        case language
        case home
        case terminal
        case terminalApp
        case defaultAgent
        case pinnedFolder
        case lastFolder
        case hotkeys
        case subscriptionView
        case tiles
        case history
        case pinnedSessions
        case versions
        case launchConfigs
        case launchMethods
        case stopAction
        case agentTokens
        case hiddenFolders
        case telemetry
        case browsers
        case sharedMemory
        case sharedToolkit
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        language = try container.decode(Language.self, forKey: .language)
        home = try container.decode(String.self, forKey: .home)
        terminal = try container.decode(TerminalTarget.self, forKey: .terminal)
        terminalApp = try container.decodeIfPresent(String.self, forKey: .terminalApp)
        defaultAgent = try container.decode(AgentKind.self, forKey: .defaultAgent)
        pinnedFolder = try container.decodeIfPresent(String.self, forKey: .pinnedFolder)
        lastFolder = try container.decodeIfPresent(String.self, forKey: .lastFolder)
        hotkeys = try container.decode(Hotkeys.self, forKey: .hotkeys)
        subscriptionView = try container.decodeIfPresent(TileMode.self, forKey: .subscriptionView)
        tiles = try container.decode(TileLooks.self, forKey: .tiles)
        history = try container.decode(HistoryFolders.self, forKey: .history)
        pinnedSessions = try container.decode(PinnedSessions.self, forKey: .pinnedSessions)
        versions = try container.decode(AgentVersionPrefs.self, forKey: .versions)
        launchConfigs = try container.decode(LaunchConfigs.self, forKey: .launchConfigs)
        launchMethods = try container.decodeIfPresent(LaunchMethods.self, forKey: .launchMethods) ?? .none
        stopAction = try container.decodeIfPresent(StopAction.self, forKey: .stopAction) ?? .closeTab
        agentTokens = try container.decodeIfPresent([AgentToken].self, forKey: .agentTokens) ?? []
        hiddenFolders = try container.decodeIfPresent([String].self, forKey: .hiddenFolders) ?? []
        telemetry = try container.decodeIfPresent([String].self, forKey: .telemetry) ?? []
        browsers = try container.decodeIfPresent([SubscriptionBrowser].self, forKey: .browsers) ?? []
        sharedMemory = try container.decodeIfPresent(Bool.self, forKey: .sharedMemory) ?? false
        sharedToolkit = try container.decodeIfPresent(Bool.self, forKey: .sharedToolkit) ?? false
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(language, forKey: .language)
        try container.encode(home, forKey: .home)
        try container.encode(terminal, forKey: .terminal)
        try container.encodeIfPresent(terminalApp, forKey: .terminalApp)
        try container.encode(defaultAgent, forKey: .defaultAgent)
        try container.encodeIfPresent(pinnedFolder, forKey: .pinnedFolder)
        try container.encodeIfPresent(lastFolder, forKey: .lastFolder)
        try container.encode(hotkeys, forKey: .hotkeys)
        try container.encodeIfPresent(subscriptionView, forKey: .subscriptionView)
        try container.encode(tiles, forKey: .tiles)
        try container.encode(history, forKey: .history)
        try container.encode(pinnedSessions, forKey: .pinnedSessions)
        try container.encode(versions, forKey: .versions)
        try container.encode(launchConfigs, forKey: .launchConfigs)
        try container.encode(launchMethods, forKey: .launchMethods)
        try container.encode(stopAction, forKey: .stopAction)
        try container.encode(agentTokens, forKey: .agentTokens)
        try container.encode(hiddenFolders, forKey: .hiddenFolders)
        try container.encode(telemetry, forKey: .telemetry)
        try container.encode(browsers, forKey: .browsers)
        try container.encode(sharedMemory, forKey: .sharedMemory)
        try container.encode(sharedToolkit, forKey: .sharedToolkit)
    }
}

/// AgentsToolkit.Protocol.Json.DomainWire.HistoryFoldersWire
public struct HistoryFolders: WireModel {
    public let pinned: [String]?
    public let hidden: [String]?

    public init(pinned: [String]? = nil, hidden: [String]? = nil) {
        self.pinned = pinned
        self.hidden = hidden
    }

    private enum CodingKeys: String, CodingKey {
        case pinned
        case hidden
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        pinned = try container.decodeIfPresent([String].self, forKey: .pinned)
        hidden = try container.decodeIfPresent([String].self, forKey: .hidden)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(pinned, forKey: .pinned)
        try container.encodeIfPresent(hidden, forKey: .hidden)
    }
}

/// AgentsToolkit.Domain.Config.Hotkey
public struct Hotkey: WireModel {
    public let modifiers: HotkeyModifiers
    public let key: String

    public init(modifiers: HotkeyModifiers, key: String) {
        self.modifiers = modifiers
        self.key = key
    }

    private enum CodingKeys: String, CodingKey {
        case modifiers
        case key
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        modifiers = try container.decode(HotkeyModifiers.self, forKey: .modifiers)
        key = try container.decode(String.self, forKey: .key)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(modifiers, forKey: .modifiers)
        try container.encode(key, forKey: .key)
    }
}

/// AgentsToolkit.Domain.Config.HotkeyAction
public enum HotkeyAction: String, WireEnum {
    case toggleCard
    case newAgent
    case history
}

/// AgentsToolkit.Domain.Config.HotkeyModifiers
public struct HotkeyModifiers: WireFlags {
    public let rawValue: Int

    public init(rawValue: Int) {
        self.rawValue = rawValue
    }

    public static let win = HotkeyModifiers(rawValue: 1)
    public static let ctrl = HotkeyModifiers(rawValue: 2)
    public static let alt = HotkeyModifiers(rawValue: 4)
    public static let shift = HotkeyModifiers(rawValue: 8)

    /// The names System.Text.Json writes, each with its value (0: the empty set's name).
    public static let wireNames: [(name: String, value: Int)] = [
        ("none", 0),
        ("win", 1),
        ("ctrl", 2),
        ("alt", 4),
        ("shift", 8),
    ]

    public init(from decoder: any Decoder) throws {
        self.init(rawValue: try WireFlagsCoding.decode(decoder, names: Self.wireNames, type: "HotkeyModifiers"))
    }

    public func encode(to encoder: any Encoder) throws {
        try WireFlagsCoding.encode(rawValue, names: Self.wireNames, to: encoder)
    }
}

/// AgentsToolkit.Domain.Config.Hotkeys
public struct Hotkeys: WireModel {
    public let toggleCard: Hotkey?
    public let newAgent: Hotkey?
    public let history: Hotkey?

    public init(toggleCard: Hotkey? = nil, newAgent: Hotkey? = nil, history: Hotkey? = nil) {
        self.toggleCard = toggleCard
        self.newAgent = newAgent
        self.history = history
    }

    private enum CodingKeys: String, CodingKey {
        case toggleCard
        case newAgent
        case history
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        toggleCard = try container.decodeIfPresent(Hotkey.self, forKey: .toggleCard)
        newAgent = try container.decodeIfPresent(Hotkey.self, forKey: .newAgent)
        history = try container.decodeIfPresent(Hotkey.self, forKey: .history)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(toggleCard, forKey: .toggleCard)
        try container.encodeIfPresent(newAgent, forKey: .newAgent)
        try container.encodeIfPresent(history, forKey: .history)
    }
}

/// AgentsToolkit.Domain.Config.Language
public enum Language: String, WireEnum {
    case en
    case ru
}

/// AgentsToolkit.Domain.Config.PinnedSession
public struct PinnedSession: WireModel {
    public let id: String
    public let agent: AgentKind
    public let accountId: String?
    public let title: String
    public let cwd: String
    public let lastActivity: Date
    /// The machine the session ran on; nil = this computer. With the id it names the pin.
    public let machineId: String?

    public init(id: String, agent: AgentKind, accountId: String? = nil, title: String, cwd: String, lastActivity: Date,
                machineId: String? = nil) {
        self.id = id
        self.agent = agent
        self.accountId = accountId
        self.title = title
        self.cwd = cwd
        self.lastActivity = lastActivity
        self.machineId = machineId
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case agent
        case accountId
        case title
        case cwd
        case lastActivity
        case machineId
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        agent = try container.decode(AgentKind.self, forKey: .agent)
        accountId = try container.decodeIfPresent(String.self, forKey: .accountId)
        title = try container.decode(String.self, forKey: .title)
        cwd = try container.decode(String.self, forKey: .cwd)
        lastActivity = try container.decode(Date.self, forKey: .lastActivity)
        machineId = try container.decodeIfPresent(String.self, forKey: .machineId)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(agent, forKey: .agent)
        try container.encodeIfPresent(accountId, forKey: .accountId)
        try container.encode(title, forKey: .title)
        try container.encode(cwd, forKey: .cwd)
        try container.encode(lastActivity, forKey: .lastActivity)
        try container.encodeIfPresent(machineId, forKey: .machineId)
    }
}

/// AgentsToolkit.Domain.Config.PinnedSessions
public typealias PinnedSessions = [PinnedSession]

/// AgentsToolkit.Domain.Config.TerminalTarget
public enum TerminalTarget: String, WireEnum {
    case newWindow
    case newTab
}

/// AgentsToolkit.Domain.Launch.Methods.StopAction
public enum StopAction: String, WireEnum {
    case closeTab
    case closeWindow
}

/// AgentsToolkit.Domain.Config.TileColor
public enum TileColor: String, WireEnum {
    case none
    case red
    case orange
    case yellow
    case green
    case teal
    case blue
    case purple
    case pink
    case gray
}

/// AgentsToolkit.Domain.Config.TileLook
public struct TileLook: WireModel {
    public let hidden: Bool
    public let color: TileColor

    public init(hidden: Bool = false, color: TileColor = .none) {
        self.hidden = hidden
        self.color = color
    }

    private enum CodingKeys: String, CodingKey {
        case hidden
        case color
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        hidden = try container.decode(Bool.self, forKey: .hidden)
        color = try container.decode(TileColor.self, forKey: .color)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(hidden, forKey: .hidden)
        try container.encode(color, forKey: .color)
    }
}

/// AgentsToolkit.Domain.Config.TileLooks
public typealias TileLooks = [String: TileLook]

/// AgentsToolkit.Domain.Config.TileMode
public enum TileMode: String, WireEnum {
    case row
    case twoRows
    case list
}
