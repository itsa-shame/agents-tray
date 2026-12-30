import AgentsToolkitProtocol
import Foundation

/// A flag's row in the configuration editor.
public struct FlagRow: Sendable, Hashable, Identifiable {
    public let id: UUID
    public var flag: String
    public var value: String
    public var isSelected = false

    public init(flag: String, value: String) {
        id = UUID()
        self.flag = flag
        self.value = value
    }
}

/// A variable's row in the configuration editor.
public struct EnvRow: Sendable, Hashable, Identifiable {
    public let id: UUID
    public var name: String
    public var value: String
    public var isSelected = false

    public init(name: String, value: String) {
        id = UUID()
        self.name = name
        self.value = value
    }
}

/// A configuration's row of the table: a subscription's "Agent default (…)" (key `inherit`), "No configuration" (key
/// `none`), then the configurations; `isDefault`: the scope's choice.
public struct LaunchConfigRow: Sendable, Hashable, Identifiable {
    public let configId: String?
    public let name: String
    public let arguments: String
    public let isDefault: Bool
    public let isSelected: Bool

    public var id: String {
        switch configId {
        case nil: "none"
        case SettingsModel.inheritOption: "inherit"
        case let id?: id
        }
    }
}

/// The Configurations page, laid out like Launch › Method: an agent's launch configurations (+ − ⧉ ✎), whose radio marks
/// the choice of the picked subscription or, for all of them, the agent's default; and the Telemetry page. A configuration is made and edited in its sheet (ConfigurationSheet): its name,
/// flags and variables with the command line they add, their problems and the variables the tray sets itself. Every
/// change is drafted; the sheet's Cancel takes the draft back.
extension SettingsModel {
    public static let otherOption = "\u{1}other"
    public static let emptyOption = "\u{1}empty"
    public static let inheritOption = "\u{1}inherit"

    public var launchAgents: [AgentKind] { foundOrAllAgents }

    public var shownLaunchAgent: AgentKind {
        let agents = foundOrAllAgents
        if let launchAgent, agents.contains(launchAgent) { return launchAgent }
        if let config, agents.contains(config.defaultAgent) { return config.defaultAgent }
        return agents.first ?? .claude
    }

    var shownLaunch: LaunchConfigs { draft.launch ?? config?.launchConfigs ?? [:] }
    public var shownAgentConfigs: AgentLaunchConfigs { shownLaunch.configs(for: shownLaunchAgent) }
    public var selectedConfig: LaunchConfig? { shownAgentConfigs.find(selectedConfigId) }

    /// "All subscriptions" (the agent's default), then the agent's subscriptions of this computer: a server's choose
    /// among the server's own configurations (decision 4).
    public var configScopeOptions: [(value: String, text: String)] {
        [(MethodsPage.allScope, texts.methodScopeAll)]
            + tiles.filter { $0.agent == shownLaunchAgent && $0.isLocal }.map { ($0.id, $0.name) }
    }

    /// The picked subscription while it is one of the shown agent's, else all of them.
    public var shownConfigScope: String {
        configScopeOptions.contains { $0.value == configScope } ? configScope : MethodsPage.allScope
    }

    private var isAllConfigScope: Bool { shownConfigScope == MethodsPage.allScope }

    /// The radio column's header: the agent's default, or a subscription's own choice.
    public var configChoiceColumn: String { isAllConfigScope ? texts.columnDefault : texts.configColumnChosen }

    /// What the radio sets, under the table.
    public var configTableHelp: String { isAllConfigScope ? texts.configurationsHelp : texts.subscriptionsConfigHelp }

    public func chooseConfigScope(_ scope: String) {
        configScope = scope
        updateConfigurations()
    }

