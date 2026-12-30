using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;

namespace AgentsToolkit.Domain.Config;

public enum TerminalTarget
{
    NewWindow,
    NewTab
}

/// <summary>
///     The app's settings, stored in the settings database (AgentsToolkit.Persistence): the plain
///     values in general_settings, each collection in a table of its own.
/// </summary>
/// <param name="Home">The user's home folder: where agents start until a folder is pinned or used. Not saved.</param>
/// <param name="Terminal">Windows Terminal: a new window or a tab of the last window.</param>
/// <param name="TerminalApp">Linux: the terminal emulator to start agents in; null picks one (see LinuxTerminals).</param>
/// <param name="DefaultAgent">The agent "New agent" starts; the card's agent switch changes it.</param>
/// <param name="PinnedFolder">Where new agents always start; null = the last folder.</param>
/// <param name="LastFolder">The folder a new agent was last started in from the app.</param>
public sealed record AppConfig(
    Language Language,
    string Home,
    TerminalTarget Terminal,
    string? TerminalApp = null,
    AgentKind DefaultAgent = AgentKind.Claude,
    string? PinnedFolder = null,
    string? LastFolder = null)
{
    /// <summary>Where "New agent" starts: the pinned folder, else the last one, else home.</summary>
    public string DefaultFolder => PinnedFolder ?? LastFolder ?? Home;

    /// <summary>The global shortcuts (Windows; table hotkeys).</summary>
    public Hotkeys Hotkeys { get; init; } = Hotkeys.None;

    /// <summary>
    ///     <c>tiles</c>, <c>icons</c> or <c>list</c>, chosen with the button under "+" or switched to once when a limit
    ///     is reached (<c>TileLayout.AutoSwitch</c>); null = by the number of subscriptions.
    /// </summary>
    public TileMode? SubscriptionView { get; init; }

    /// <summary>Each subscription tile's look (hidden, background), set in the settings or the tile's menu (tile_looks).</summary>
    public TileLooks Tiles { get; init; } = TileLooks.None;

    /// <summary>The session history's pinned and hidden project folders (history_folders).</summary>
    public HistoryFolders History { get; init; } = HistoryFolders.None;

    /// <summary>Folders left out of "New agent in" (<see cref="Config.HiddenFolders" />; hidden_folders).</summary>
    public HiddenFolders HiddenFolders { get; init; } = HiddenFolders.None;

    /// <summary>The agents' telemetry left on; all of it is off by default (<see cref="TelemetryChoices" />; telemetry_allowed).</summary>
    public TelemetryChoices Telemetry { get; init; } = TelemetryChoices.None;

    /// <summary>The sessions pinned to the top of Recent, the latest pin first (pinned_sessions).</summary>
    public PinnedSessions PinnedSessions { get; init; } = PinnedSessions.None;

    /// <summary>Per agent, the install the tray runs and the version its updates were frozen at (agent_versions).</summary>
    public AgentVersionPrefs Versions { get; init; } = AgentVersionPrefs.None;

    /// <summary>
    ///     Per agent, named launch configurations (flags, variables), the one "New agent" uses and each subscription's
    ///     own choice (launch_agents, launch_configs, launch_choices).
    /// </summary>
    public LaunchConfigs LaunchConfigs { get; init; } = LaunchConfigs.None;

    /// <summary>
    ///     Where agents start: the default launch method (general_settings.launch_app; none = the system's terminal) and
    ///     each subscription's own (launch_methods).
    /// </summary>
    public LaunchMethods LaunchMethods { get; init; } = LaunchMethods.None;

    /// <summary>What Stop closes besides ending the agent (general_settings.stop_action).</summary>
    public StopAction StopAction { get; init; } = StopAction.CloseTab;

    /// <summary>
    ///     Shared memory is wanted on this computer (general_settings.shared_memory; docs/shared-memory/PLAN.md, decision
    ///     4): the backend runs the store while this is set.
    /// </summary>
    public bool SharedMemory { get; init; }

    /// <summary>
    ///     The shared toolkit is enabled on this computer (general_settings.shared_toolkit; docs/shared-toolkit/PLAN.md,
    ///     U2): the backend keeps the connected subscriptions' folders in step while this is set.
    /// </summary>
    public bool SharedToolkit { get; init; }

    /// <summary>The tokens for the tray's MCP server: what this computer's agents may do with other agents (agent_tokens).</summary>
    public AgentTokens AgentTokens { get; init; } = AgentTokens.None;

    /// <summary>The tokens' texts. Not on the wire: a client asks for one to copy; a config read without them (null) has none.</summary>
    public AgentTokenSecrets AgentTokenSecrets
    {
        get => _agentTokenSecrets;
        init => _agentTokenSecrets = value ?? AgentTokenSecrets.None;
    }

    /// <summary>
    ///     On a server: what its agents may do with other agents there, as the computer that links it said
    ///     (general_settings.agents_open_sessions, agents_send_prompts, agents_run_headless). Unused on that computer,
    ///     whose agents have <see cref="AgentTokens" />, and not on the wire (null reads as nothing allowed).
    /// </summary>
    public AgentSessions AgentSessions
    {
        get => _agentSessions;
        init => _agentSessions = value ?? AgentSessions.None;
    }

    /// <summary>Each subscription's browser profile, opened by the tray (<see cref="BrowserProfiles" />; browser_profiles).</summary>
    public BrowserProfiles Browsers { get; init; } = BrowserProfiles.None;

    /// <summary>
    ///     The servers agents can run on (machines); this computer is not among them, it always exists. Not on the wire:
    ///     <c>machines.list</c> carries the machines, and a config read without them (null) has none.
    /// </summary>
    public StoredMachines Machines
    {
        get => _machines;
        init => _machines = value ?? StoredMachines.None;
    }

    /// <summary>
    ///     The local folders kept in step with a copy on a server (folder_mappings). Not on the wire; a config read without
    ///     them (null) has none.
    /// </summary>
    public FolderMappings FolderMappings
    {
        get => _folderMappings;
        init => _folderMappings = value ?? FolderMappings.None;
    }

    private readonly AgentTokenSecrets _agentTokenSecrets = AgentTokenSecrets.None;
    private readonly AgentSessions _agentSessions = AgentSessions.None;
    private readonly StoredMachines _machines = StoredMachines.None;
    private readonly FolderMappings _folderMappings = FolderMappings.None;

    /// <summary>English, the user's home folder, a new terminal window, Claude, no folder pinned, the launch presets.</summary>
    public static AppConfig Defaults(string userHome)
    {
        return new AppConfig(Language.En, userHome, TerminalTarget.NewWindow) { LaunchConfigs = LaunchPresets.All };
    }
}
