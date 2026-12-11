using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Config.Draft;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Installations;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Launch.Methods;
using AgentsTray.Domain.Processes;
using AgentsTray.Domain.Sessions;

namespace AgentsTray.Protocol.Tests.Json;

/// <summary>A value of every model the protocol carries, with every part filled in, neutral data only.</summary>
internal static class Samples
{
    public static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    /// <summary>The server the samples' remote parts belong to.</summary>
    public const string Server = "build-server";

    /// <summary>This computer, then a server (<c>machines.list</c>).</summary>
    public static IReadOnlyList<Machine> Machines { get; } =
    [
        Machine.Local("workstation"),
        Machine.Server(Server, "Build server",
            new SshEndpoint("203.0.113.10", SshEndpoint.DefaultPort, "agents-tray", "/home/user/.ssh/id_ed25519"),
            "0.10.0+0123456789abcdef")
    ];

    public static AppConfig Config { get; } = AppConfig.Defaults("/home/user") with
    {
        Language = Language.Ru,
        TerminalApp = "kitty",
        DefaultAgent = AgentKind.Codex,
        PinnedFolder = "/home/user/Projects/site",
        LastFolder = "/home/user/Projects/shop-api",
        SubscriptionView = TileMode.TwoRows,
        Hotkeys = Hotkeys.None.With(HotkeyAction.ToggleCard, new Hotkey(HotkeyModifiers.Win | HotkeyModifiers.Alt, "A")),
        Tiles = TileLooks.None.With("work", new TileLook(Color: TileColor.Teal)).With("main", new TileLook(Hidden: true)),
        History = HistoryFolders.None.Pin("/home/user/Projects/site").Hide("/tmp/scratch"),
        PinnedSessions = PinnedSessions.None.Pin(new PinnedSession("11111111-2222-4333-8444-555555555568",
            AgentKind.Claude, null, "Release notes", "/home/user/Projects/docs", Now)),
        Versions = AgentVersionPrefs.None.With(AgentKind.Claude, new AgentVersionPref("/home/user/.local/bin/claude",
            "2.1.330")),
        LaunchConfigs = LaunchPresets.All.With(AgentKind.Claude, AgentLaunchConfigs.None
            .Add(new LaunchConfig("plan", "Plan", [new LaunchArgument("--permission-mode", "plan")],
                [new EnvVariable("MAX_THINKING_TOKENS", "16000")]))
            .WithDefault("plan")
            .WithSubscription("work", "plan")),
        LaunchMethods = LaunchMethods.None.WithDefault("kitty")
            .WithSubscription(AgentKind.Claude, "work", "vscode")
            .WithSubscription(AgentKind.Codex, "codex-team", "rider"),
        StopAction = StopAction.CloseWindow
    };

    public static AccountsState Accounts { get; } = new(
    [
        Account.Main(Now), new Account("work", "Work", false, null, Now), Account.CodexMain(Now),
        new Account("codex-team", "Team", false, null, Now), Account.Main(Now) with { MachineId = Server }
    ], "work");

    public static SessionsSnapshot Sessions { get; } = new(
        [
            new ActiveSession(41_001, "11111111-2222-4333-8444-555555555551", "Add dark mode", SessionStatus.Busy,
                "/home/user/Projects/site", "main", 41, 412_000, 1_000_000, "claude-opus-5-5", Now.AddMinutes(-10),
                133_000_000_000),
            new ActiveSession(41_004, "11111111-2222-4333-8444-555555555554", "Port the importer", SessionStatus.Waiting,
                "/home/user/Projects/importer", "codex", null, null, null, null, Now.AddMinutes(-18), null)
                { Agent = AgentKind.Codex, MachineId = Server }
        ],
        "one agent could not be read",
        new Dictionary<string, AccountUsage>
        {
            ["main"] = new("main", AccountUsage.Pair(null, new WindowState(34, Now.AddHours(2), false),
                new WindowState(61, null, true)), Now.AddMinutes(-1), "Max 5x")
        },
        "Max 5x",
        [
            new RecentSession("11111111-2222-4333-8444-555555555561", "Migrate the build", "/home/user/Projects/api",
                Now.AddHours(-2))
            {
                Agent = AgentKind.Codex, AccountId = "codex-team", PromptText = "net10", Model = "gpt", MachineId = Server
            }
        ],
        ["/home/user/Projects/site"],
        true,
        Now) { Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = [AgentKind.Claude] };

