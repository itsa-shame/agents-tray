using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.WinUI.Common.Shell.Demo;

/// <summary>
///     Made-up servers for <c>--screenshots</c> (docs/remote-agents/ui.md): the demo backend sets no server up, so the
///     run lays these over its answers — a connected "build box" at 203.0.113.10 with two subscriptions, a session in a
///     terminal and a detached one, three folders (in step, conflicts and a diverged branch, a first copy), and an
///     unreachable "lab". Neutral, documentation-only addresses and paths.
/// </summary>
public static class DemoMachines
{
    public const string BuildId = "build-box";
    public const string LabId = "lab";
    public const string Site = @"D:\Projects\site";
    public const string Api = @"D:\Projects\api";
    public const string Docs = @"D:\Projects\docs";
    private const string Projects = "/home/agents-toolkit/projects/";

    public static IReadOnlyList<Machine> Machines(Machine local, string build, DateTimeOffset now)
    {
        return
        [
            local,
            Machine.Server(BuildId, "build box", new SshEndpoint("203.0.113.10", 22, "agents-toolkit",
                @"C:\Users\user\.ssh\id_ed25519"), build) with
            {
                Connection = new MachineConnection(MachineConnectionState.Connected, now.AddMinutes(-42))
            },
            Machine.Server(LabId, "lab", new SshEndpoint("198.51.100.7", 2222, "agents-toolkit", null), build) with
            {
                Connection = new MachineConnection(MachineConnectionState.Unreachable, now.AddMinutes(-3))
                {
                    Problem = ServerProblem.Unreachable,
                    Detail = "ssh: connect to host 198.51.100.7 port 2222: Connection timed out",
                    RetryAt = now.AddSeconds(50)
                }
            }
        ];
    }

    /// <summary>This computer's subscriptions with the servers' after them, stamped.</summary>
    public static AccountsState Accounts(AccountsState local, DateTimeOffset now)
    {
        return local
            .WithServer(BuildId, [Account.Main(now), Account.CodexMain(now)])
            .WithServer(LabId, [Account.Main(now)]);
    }

    /// <summary>The demo's scan with the servers' parts, usage and sessions laid over it.</summary>
    public static SessionsSnapshot Scan(SessionsSnapshot local, DateTimeOffset now)
    {
        var usage = new Dictionary<string, AccountUsage>(local.Usage)
        {
            [SubscriptionKeys.Of(BuildId, AccountsState.MainId)] = AccountUsage.Of(AccountsState.MainId,
                new WindowState(37, now.AddHours(2.5), false), new WindowState(18, now.AddDays(4), false),
                now.AddMinutes(-1)) with { MachineId = BuildId },
            [SubscriptionKeys.Of(LabId, AccountsState.MainId)] = AccountUsage.Of(AccountsState.MainId,
                new WindowState(64, now.AddHours(1), false), new WindowState(51, now.AddDays(2), false),
                now.AddHours(-1)) with { MachineId = LabId }
        };
        return local with
        {
            Sessions = [.. ServerSessions(now), .. local.Sessions],
            Usage = usage,
            Servers =
            [
                new ServerScan(BuildId, now)
                {
                    Installed = [AgentKind.Claude, AgentKind.Codex], SignedIn = [AgentKind.Claude, AgentKind.Codex],
                    MainPlan = "Max 5x"
                },
                new ServerScan(LabId, now.AddHours(-1)) { Installed = [AgentKind.Claude], Stale = true }
            ]
        };
    }

    public static IReadOnlyList<FolderState> Folders(DateTimeOffset now)
    {
        var file = new FolderSide(FolderEntryKind.File) { Digest = "5d41402abc4b2a76b9719d911017c592" };
        return
        [
            new FolderState(BuildId, Api, Projects + "api-5e6f7a8b", FolderActivity.InStep)
            {
                Repository = true,
                Conflicts = [new FolderConflict("README.md", FolderConflictKind.BothChanged, file, file)],
                Problems =
                [
                    new FolderProblem(FolderProblemKind.Diverged, "") { Ref = "refs/heads/main", Local = "4b825dc6", Server = "9a2f61e0" }
                ],
                GitIgnores = ["/node_modules/", "/dist/", "*.log", "!/dist/keep.txt"],
                Ignores = [".env.local"],
                LineEndings = LineEndingChoice.Lf,
                ExchangedAt = now.AddMinutes(-2),
                SyncedAt = now.AddMinutes(-4),
                SyncedFrom = FolderSource.Server,
                HistoryMovedAt = now.AddMinutes(-37),
                HistoryMovedFrom = FolderSource.Local
            },
            new FolderState(BuildId, Docs, Projects + "docs-0c1d2e3f", FolderActivity.FirstPass)
            {
                Progress = new FolderProgress(120, 3_400_000) { TotalFiles = 300, TotalBytes = 12_000_000 }
            },
            new FolderState(BuildId, Site, Projects + "site-1a2b3c4d", FolderActivity.InStep)
            {
                Repository = true,
                GitIgnores = ["/node_modules/", "/.next/", "*.log"],
                ExchangedAt = now.AddMinutes(-1),
                SyncedAt = now.AddHours(-26),
                SyncedFrom = FolderSource.Local
            }
        ];
    }

