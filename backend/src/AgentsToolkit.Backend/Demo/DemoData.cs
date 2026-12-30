using AgentsToolkit.MachineHost.Sessions;
using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Config.Tokens;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Demo;

/// <summary>
///     Made-up sessions, subscriptions and limits for screenshots (<c>--screenshots</c>): neutral names
///     and paths, nothing read from the machine, nothing saved.
/// </summary>
public sealed class DemoData(HostOs os, DateTimeOffset now) : ISessionSource
{
    public string Home => os switch
    {
        HostOs.Windows => @"C:\Users\user",
        HostOs.MacOS => "/Users/user",
        _ => "/home/user"
    };

    /// <summary>This computer's name in <c>machines.list</c>, in place of the real host name.</summary>
    public const string MachineName = "workstation";

    public SessionsSnapshot Scan(SessionsQuery query)
    {
        var detailed = query.Detailed;
        ActiveSession[] sessions =
        [
            Session(41_001, "11111111-2222-4333-8444-555555555551", "Add dark mode to the settings page",
                SessionStatus.Busy, "site", "main", 41, 412_000, 10),
            Session(41_004, "11111111-2222-4333-8444-555555555554", "Port the importer to async streams",
                    SessionStatus.Idle, "importer", "codex", 23, 59_000, 18,
                    258_400, "gpt-5.5-codex") with
                {
                    Agent = AgentKind.Codex
                },
            Session(41_002, "11111111-2222-4333-8444-555555555552", "Fix the flaky checkout tests", SessionStatus.Idle,
                "shop-api", "work", 86, 172_000, 35, 200_000),
            Session(41_005, "11111111-2222-4333-8444-555555555555", "Sketch the onboarding screens",
                    SessionStatus.Waiting, "mobile", "antigravity", 9, 94_000, 52,
                    1_048_576, "Gemini 4 Argon") with
                {
                    Agent = AgentKind.Antigravity
                }
        ];
        var usage = new Dictionary<string, AccountUsage>
        {
            ["main"] = AccountUsage.Of("main", new WindowState(34, now.AddHours(2).AddMinutes(14), false),
                new WindowState(61, now.AddDays(3).AddHours(4), false), now.AddMinutes(-1)),
            ["work"] = AccountUsage.Of("work", new WindowState(82, now.AddMinutes(47), false),
                new WindowState(96, now.AddDays(1).AddHours(6), false), now.AddMinutes(-12)),
            ["codex"] = new("codex",
                AccountUsage.Pair(null, new WindowState(41, now.AddHours(3).AddMinutes(5), false),
                    new WindowState(22, now.AddDays(5), false)),
                now.AddMinutes(-4), "Plus"),
            ["antigravity"] = new("antigravity",
            [
                new UsageWindow(LimitWindow.FiveHour, "Gemini",
                    new WindowState(12, now.AddHours(1).AddMinutes(32), false)),
                new UsageWindow(LimitWindow.Weekly, "Gemini", new WindowState(30, now.AddDays(4).AddHours(2), false)),
                new UsageWindow(LimitWindow.FiveHour, "Claude & GPT", new WindowState(64, now.AddHours(4), false)),
                new UsageWindow(LimitWindow.Weekly, "Claude & GPT",
                    new WindowState(48, now.AddDays(4).AddHours(2), false))
            ], now.AddMinutes(-2), "Pro")
        };
        RecentSession[] recent =
        [
            new("11111111-2222-4333-8444-555555555561", "Migrate the build to .NET 10", Folder("shop-api"),
                now.AddHours(-2)),
            new("11111111-2222-4333-8444-555555555562", "Review the onboarding flow", Folder("site"), now.AddDays(-1))
                { Agent = AgentKind.Codex },
            new("11111111-2222-4333-8444-555555555563", "Profile the image resizer", Folder("tools"), now.AddDays(-3))
        ];
        return new SessionsSnapshot(sessions, null, usage, "Max 5x",
            detailed ? recent : [], detailed ? RecentFolders(int.MaxValue) : [], detailed, now)
        {
            Installed = AgentKinds.All,
            SignedIn = AgentKinds.All
        };
    }