    public var configRows: [LaunchConfigRow] {
        let agent = shownLaunchAgent
        let configs = shownAgentConfigs
        let chosen = chosenConfig(configs)
        func row(_ id: String?, _ name: String, _ arguments: String = "") -> LaunchConfigRow {
            LaunchConfigRow(configId: id, name: name, arguments: arguments, isDefault: id == chosen, isSelected: id == selectedConfigId)
        }
        let inherit = isAllConfigScope ? [] : [row(Self.inheritOption, texts.agentDefault(configs.defaultConfig?.name))]
        return inherit + [row(nil, texts.noConfiguration)]
            + configs.items.map { row($0.id, $0.name, LaunchRules.arguments(agent, $0).joined(separator: " ")) }
    }

    /// The row the scope starts with: the agent's default, or the subscription's own choice.
    private func chosenConfig(_ configs: AgentLaunchConfigs) -> String? {
        guard !isAllConfigScope else { return configs.defaultId }
        guard let own = configs.choiceOf(shownConfigScope) else { return Self.inheritOption }
        return own == AgentLaunchConfigs.noneChoice ? nil : own
    }

    public var newConfigOptions: [(value: String, text: String)] {
        let agent = shownLaunchAgent
        return [(Self.emptyOption, texts.emptyConfiguration)] + LaunchData.presets(agent).map {
            ($0.id, "\($0.name)  ·  \(LaunchRules.arguments(agent, $0).joined(separator: " "))")
        }
    }

    public var configPreview: String {
        selectedConfig.map { Texts.format(texts.configPreview, LaunchRules.preview(shownLaunchAgent, $0)) } ?? ""
    }

    public var configProblems: String {
        guard let config = selectedConfig else { return "" }
        return LaunchRules.check(shownLaunchAgent, config, others: shownAgentConfigs.items).map(texts.problemText)
            .joined(separator: "\n")
    }

    public var flagOptions: [(value: String, text: String)] {
        let agent = shownLaunchAgent
        let used = Set(flagRows.map(\.flag))
        return LaunchData.flags(agent).filter { !used.contains($0.flag) }
            .map { ($0.flag, "\($0.flag)  ·  \(texts.flagHelp(agent, $0))") } + [(Self.otherOption, texts.otherFlag)]
    }

    public var envOptions: [(value: String, text: String)] {
        let used = Set(envRows.map { $0.name.uppercased() })
        return LaunchData.environment(shownLaunchAgent).filter { !used.contains($0.uppercased()) }
            .map { ($0, "\($0)  ·  \(texts.envHelp($0))") } + [(Self.otherOption, texts.otherVariable)]
    }

    public var trayVariableRows: [(name: String, value: String, help: String)] {
        let example = (dataFolder as NSString).appendingPathComponent("codex/<subscription>")
        return TrayVariable.of(shownLaunchAgent, codexHomeExample: example).map {
            ($0.name, $0.value, texts.trayVariableHelp($0))
        }
    }

    /// The shown agent's telemetry switches: ticked = off at launch, all ticked until one is unticked.
    public var telemetryRows: [(id: String, label: String, setting: String, isOff: Bool)] {
        let shown = shownTelemetry
        return TelemetrySwitches.of(shownLaunchAgent).map {
            ($0.id, texts.text($0.labelKey), $0.setting, TelemetrySwitches.isOff(shown, $0))
        }
    }

    /// The agent keeps its telemetry choice itself (the Antigravity CLI): a note instead of the table.
    public var telemetryNote: String {
        shownLaunchAgent == .antigravity ? texts.telemetryAntigravityNote : ""
    }

    /// Ticks or unticks one of the agent's telemetry switches in the draft.
    public func toggleTelemetry(_ id: String) {
        guard let item = TelemetrySwitches.find(id) else { return }
        let shown = shownTelemetry
        let changed = TelemetrySwitches.with(shown, item, off: !TelemetrySwitches.isOff(shown, item))
        change { $0.with(telemetry: changed) }
    }

    private var shownTelemetry: [String] { draft.telemetry ?? config?.telemetry ?? [] }

    public func chooseLaunchAgent(_ agent: AgentKind) {
        launchAgent = agent
        selectedConfigId = nil
        updateConfigurations()
    }

