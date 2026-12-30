using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Browsers;
using AgentsToolkit.Domain.Config.Draft;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Installations;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Launch.Methods;
using AgentsToolkit.Domain.Launch.Telemetry;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Protocol.Tests.Json;

/// <summary>A value of every model the protocol carries, with every part filled in, neutral data only.</summary>
internal static class Samples
{
    public static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    /// <summary>The server the samples' remote parts belong to.</summary>
    public const string Server = "build-server";

    /// <summary>The server as the settings store it.</summary>
    public static Machine StoredServer { get; } = Machine.Server(Server, "Build server",
        new SshEndpoint("203.0.113.10", SshEndpoint.DefaultPort, "agents-toolkit", "/home/user/.ssh/id_ed25519"),
        "0.10.0+0123456789abcdef");

    /// <summary>This computer, then a server that cannot be reached now (<c>machines.list</c>).</summary>
    public static IReadOnlyList<Machine> Machines { get; } =
    [
        Machine.Local("workstation"),
        StoredServer with
        {
            Connection = new MachineConnection(MachineConnectionState.Unreachable, Now.AddMinutes(-3))
            {
                Problem = ServerProblem.Unreachable,
                Detail = "ssh: connect to host 203.0.113.10 port 22: Connection timed out",
                RetryAt = Now.AddSeconds(30)
            }
        }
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
        Tiles = TileLooks.None.With("work", new TileLook(Color: TileColor.Teal)).With("main", new TileLook(Hidden: true))
            .With(Server + "/main", new TileLook(Color: TileColor.Blue)),
        History = HistoryFolders.None.Pin("/home/user/Projects/site").Hide("/tmp/scratch"),
        HiddenFolders = HiddenFolders.None.Hide("/home/user/Downloads"),
        Telemetry = TelemetryChoices.None.With(TelemetrySwitches.CodexAnalytics, false),
        PinnedSessions = PinnedSessions.None
            .Pin(new PinnedSession("11111111-2222-4333-8444-555555555569", AgentKind.Codex, "codex", "Port the importer",
                "/home/agents-toolkit/projects/importer", Now.AddHours(-1)) { MachineId = Server })
            .Pin(new PinnedSession("11111111-2222-4333-8444-555555555568", AgentKind.Claude, null, "Release notes",
                "/home/user/Projects/docs", Now)),
        Versions = AgentVersionPrefs.None.With(AgentKind.Claude, new AgentVersionPref("/home/user/.local/bin/claude",
            "2.1.330")),
        LaunchConfigs = LaunchPresets.All.With(AgentKind.Claude, AgentLaunchConfigs.None
            .Add(new LaunchConfig("plan", "Plan", [new LaunchArgument("--permission-mode", "plan")],
                [new EnvVariable("MAX_THINKING_TOKENS", "16000")]))
            .WithDefault("plan")
            .WithSubscription("work", "plan")),
        LaunchMethods = LaunchMethods.None.WithDefault("kitty")
            .WithSubscription(AgentKind.Claude, "work", "vscode")
            .WithSubscription(AgentKind.Codex, "codex-team", "rider")
            .WithSubscription(AgentKind.Claude, Server + "/main", "foot"),
        StopAction = StopAction.CloseWindow,
        AgentTokens = new AgentTokens([
            new AgentToken("00000000000000000000000000000001", "Work", new AgentSessions(true, true, true),
                ["work", "codex-team"], true),
            new AgentToken("00000000000000000000000000000002", "Review", new AgentSessions(false, true), [])
        ]),
        Browsers = BrowserProfiles.None.With("work", new BrowserProfile(BrowserKind.Chrome, "Profile 2"))
    };

    /// <summary>The browsers found (<c>browsers.list</c>): Chrome with two profiles, the extension in the second.</summary>
    public static BrowserInventory Browsers { get; } = new(
    [
        new InstalledBrowser(BrowserKind.Chrome,
        [
            new BrowserProfileInfo("Default", "Personal", false),
            new BrowserProfileInfo("Profile 2", "Work", true)
        ])
    ]);

