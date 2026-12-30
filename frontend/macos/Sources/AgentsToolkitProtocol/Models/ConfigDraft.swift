// The protocol's types (docs/protocol/types.md), kept in step with the C# Domain and Protocol types by hand;
// the comment over each names its C# type.

import Foundation

/// AgentsToolkit.Domain.Config.Draft.DefaultChoice
public struct DefaultChoice: WireModel {
    public let id: String
    public let agent: AgentKind

    public init(id: String, agent: AgentKind) {
        self.id = id
        self.agent = agent
    }

    private enum CodingKeys: String, CodingKey {
        case id
        case agent
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        id = try container.decode(String.self, forKey: .id)
        agent = try container.decode(AgentKind.self, forKey: .agent)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encode(id, forKey: .id)
        try container.encode(agent, forKey: .agent)
    }
}

/// AgentsToolkit.Domain.Config.Draft.FolderPin
public struct FolderPin: WireModel {
    public let folder: String?

    public init(folder: String? = nil) {
        self.folder = folder
    }

    private enum CodingKeys: String, CodingKey {
        case folder
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        folder = try container.decodeIfPresent(String.self, forKey: .folder)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(folder, forKey: .folder)
    }
}

/// AgentsToolkit.Domain.Config.Draft.SettingsDraft
public struct SettingsDraft: WireModel {
    public let language: Language?
    public let `default`: DefaultChoice?
    public let folder: FolderPin?
    public let terminal: TerminalTarget?
    public let hotkeys: Hotkeys?
    public let view: ViewChoice?
    public let tiles: TileLooks?
    public let history: HistoryFolders?
    public let versions: VersionChoices?
    public let launch: LaunchConfigs?
    public let terminalApp: TerminalAppChoice?
    public let methods: LaunchMethods?
    public let stop: StopAction?
    public let agentSessions: AgentSessions?
    public let hidden: [String]?
    public let telemetry: [String]?
    /// The subscriptions' browser profiles, as a whole.
    public let browsers: [SubscriptionBrowser]?

    public init(language: Language? = nil, `default`: DefaultChoice? = nil, folder: FolderPin? = nil, terminal: TerminalTarget? = nil, hotkeys: Hotkeys? = nil, view: ViewChoice? = nil, tiles: TileLooks? = nil, history: HistoryFolders? = nil, versions: VersionChoices? = nil, launch: LaunchConfigs? = nil, terminalApp: TerminalAppChoice? = nil, methods: LaunchMethods? = nil, stop: StopAction? = nil, agentSessions: AgentSessions? = nil, hidden: [String]? = nil, telemetry: [String]? = nil, browsers: [SubscriptionBrowser]? = nil) {
        self.language = language
        self.`default` = `default`
        self.folder = folder
        self.terminal = terminal
        self.hotkeys = hotkeys
        self.view = view
        self.tiles = tiles
        self.history = history
        self.versions = versions
        self.launch = launch
        self.terminalApp = terminalApp
        self.methods = methods
        self.stop = stop
        self.agentSessions = agentSessions
        self.hidden = hidden
        self.telemetry = telemetry
        self.browsers = browsers
    }