    public func selectConfig(_ id: String?) {
        selectedConfigId = id
        updateConfigurations()
    }

    /// A row's radio: the agent's default, or the picked subscription's own choice (its default row clears it).
    public func chooseConfigDefault(_ id: String?) {
        selectedConfigId = id
        let configs = shownAgentConfigs
        if isAllConfigScope {
            changeLaunch(configs.withDefault(id))
        } else {
            let choice = id == Self.inheritOption ? nil : id ?? AgentLaunchConfigs.noneChoice
            changeLaunch(configs.withSubscription(shownConfigScope, choice: choice))
        }
    }

    public func addConfig(from choice: String) {
        let configs = shownAgentConfigs
        let preset = LaunchData.presets(shownLaunchAgent).first { $0.id == choice }
        let name = preset.map { preset in uniqueName(configs, start: 1) { $0 == 1 ? preset.name : "\(preset.name) (\($0))" } }
            ?? uniqueName(configs) { Texts.format(texts.newConfigurationName, $0) }
        let id = AgentLaunchConfigs.newId(preset?.id ?? name, taken: configs.items.map(\.id))
        let config = LaunchConfig(id: id, name: name, arguments: preset?.arguments ?? [], environment: preset?.environment ?? [])
        selectedConfigId = id
        changeLaunch(configs.adding(config))
    }

    public var canEditConfig: Bool { selectedConfig != nil }

    /// "+": a new configuration in its sheet, empty until another start is picked there.
    public func addConfigInSheet() {
        let snapshot = keepConfigs()
        addConfig(from: Self.emptyOption)
        openConfigSheet(snapshot, start: Self.emptyOption)
    }

    /// ✎ and a double click on a row: the configuration in its sheet ("No configuration" has none).
    public func editConfig(_ id: String? = nil) {
        guard let id = id ?? selectedConfigId, shownAgentConfigs.find(id) != nil else { return }
        selectedConfigId = id
        let snapshot = keepConfigs()
        updateConfigurations()
        openConfigSheet(snapshot, start: nil)
    }

    /// What a configuration's sheet takes the page back to on Cancel: the drafted configurations and the selection.
    private func keepConfigs() -> (launch: LaunchConfigs?, selected: String?) {
        closeSheet()
        return (draft.launch, selectedConfigId)
    }

    /// - Parameter start: a new configuration's start (it is drafted already); nil for one that is edited.
    private func openConfigSheet(_ snapshot: (launch: LaunchConfigs?, selected: String?), start: String?) {
        openSheet(ConfigurationSheet(texts: { [unowned self] in texts }, starts: start == nil ? [] : newConfigOptions,
                                     start: start,
                                     startFrom: { [unowned self] choice in
                                         restoreConfigs(snapshot)
                                         addConfig(from: choice)
                                     },
                                     restore: { [unowned self] in restoreConfigs(snapshot) },
                                     name: { [unowned self] in configName }))
    }

    private func restoreConfigs(_ snapshot: (launch: LaunchConfigs?, selected: String?)) {
        selectedConfigId = snapshot.selected
        if draft.launch != snapshot.launch {
            change { $0.with(launch: .some(snapshot.launch)) }
        } else {
            updateConfigurations()
        }
    }

    public func removeConfig() {
        guard let config = selectedConfig else { return }
        selectedConfigId = nil
        changeLaunch(shownAgentConfigs.removing(config.id))
    }

    public func copyConfig() {
        guard let config = selectedConfig else { return }
        let configs = shownAgentConfigs
        let name = uniqueName(configs) { "\(config.name) (\($0))" }
        let copy = LaunchConfig(id: AgentLaunchConfigs.newId(name, taken: configs.items.map(\.id)), name: name,
                                arguments: config.arguments, environment: config.environment)
        selectedConfigId = copy.id
        changeLaunch(configs.adding(copy))
    }