    /// <summary>A new profile made for a subscription (<c>browsers.create</c>).</summary>
    public static NewBrowserProfile NewProfile { get; } =
        new(new BrowserProfile(BrowserKind.Edge, "AgentsToolkit-work"), new LaunchOutcome.Started());

    public static AccountsState Accounts { get; } = new(
    [
        Account.Main(Now), new Account("work", "Work", false, Now), Account.CodexMain(Now),
        new Account("codex-team", "Team", false, Now), Account.Main(Now) with { MachineId = Server },
        Account.CodexMain(Now) with { MachineId = Server }
    ], "work") { DefaultCodexAccountId = Server + "/codex" };

    public static SessionsSnapshot Sessions { get; } = new(
        [
            new ActiveSession(41_001, "11111111-2222-4333-8444-555555555551", "Add dark mode", SessionStatus.Busy,
                "/home/user/Projects/site", "main", 41, 412_000, 1_000_000, "claude-opus-5-5", Now.AddMinutes(-10),
                133_000_000_000),
            new ActiveSession(41_004, "11111111-2222-4333-8444-555555555554", "Port the importer", SessionStatus.Waiting,
                "/home/user/Projects/importer", "codex", null, null, null, null, Now.AddMinutes(-18), null)
                { Agent = AgentKind.Codex, MachineId = Server, Launch = "0123456789abcdef0123456789abcdef", Detached = true },
            new ActiveSession(41_006, "00112233445566778899aabbccddeeff", "Review the cache", SessionStatus.Busy,
                "/home/user/Projects/site", "codex", null, null, null, null, Now.AddMinutes(-2), null)
                { Agent = AgentKind.Codex, Headless = true }
        ],
        "one agent could not be read",
        new Dictionary<string, AccountUsage>
        {
            ["main"] = new("main", AccountUsage.Pair(null, new WindowState(34, Now.AddHours(2), false),
                new WindowState(61, null, true)), Now.AddMinutes(-1), "Max 5x"),
            [Server + "/codex"] = new AccountUsage("codex", AccountUsage.Pair(null,
                new WindowState(12, Now.AddHours(4), false), new WindowState(30, Now.AddDays(5), false)),
                Now.AddMinutes(-4), "Plus") { MachineId = Server }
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
        Now)
    {
        Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = [AgentKind.Claude],
        Plans = new Dictionary<string, string> { ["work"] = "Max" },
        Servers =
        [
            new ServerScan(Server, Now.AddSeconds(-5))
                {
                    Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = [AgentKind.Codex], MainPlan = "Pro",
                    Plans = new Dictionary<string, string> { ["team"] = "" }, Stale = true
                }
        ]
    };

    /// <summary>A sync with the master that replaced a rule, added a skill and removed the MCP servers.</summary>
    public static SyncReport Sync { get; } = new(
    [
        new SyncChange("claude-rules", "rules/sql.md", SyncChangeKind.Replaced),
        new SyncChange("claude-skills", "skills/review/SKILL.md", SyncChangeKind.Added),
        new SyncChange("claude-mcp", ".claude.json › mcpServers", SyncChangeKind.Removed)
    ], "/home/user/.local/share/AgentsToolkit/sync-backups/20261215-120000-claude-work");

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
        new LaunchOutcome.AgentNotFound(AgentKind.Codex, "codex"),
        new LaunchOutcome.AppMissing("wezterm"), new LaunchOutcome.HelperMissing("rider", "Rider 2026.3"),
        new LaunchOutcome.Failed("wt.exe not found"), new LaunchOutcome.FolderNotMapped(FolderSamples.Review),
        new LaunchOutcome.AccessNotGiven(ServerAccessSamples.Offer)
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

    public static UntypedPrompt Untyped { get; } = new(AgentKind.Codex, "codex", "/home/user/Projects/site",
        PromptOutcome.NotTyped, "Fix the\nlogin page") { MachineId = Server };

    public static LaunchSettled Settled { get; } = new("0123456789abcdef0123456789abcdef", LaunchSettlement.Opened);

    public static IReadOnlyList<SessionStopOutcome> StopOutcomes { get; } =
        [new SessionStopOutcome.NotRunning(), new SessionStopOutcome.Stopped(2, 3), new SessionStopOutcome.Failed("denied")];

    public static IReadOnlyList<SessionFocusOutcome> FocusOutcomes { get; } =
    [
        new SessionFocusOutcome(true, 2_753_736), SessionFocusOutcome.NotHandled,
        SessionFocusOutcome.NotHandled with { LocalPid = 52_010 }
    ];

    public static SettingsDraft Draft { get; } = new(
        Language.En, new DefaultChoice("work", AgentKind.Claude), new FolderPin(null), TerminalTarget.NewWindow,
        Hotkeys.None, new ViewChoice(TileMode.TwoRows),
        TileLooks.None.With("work", new TileLook(true)).With(Server + "/main", new TileLook(Color: TileColor.Green)),
        HistoryFolders.None.Pin("/x"), VersionChoices.None.WithInstall(AgentKind.Claude, "/c").WithFreeze(AgentKind.Codex, true),
        LaunchConfigs.None, TerminalAppChoice.From("alacritty"),
        LaunchMethods.None.WithDefault("vscode").WithSubscription(AgentKind.Claude, "work", "foot"),
        StopAction.CloseWindow, HiddenFolders.None.Hide("/tmp"),
        TelemetryChoices.None.With(TelemetrySwitches.ClaudeErrorReports, false),
        AgentTokens: new AgentTokens([
            new AgentToken("00000000000000000000000000000003", "Second opinion", new AgentSessions(true, false),
                ["main"], true)
        ]));

    /// <summary>A server's host key offered for confirmation, and one that could not be read.</summary>
    public static IReadOnlyList<HostKeyOffer> HostKeys { get; } =
    [
        new("203.0.113.10", 22, false) { KeyType = "ssh-ed25519", Fingerprint = "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc" },
        new("203.0.113.11", 2222, false)
        {
            Failure = new SetupFailure(SetupFailureReason.Unreachable, "ssh: connect to host 203.0.113.11 port 2222: Connection refused")
        }
    ];

    /// <summary>The user's public keys: one with its private key beside it, one an agent holds.</summary>
    public static IReadOnlyList<PublicKeyFile> PublicKeys { get; } =
    [
        new("/home/user/.ssh/id_ed25519.pub", "ssh-ed25519", "SHA256:/DOAfOBSserLRdHechm4uAN+e4kxyOV8/6OD+UxRuwc")
            { Comment = "user@workstation", IdentityFile = "/home/user/.ssh/id_ed25519" },
        new("/home/user/.ssh/agent.pub", "ssh-ed25519", "SHA256:0123456789abcdefghijklmnopqrstuvwxyzABCDE")
    ];

    /// <summary>The setup logins: a password, a key file with the sudo password, the user's SSH configuration.</summary>
    public static IReadOnlyList<SetupLogin> Logins { get; } =
    [
        new("203.0.113.10", 22, "admin", SetupAuth.Password) { Password = "correct horse battery staple" },
        new("203.0.113.10", 22, "admin", SetupAuth.KeyFile)
            { IdentityFile = "/home/user/.ssh/id_ed25519", Password = "correct horse battery staple" },
        new("203.0.113.10", 22, "root", SetupAuth.SshConfig)
    ];

    /// <summary>A probe that opened a session on a server this install set up before, and one sudo refused.</summary>
    public static IReadOnlyList<MachineProbe> Probes { get; } =
    [
        new()
        {
            Session = "0123456789abcdef0123456789abcdef", OsId = "debian", OsVersion = "12",
            OsName = "Debian GNU/Linux 12 (bookworm)", Cpu = "x86_64", Architecture = ServerArchitecture.X64,
            RootAccess = RootAccess.SudoPassword, FreeMegabytes = 20480, Glibc = "2.36", Systemd = true,
            MissingPackages = ["tmux", "bubblewrap"],
            Existing = new ExistingInstall(ExistingInstallKind.Older)
                { Build = "0.9.0+0123456789abcdef", UserCreated = true, PackagesAdded = ["tmux", "git", "libevent-core-2.1-7"] }
        },
        new()
        {
            Failure = new SetupFailure(SetupFailureReason.NotAllowed, "admin is not in the sudoers file.") { Step = SetupStep.Probe },
            OsId = "ubuntu", OsVersion = "24.04", OsName = "Ubuntu 24.04.3 LTS", Cpu = "aarch64",
            Architecture = ServerArchitecture.Arm64, FreeMegabytes = 51200, Glibc = "2.39"
        }
    ];

    public static SetupRequest Request { get; } =
        new("Build server", "/home/user/.ssh/id_ed25519.pub", [AgentKind.Claude, AgentKind.Codex, AgentKind.Antigravity]);

    public static CleanData Clean { get; } = new(false, true, true);

    /// <summary>A setup that ended well, a clean that kept a package, a run that failed.</summary>
    public static IReadOnlyList<MachineRunOutcome> RunOutcomes { get; } =
    [
        new() { Machine = StoredServer },
        new() { KeptPackages = ["libssl3"] },
        MachineRunOutcome.Failed(new SetupFailure(SetupFailureReason.StepFailed, "E: Unable to locate package tmux")
            { Step = SetupStep.Packages })
    ];

    /// <summary>A step under way with its output, an agent's step done, a step that failed.</summary>
    public static IReadOnlyList<MachineProgress> Progress { get; } =
    [
        new("add-1", SetupStep.Packages, StepState.Running) { Output = "Setting up tmux (3.3a-3) ..." },
        new("add-1", SetupStep.Agent, StepState.Done) { Agent = AgentKind.Codex },
        new("add-1", SetupStep.Linger, StepState.Unavailable),
        new("add-1", SetupStep.Verify, StepState.Failed)
        {
            Failure = new SetupFailure(SetupFailureReason.BuildMismatch, "The server part is build 0.9.0+0123456789abcdef.")
                { Step = SetupStep.Verify }
        }
    ];

    public static MachinesChange Change { get; } = new(Machines);

    /// <summary>The published state with a server's subscriptions and own settings (<c>state.changed</c>, the welcome).</summary>
    public static PublishedState Published { get; } = PublishedState.Of(Config, Accounts,
    [
        new ServerSettings(Server,
            LaunchConfigs.None.With(AgentKind.Codex, AgentLaunchConfigs.None
                .Add(new LaunchConfig("fast", "Fast", [new LaunchArgument("--model", "gpt-5-mini")], []))
                .WithSubscription("codex", "fast") with { MachineId = Server }),
            AgentVersionPrefs.None.With(AgentKind.Codex, new AgentVersionPref(null, "0.172.0")))
    ]);

    /// <summary>What a server's terminal would run (<c>launch.*Command</c>): a command, and a refusal.</summary>
    /// <summary>A server's CLI, by the path that survives an update.</summary>
    public const string ServerCli = "/home/agents-toolkit/.local/lib/agents-toolkit/current/agents-toolkit-cli";

    public static IReadOnlyList<LaunchCommand> Commands { get; } =
    [
        LaunchCommand.Of(new ProcessStartSpec(ServerCli,
            ["run", "--agent", "codex", "--sign-in", "--device-auth"],
            new Dictionary<string, string?> { ["PATH"] = "/home/agents-toolkit/.local/bin:/usr/local/bin:/usr/bin:/bin" },
            "/home/agents-toolkit")),
        LaunchCommand.Refused(new LaunchOutcome.CliMissing(ServerCli))
    ];
}