    private enum CodingKeys: String, CodingKey {
        case language
        case `default`
        case folder
        case terminal
        case hotkeys
        case view
        case tiles
        case history
        case versions
        case launch
        case terminalApp
        case methods
        case stop
        case agentSessions
        case hidden
        case telemetry
        case browsers
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        language = try container.decodeIfPresent(Language.self, forKey: .language)
        `default` = try container.decodeIfPresent(DefaultChoice.self, forKey: .`default`)
        folder = try container.decodeIfPresent(FolderPin.self, forKey: .folder)
        terminal = try container.decodeIfPresent(TerminalTarget.self, forKey: .terminal)
        hotkeys = try container.decodeIfPresent(Hotkeys.self, forKey: .hotkeys)
        view = try container.decodeIfPresent(ViewChoice.self, forKey: .view)
        tiles = try container.decodeIfPresent(TileLooks.self, forKey: .tiles)
        history = try container.decodeIfPresent(HistoryFolders.self, forKey: .history)
        versions = try container.decodeIfPresent(VersionChoices.self, forKey: .versions)
        launch = try container.decodeIfPresent(LaunchConfigs.self, forKey: .launch)
        terminalApp = try container.decodeIfPresent(TerminalAppChoice.self, forKey: .terminalApp)
        methods = try container.decodeIfPresent(LaunchMethods.self, forKey: .methods)
        stop = try container.decodeIfPresent(StopAction.self, forKey: .stop)
        agentSessions = try container.decodeIfPresent(AgentSessions.self, forKey: .agentSessions)
        hidden = try container.decodeIfPresent([String].self, forKey: .hidden)
        telemetry = try container.decodeIfPresent([String].self, forKey: .telemetry)
        browsers = try container.decodeIfPresent([SubscriptionBrowser].self, forKey: .browsers)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(language, forKey: .language)
        try container.encodeIfPresent(`default`, forKey: .`default`)
        try container.encodeIfPresent(folder, forKey: .folder)
        try container.encodeIfPresent(terminal, forKey: .terminal)
        try container.encodeIfPresent(hotkeys, forKey: .hotkeys)
        try container.encodeIfPresent(view, forKey: .view)
        try container.encodeIfPresent(tiles, forKey: .tiles)
        try container.encodeIfPresent(history, forKey: .history)
        try container.encodeIfPresent(versions, forKey: .versions)
        try container.encodeIfPresent(launch, forKey: .launch)
        try container.encodeIfPresent(terminalApp, forKey: .terminalApp)
        try container.encodeIfPresent(methods, forKey: .methods)
        try container.encodeIfPresent(stop, forKey: .stop)
        try container.encodeIfPresent(agentSessions, forKey: .agentSessions)
        try container.encodeIfPresent(hidden, forKey: .hidden)
        try container.encodeIfPresent(telemetry, forKey: .telemetry)
        try container.encodeIfPresent(browsers, forKey: .browsers)
    }
}

/// AgentsToolkit.Domain.Config.Draft.TerminalAppChoice
public struct TerminalAppChoice: WireModel {
    public let app: String?

    public init(app: String? = nil) {
        self.app = app
    }

    private enum CodingKeys: String, CodingKey {
        case app
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        app = try container.decodeIfPresent(String.self, forKey: .app)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(app, forKey: .app)
    }
}

/// AgentsToolkit.Protocol.Json.DomainWire.VersionChoicesWire
public struct VersionChoices: WireModel {
    public let installs: [AgentKind: String]?
    public let freezes: [AgentKind: Bool]?

    public init(installs: [AgentKind: String]? = nil, freezes: [AgentKind: Bool]? = nil) {
        self.installs = installs
        self.freezes = freezes
    }

    private enum CodingKeys: String, CodingKey {
        case installs
        case freezes
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        installs = try container.decodeIfPresent([AgentKind: String].self, forKey: .installs)
        freezes = try container.decodeIfPresent([AgentKind: Bool].self, forKey: .freezes)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(installs, forKey: .installs)
        try container.encodeIfPresent(freezes, forKey: .freezes)
    }
}

/// AgentsToolkit.Domain.Config.Draft.ViewChoice
public struct ViewChoice: WireModel {
    public let mode: TileMode?

    public init(mode: TileMode? = nil) {
        self.mode = mode
    }

    private enum CodingKeys: String, CodingKey {
        case mode
    }

    public init(from decoder: any Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        mode = try container.decodeIfPresent(TileMode.self, forKey: .mode)
    }

    public func encode(to encoder: any Encoder) throws {
        var container = encoder.container(keyedBy: CodingKeys.self)
        try container.encodeIfPresent(mode, forKey: .mode)
    }
}
