namespace AgentsToolkit.Protocol;

/// <summary>
///     The machine protocol's constants: what a backend asks of a machine it reaches (a server's part, through
///     <c>ssh … relay</c>). JSON-RPC 2.0, one message per line, named parameters, the client protocol's JSON
///     (<see cref="Json.ProtocolJson" />). No call names a machine: the other end is one, and its values carry no machine
///     id. A backend says <see cref="Hello" /> first; a machine whose <see cref="Version" /> differs is not asked anything
///     else.
/// </summary>
public static class MachineProtocol
{
    /// <summary>Changes when a method, a parameter or a type of this protocol changes.</summary>
    public const int Version = 1;

    public const string Hello = "machine.hello";

    /// <summary>Notification, to every backend that said hello: the machine's published state, after it changed.</summary>
    public const string StateChanged = "machine.state.changed";

    /// <summary>Notification, to every backend that said hello: a prompt that did not get into its session's input.</summary>
    public const string PromptNotTyped = "machine.launches.promptNotTyped";

    public const string ScansScan = "machine.scans.scan";
    public const string ScansHistory = "machine.scans.history";

    public const string SessionsStop = "machine.sessions.stop";

    public const string SubscriptionsRename = "machine.subscriptions.rename";
    public const string SubscriptionsRemove = "machine.subscriptions.remove";
    public const string SubscriptionsDeleteFolder = "machine.subscriptions.deleteFolder";
    public const string SubscriptionsSeedChoices = "machine.subscriptions.seedChoices";
    public const string SubscriptionsAddWithFolder = "machine.subscriptions.addWithFolder";
    public const string SubscriptionsSetMaster = "machine.subscriptions.setMaster";
    public const string SubscriptionsSetSharedMemory = "machine.subscriptions.setSharedMemory";
    public const string SubscriptionsSetSharedToolkit = "machine.subscriptions.setSharedToolkit";
    public const string SubscriptionsSyncPreview = "machine.subscriptions.syncPreview";
    public const string SubscriptionsSync = "machine.subscriptions.sync";

    public const string InstallationsSnapshot = "machine.installations.snapshot";
    public const string InstallationsScan = "machine.installations.scan";
    public const string InstallationsCachedFeed = "machine.installations.cachedFeed";
    public const string InstallationsFeed = "machine.installations.feed";
    public const string InstallationsInstallMethods = "machine.installations.installMethods";
    public const string InstallationsPlanInstall = "machine.installations.planInstall";
    public const string InstallationsPlanSwitch = "machine.installations.planSwitch";
    public const string InstallationsPlanUninstall = "machine.installations.planUninstall";
    public const string InstallationsSetFreeze = "machine.installations.setFreeze";

    public const string SettingsSetSubscriptionConfig = "machine.settings.setSubscriptionConfig";
    public const string SettingsSetVersionPref = "machine.settings.setVersionPref";

    public const string SettingsSetAgentSessions = "machine.settings.setAgentSessions";

    // What agents may do with other agents on the machine (docs/open-session/PLAN.md, step 8).
    public const string LaunchesOpenSession = "machine.launches.openSession";
    public const string LaunchesPrompt = "machine.launches.prompt";
    public const string LaunchesRunHeadless = "machine.launches.runHeadless";
    public const string LaunchesHeadlessRun = "machine.launches.headlessRun";
    public const string LaunchesStopHeadless = "machine.launches.stopHeadless";

    public const string CommandsSignIn = "machine.commands.signIn";
    public const string CommandsInstall = "machine.commands.install";
    public const string CommandsSwitch = "machine.commands.switch";
    public const string CommandsUninstall = "machine.commands.uninstall";

    public const string CopiesPrepare = "machine.copies.prepare";
    public const string CopiesRefs = "machine.copies.refs";
    public const string CopiesMoveRefs = "machine.copies.moveRefs";
    public const string CopiesSetAside = "machine.copies.setAside";
    public const string CopiesRemove = "machine.copies.remove";

    public const string MemoryState = "machine.memory.state";
    public const string MemoryInstall = "machine.memory.install";
    public const string MemoryConnect = "machine.memory.connect";
    public const string MemorySetRoutes = "machine.memory.setRoutes";
    public const string MemoryDisconnect = "machine.memory.disconnect";

    // The machine's folders in the shared toolkit of the computer that links it (docs/shared-toolkit/PLAN.md, K5).
    public const string ToolkitFolders = "machine.toolkit.folders";
    public const string ToolkitRead = "machine.toolkit.read";
    public const string ToolkitApply = "machine.toolkit.apply";
    public const string ToolkitCheck = "machine.toolkit.check";
    public const string ToolkitClaim = "machine.toolkit.claim";
    public const string ToolkitOwner = "machine.toolkit.owner";
    public const string ToolkitSetEnabled = "machine.toolkit.setEnabled";
}
