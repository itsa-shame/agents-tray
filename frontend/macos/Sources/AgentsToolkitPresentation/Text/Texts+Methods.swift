import AgentsToolkitProtocol
import Foundation

/// The texts of Settings › Launch › Method, the tiles' launch method and the launch methods' messages (the Windows
/// client's Texts.Methods.cs).
extension Texts {
    public var settingsMethod: String { text("SettingsMethod") }
    public var methodHelp: String { text("MethodHelp") }
    public var methodSystemTag: String { text("MethodSystemTag") }
    public var methodPluginMissing: String { text("MethodPluginMissing") }
    public var methodPluginOutdated: String { text("MethodPluginOutdated") }
    public var methodPluginInstalled: String { text("MethodPluginInstalled") }
    public var installPlugin: String { text("InstallPlugin") }
    public var updatePlugin: String { text("UpdatePlugin") }
    public var installingPlugin: String { text("InstallingPlugin") }
    public var pluginRestartNote: String { text("PluginRestartNote") }
    public var restartNeeded: String { text("RestartNeeded") }
    public var pluginInstallFailed: String { text("PluginInstallFailed") }
    public var methodSaveBlocked: String { text("MethodSaveBlocked") }
    public var methodSubscriptionsHelp: String { text("MethodSubscriptionsHelp") }
    public var stopActionField: String { text("StopActionField") }
    public var stopCloseTab: String { text("StopCloseTab") }
    public var stopCloseWindow: String { text("StopCloseWindow") }
    public var stopActionHelp: String { text("StopActionHelp") }
    public var settingsMcp: String { text("SettingsMcp") }
    public var mcpHelp: String { text("McpHelp") }
    public var searchWordsMcp: String { text("SearchWordsMcp") }
    public var agentSessionsField: String { text("AgentSessionsField") }
    public var agentsOpenSessions: String { text("AgentsOpenSessions") }
    public var agentsRunHeadless: String { text("AgentsRunHeadless") }
    public var agentSessionsHelp: String { text("AgentSessionsHelp") }
    public var methodDefaultChoice: String { text("MethodDefaultChoice") }
    public var methodSearching: String { text("MethodSearching") }
    public var methodScopeField: String { text("MethodScopeField") }
    public var methodScopeAll: String { text("MethodScopeAll") }
    public var methodsField: String { text("MethodsField") }
    public var methodColumnChosen: String { text("MethodColumnChosen") }
    public var columnPlugin: String { text("ColumnPlugin") }
    public var methodPluginNeeded: String { text("MethodPluginNeeded") }
    public var launchMethodMenu: String { text("LaunchMethodMenu") }
    public var editLaunchMethods: String { text("EditLaunchMethods") }
    public var launchMethodTip: String { text("LaunchMethodTip") }
    public var consoleAppName: String { text("ConsoleAppName") }
    public var linuxTerminalAppName: String { text("LinuxTerminalAppName") }
    public var appMissingText: String { text("AppMissingText") }
    public var helperMissingText: String { text("HelperMissingText") }
    public var helperSilentText: String { text("HelperSilentText") }
    public var promptNotTypedTitle: String { text("PromptNotTypedTitle") }
    public var promptNotTypedText: String { text("PromptNotTypedText") }
    public var promptNotOpenedText: String { text("PromptNotOpenedText") }
    public var copyPrompt: String { text("CopyPrompt") }
    public var openMethodSettings: String { text("OpenMethodSettings") }
    public var searchWordsMethod: String { text("SearchWordsMethod") }

    /// An app's name as the settings and menus show it: the system's own, a few of ours worded here.
    public func appName(_ app: LaunchApp) -> String {
        switch app.id {
        case LaunchAppIds.console: consoleAppName
        case LaunchAppIds.linuxTerminal: Texts.format(linuxTerminalAppName, app.name)
        default: app.name
        }
    }

    /// The name of the app with `id` in `apps`, else the code itself.
    public func appName(_ apps: LaunchAppsSnapshot, _ id: String) -> String {
        apps.find(id).map(appName) ?? id
    }

    /// What the IDE's plugin state says next to it on the Method page; "" for a terminal.
    public func helperStateText(_ state: LaunchHelperState) -> String {
        switch state {
        case .missing: methodPluginMissing
        case .outdated: methodPluginOutdated
        case .installed: methodPluginInstalled
        case .notNeeded: ""
        }
    }

    /// "Default (Terminal)": the subscriptions' choice that follows the default.
    public func methodDefault(_ appName: String) -> String {
        Texts.format(methodDefaultChoice, appName)
    }
}