    public IReadOnlyList<RecentSession> History(IReadOnlyCollection<string> excludeIds, int max)
    {
        RecentSession[] sessions =
        [
            Finished("61", "Migrate the build to .NET 10", "shop-api", 2, AgentKind.Claude,
                "Move every project to net10.0 and fix the warnings"),
            Finished("62", "Review the onboarding flow", "site", 26, AgentKind.Codex,
                "Walk through sign-up and list what is confusing"),
            Finished("63", "Profile the image resizer", "tools", 74, AgentKind.Claude,
                "Why does resizing a 4K photo take two seconds?"),
            Finished("64", "Flaky checkout test on CI", "shop-api", 98, AgentKind.Codex,
                "The checkout e2e test fails one run in five"),
            Finished("65", "Hero section copy", "site", 120, AgentKind.Antigravity,
                "Three shorter variants of the hero text"),
            Finished("66", "Retry policy for the payment client", "shop-api", 150, AgentKind.Claude,
                "Add exponential backoff with jitter"),
            Finished("67", "Dark mode colour tokens", "site", 200, AgentKind.Claude,
                "Pick text and surface colours for dark mode"),
            Finished("68", "Release notes for 2.3", "docs", 260, AgentKind.Claude,
                "Summarise the merged pull requests since 2.2"),
            Finished("69", "Batch resize CLI flags", "tools", 330, AgentKind.Codex, "Add --width and --keep-aspect")
        ];
        return sessions.Where(session => !excludeIds.Contains(session.SessionId)).Take(max).ToList();
    }

    public IReadOnlyList<string> RecentFolders(int max)
    {
        return new[] { Folder("site"), Folder("shop-api"), Folder("docs") }.Take(max).ToList();
    }

    public void Housekeeping()
    {
        // Made-up data keeps no records.
    }

    public string Folder(string name)
    {
        return os == HostOs.Windows ? $@"D:\Projects\{name}" : $"{Home}/Projects/{name}";
    }

    /// <summary>
    ///     The made-up user's settings and subscriptions, kept in memory; the data folder is the made-up user's too
    ///     (shown, never written).
    /// </summary>
    public AppState State(Language language)
    {
        return new AppState(
            AppPaths.For(os, Home, os == HostOs.Windows ? $@"{Home}\AppData\Local" : null, null),
            AppConfig.Defaults(Home) with
            {
                Language = language,
                PinnedFolder = Folder("site"),
                LastFolder = Folder("shop-api"),
                Hotkeys = Hotkeys.None
                    .With(HotkeyAction.ToggleCard, new Hotkey(HotkeyModifiers.Win | HotkeyModifiers.Alt, "A"))
                    .With(HotkeyAction.NewAgent, new Hotkey(HotkeyModifiers.Win | HotkeyModifiers.Alt, "N")),
                Tiles = TileLooks.None.With("work", new TileLook(Color: TileColor.Teal)),
                LaunchConfigs = LaunchPresets.All.With(AgentKind.Claude, AgentLaunchConfigs.None
                    .Add(new LaunchConfig("plan", "Plan",
                        [
                            new LaunchArgument("--permission-mode", "plan"), new LaunchArgument("--model", "opus"),
                            new LaunchArgument("--verbose", null)
                        ],
                        [new EnvVariable("MAX_THINKING_TOKENS", "16000")]))
                    .Add(new LaunchConfig("review", "Review",
                    [
                        new LaunchArgument("--append-system-prompt", "Review only, change nothing"),
                        new LaunchArgument("--effort", "high")
                    ], []))
                    .WithDefault("plan")
                    .WithSubscription("work", "review")),
                AgentTokens = new AgentTokens([
                    new AgentToken("00000000000000000000000000000001", "Lead", new AgentSessions(true, true, true), ["main"],
                        true),
                    new AgentToken("00000000000000000000000000000002", "Second opinion", new AgentSessions(false, true),
                        ["work", "codex"])
                ]),
                History = HistoryFolders.None.Pin(Folder("site")),
                PinnedSessions = PinnedSessions.None.Pin(new PinnedSession("11111111-2222-4333-8444-555555555568",
                    AgentKind.Claude, null,
                    "Release notes for 2.3", Folder("docs"), now.AddHours(-260)))
            },
            new AccountsState(
            [
                Account.Main(now), new Account("work", "Work", false, now), Account.CodexMain(now),
                Account.AntigravityMain(now)
            ], AccountsState.MainId),
            new UnsavedSettingsStore());
    }

    private RecentSession Finished(string suffix, string title, string folder, int hoursAgo, AgentKind agent,
        string prompt)
    {
        return new RecentSession($"11111111-2222-4333-8444-5555555555{suffix}", title, Folder(folder),
                now.AddHours(-hoursAgo))
            { Agent = agent, PromptText = prompt };
    }

    private ActiveSession Session(int pid, string id, string title, SessionStatus status, string folder, string account,
        int percent, long used, int startedMinutesAgo, long window = 1_000_000, string model = "claude-opus-5-5")
    {
        return new ActiveSession(pid, id, title, status, Folder(folder), account, percent, used, window, model,
            now.AddMinutes(-startedMinutesAgo), null);
    }
}