    /// <summary>Mutagen with the demo folders' sessions and one no mapping owns.</summary>
    public static MutagenInfo Mutagen(string dataFolder)
    {
        var mutagen = Path.Combine(dataFolder, "mutagen");
        return new MutagenInfo("0.18.1")
        {
            Installed = true,
            Executable = Path.Combine(mutagen, "0.18.1", "mutagen.exe"),
            DataFolder = Path.Combine(mutagen, "data"),
            DaemonRunning = true,
            Sessions =
            [
                new MutagenSessionInfo("at-5e6f7a8b0c1d2e3f", "sync_8Kq2mVd1Zx7Lr4Tn9Yb3Hc6Wf0Ps5Ug1Ej", "watching")
                {
                    MachineId = BuildId, LocalFolder = Api, ServerConnected = true, SuccessfulCycles = 128,
                    Conflicts = 1, LocalFiles = 1204, LocalBytes = 18_402_117, ServerFiles = 1204,
                    ServerBytes = 18_402_117
                },
                new MutagenSessionInfo("at-0c1d2e3f4a5b6c7d", "sync_Tz4Wn8Rb2Ky6Vd0Jm3Qx7Lc1Hs5Pf9Ug2Ea", "staging-beta")
                {
                    MachineId = BuildId, LocalFolder = Docs, ServerConnected = true, LocalFiles = 300,
                    LocalBytes = 12_000_000, ServerFiles = 120, ServerBytes = 3_400_000
                },
                new MutagenSessionInfo("at-1a2b3c4d5e6f7a8b", "sync_Lc5Hs9Pf3Ug7Ea1Tz4Wn8Rb2Ky6Vd0Jm3Qx", "watching")
                {
                    MachineId = BuildId, LocalFolder = Site, ServerConnected = true, SuccessfulCycles = 46,
                    LocalFiles = 2310, LocalBytes = 64_800_000, ServerFiles = 2310, ServerBytes = 64_800_000
                },
                new MutagenSessionInfo("at-9e8d7c6b5a4f3e2d", "sync_Vd0Jm3Qx7Lc1Hs5Pf9Ug2EaTz4Wn8Rb2Ky6", "connecting-beta")
                {
                    Paused = true, SuccessfulCycles = 7, LocalFiles = 52, LocalBytes = 410_000
                }
            ]
        };
    }

    /// <summary>What a server could have: two MCP servers with a key among three, and everything else this computer has on.</summary>
    public static ServerAccessOffer Access()
    {
        return new ServerAccessOffer(BuildId,
            [new OfferedServer("docs", false), new OfferedServer("issue-tracker", true), new OfferedServer("search", true)],
            7, true, true, new ServerAccessAnswer(["docs"], true, false, false));
    }

    /// <summary>What the review asks before the first copy of a repository with a CRLF tree.</summary>
    public static FolderReview Review()
    {
        return new FolderReview(BuildId, Site, true)
        {
            GitIgnores = ["/node_modules/", "/.next/", "*.log", "/coverage/", "!/coverage/.keep"],
            IgnoredNow = ["node_modules/", ".next/", "coverage/", "debug.log"],
            Crlf = new CrlfFacts(412, false)
        };
    }

    private static IReadOnlyList<ActiveSession> ServerSessions(DateTimeOffset now)
    {
        return
        [
            new ActiveSession(4242, "11111111-2222-4333-8444-555555555555", "Add the release checklist",
                SessionStatus.Busy, Projects + "site-1a2b3c4d", AccountsState.MainId, 34, 68_000, 200_000,
                "claude-opus", now.AddMinutes(-25), 1)
            {
                MachineId = BuildId, Launch = "0123456789abcdef0123456789abcdef"
            },
            new ActiveSession(4317, "66666666-7777-4888-9999-000000000000", "Fix the flaky upload test",
                SessionStatus.Idle, Projects + "api-5e6f7a8b", AccountsState.CodexMainId, 12, null, null,
                "gpt-5", now.AddHours(-2), 2)
            {
                Agent = AgentKind.Codex, MachineId = BuildId, Launch = "fedcba9876543210fedcba9876543210", Detached = true
            }
        ];
    }
}