    public static AgentInstall Install { get; } =
        new(AgentKind.Claude, InstallMethod.Native, "/home/user/.local/bin/claude", "2.1.332")
            { KeptVersions = ["2.1.332", "2.1.331"], PackageId = "claude-code", MachineId = Server };

    public static VersionsSnapshot Versions { get; } = new(
        [
            new AgentInstalls(AgentKind.Claude, [Install], Install.Executable)
                { DaemonVersion = "1.0.0", MachineId = Server }
        ],
        new Dictionary<AgentKind, FreezeState> { [AgentKind.Claude] = new(true, ["/home/user/.claude/settings.json"]) });

    public static AgentFeed Feed { get; } =
        new(AgentKind.Claude, new VersionList(["2.1.332", "2.1.331"], "2.1.332", "2.1.326"), Now);

    public static IReadOnlyList<SwitchPlan> Plans { get; } =
    [
        new SwitchPlan.Run(new ProcessStartSpec("/usr/bin/npm", ["install", "-g", "x@1"],
            new Dictionary<string, string?> { ["NPM_CONFIG_PREFIX"] = "/home/user/.npm", ["REMOVED"] = null },
            "/home/user")),
        new SwitchPlan.ReplaceAgy("/home/user/.local/bin/agy"),
        new SwitchPlan.RemoveFiles(["/home/user/.local/bin/claude"]),
        new SwitchPlan.Unsupported(SwitchBlock.ToolMissing, "npm")
    ];

    public static IReadOnlyList<LaunchOutcome> Outcomes { get; } =
    [
        new LaunchOutcome.Started("0123456789abcdef0123456789abcdef"), new LaunchOutcome.FolderMissing("/gone"), new LaunchOutcome.CliMissing("/cli"),
        new LaunchOutcome.AgentNotFound(AgentKind.Codex, "codex"), new LaunchOutcome.ClaudeNotFound(),
        new LaunchOutcome.AppMissing("wezterm"), new LaunchOutcome.HelperMissing("rider", "Rider 2026.3"),
        new LaunchOutcome.Failed("wt.exe not found")
    ];

    public static LaunchAppsSnapshot Apps { get; } = new(
    [
        new LaunchApp(LaunchAppIds.LinuxTerminal, LaunchAppKind.Terminal, "kitty", "/usr/bin/kitty", "kitty"),
        new LaunchApp("foot", LaunchAppKind.Terminal, "foot", "/usr/bin/foot"),
        new LaunchApp(LaunchAppIds.VsCode, LaunchAppKind.VsCode, "Visual Studio Code", "/usr/bin/code", "vscode",
            "1.106.0", LaunchHelperState.Installed),
        new LaunchApp("rider", LaunchAppKind.JetBrains, "Rider 2026.3", "/home/user/.local/share/JetBrains/Toolbox/apps/rider/bin/rider",
            "/home/user/.local/share/JetBrains/Toolbox/apps/rider/bin/rider.svg", "2026.3", LaunchHelperState.Missing)
    ], LaunchAppIds.LinuxTerminal);

    public static HelperInstallOutcome HelperInstall { get; } =
        new(LaunchHelperState.Installed, true, null);

    public static HelperSilence Silence { get; } = new("rider", "/home/user/Projects/site", "0123456789abcdef0123456789abcdef");

    public static LaunchSettled Settled { get; } = new("0123456789abcdef0123456789abcdef", LaunchSettlement.Opened);

    public static IReadOnlyList<SessionStopOutcome> StopOutcomes { get; } =
        [new SessionStopOutcome.NotRunning(), new SessionStopOutcome.Stopped(2, 3), new SessionStopOutcome.Failed("denied")];

    public static IReadOnlyList<SessionFocusOutcome> FocusOutcomes { get; } =
        [new SessionFocusOutcome(true, 2_753_736), SessionFocusOutcome.NotHandled];

    public static SettingsDraft Draft { get; } = new(
        Language.En, new DefaultChoice("work", AgentKind.Claude), new FolderPin(null), TerminalTarget.NewWindow,
        Hotkeys.None, new ViewChoice(TileMode.TwoRows), TileLooks.None.With("work", new TileLook(true)),
        HistoryFolders.None.Pin("/x"), VersionChoices.None.WithInstall(AgentKind.Claude, "/c").WithFreeze(AgentKind.Codex, true),
        LaunchConfigs.None, TerminalAppChoice.From("alacritty"),
        LaunchMethods.None.WithDefault("vscode").WithSubscription(AgentKind.Claude, "work", "foot"),
        StopAction.CloseWindow);
}