    public func addFlag(_ choice: String) {
        guard selectedConfig != nil else { return }
        let spec = choice == Self.otherOption ? nil : LaunchRules.find(shownLaunchAgent, choice)
        var row = FlagRow(flag: spec?.flag ?? "--", value: "")
        row.isSelected = true
        flagRows = flagRows.map { var other = $0; other.isSelected = false; return other } + [row]
        pushEditors()
    }

    public func removeFlag() {
        flagRows = flagRows.filter { !$0.isSelected }
        pushEditors()
    }

    public func setFlag(_ id: UUID, flag: String? = nil, value: String? = nil) {
        flagRows = flagRows.map { row in
            guard row.id == id else { return row }
            var edited = row
            if let flag { edited.flag = flag }
            if let value { edited.value = value }
            return edited
        }
        pushEditors()
    }

    public func selectFlag(_ id: UUID) {
        flagRows = flagRows.map { var row = $0; row.isSelected = row.id == id; return row }
        envRows = envRows.map { var row = $0; row.isSelected = false; return row }
    }

    public func addVariable(_ choice: String) {
        guard selectedConfig != nil else { return }
        var row = EnvRow(name: choice == Self.otherOption ? "" : choice, value: "")
        row.isSelected = true
        envRows = envRows.map { var other = $0; other.isSelected = false; return other } + [row]
        pushEditors()
    }

    public func removeVariable() {
        envRows = envRows.filter { !$0.isSelected }
        pushEditors()
    }

    public func setVariable(_ id: UUID, name: String? = nil, value: String? = nil) {
        envRows = envRows.map { row in
            guard row.id == id else { return row }
            var edited = row
            if let name { edited.name = name }
            if let value { edited.value = value }
            return edited
        }
        pushEditors()
    }

    public func selectVariable(_ id: UUID) {
        envRows = envRows.map { var row = $0; row.isSelected = row.id == id; return row }
        flagRows = flagRows.map { var row = $0; row.isSelected = false; return row }
    }

    public var canRemoveFlag: Bool { flagRows.contains { $0.isSelected } }
    public var canRemoveVariable: Bool { envRows.contains { $0.isSelected } }

    func pushEditors() {
        guard !fillingEditors, let config = selectedConfig else { return updateConfigurations() }
        let edited = fromEditors(config)
        if edited != config { changeLaunch(shownAgentConfigs.replacing(edited)) } else { updateConfigurations() }
    }

    func updateConfigurations() {
        guard let selected = selectedConfig else {
            editorFor = nil
            flagRows = []
            envRows = []
            return
        }
        if editorFor != selected.id || fromEditors(selected) != selected { rebuildEditors(selected) }
    }

    private func changeLaunch(_ configs: AgentLaunchConfigs) {
        let agent = shownLaunchAgent
        let launch = (draft.launch ?? config?.launchConfigs ?? [:]).with(agent, configs)
        change { $0.with(launch: launch) }
    }

    private func fromEditors(_ config: LaunchConfig) -> LaunchConfig {
        LaunchConfig(id: config.id, name: configName,
                     arguments: flagRows.map { row in
                         let spec = LaunchRules.find(shownLaunchAgent, row.flag)
                         return LaunchArgument(flag: row.flag, value: spec?.kind == .switch || row.value.isEmpty ? nil : row.value)
                     },
                     environment: envRows.map { EnvVariable(name: $0.name, value: $0.value) })
    }

    private func rebuildEditors(_ config: LaunchConfig) {
        fillingEditors = true
        editorFor = config.id
        configName = config.name
        flagRows = config.arguments.map { FlagRow(flag: $0.flag, value: $0.value ?? "") }
        envRows = config.environment.map { EnvRow(name: $0.name, value: $0.value) }
        fillingEditors = false
    }

    private func uniqueName(_ configs: AgentLaunchConfigs, start: Int? = nil, _ name: (Int) -> String) -> String {
        let taken = Set(configs.items.map { $0.name.lowercased() })
        var n = start ?? configs.items.count + 1
        while taken.contains(name(n).lowercased()) { n += 1 }
        return name(n)
    }
}
