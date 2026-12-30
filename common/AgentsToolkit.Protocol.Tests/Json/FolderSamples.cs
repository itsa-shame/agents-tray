using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Protocol.Tests.Json;

/// <summary>The folder mappings' samples (docs/protocol/samples.md, the folders part): every part filled in, neutral data only.</summary>
internal static class FolderSamples
{
    private const string Site = "/home/user/Projects/site";
    private const string SiteCopy = "/home/agents-toolkit/projects/site-0a1b2c3d";
    private const string Main = "refs/heads/main";
    private const string Here = "8fc5375e3409002ab49ac79ce5493ab2c5eaa8d3";
    private const string There = "03ee9c60bb070a3efcc0e9c3cb8b2e2f16edcdf9";

    /// <summary>
    ///     <see cref="Samples.Now" />, its own: Samples' outcomes take <see cref="Review" />, so reading Samples' statics
    ///     from here would let whichever class is touched first see the other's values still unset.
    /// </summary>
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static readonly IReadOnlyList<string> GitRules = ["bin/", "obj/", "*.log", ".env", "node_modules/"];

    /// <summary>
    ///     In step with a conflict and a diverged branch; a first pass under way; paused (the server unreachable); waiting
    ///     for Mutagen's download.
    /// </summary>
    public static IReadOnlyList<FolderState> Folders { get; } =
    [
        new(Samples.Server, Site, SiteCopy, FolderActivity.InStep)
        {
            Conflicts =
            [
                new FolderConflict("src/app.ts", FolderConflictKind.BothChanged,
                    new FolderSide(FolderEntryKind.File) { Digest = "47be03a07b8950c3fc4ca93b481864c3d057feca" },
                    new FolderSide(FolderEntryKind.File) { Digest = "4109cd55648a7c246d28a0bc9e174934726b924d" }),
                new FolderConflict("assets", FolderConflictKind.KindsDiffer, new FolderSide(FolderEntryKind.Directory),
                    new FolderSide(FolderEntryKind.File)
                        { Digest = "3c4cda9c64ed835e37ef73d05b6be16d0d1582a9", Executable = true })
            ],
            Problems =
            [
                new FolderProblem(FolderProblemKind.Diverged, "refs/heads/main moved on both sides")
                    { Ref = Main, Local = Here, Server = There },
                new FolderProblem(FolderProblemKind.Scan, "invalid symbolic link: target is absolute") { Path = "link-abs" }
            ],
            GitIgnores = GitRules,
            Ignores = ["!/.env.example"],
            LineEndings = LineEndingChoice.Crlf,
            Repository = true,
            ExchangedAt = Now,
            SyncedAt = Now.AddMinutes(-3),
            SyncedFrom = FolderSource.Server,
            HistoryMovedAt = Now.AddHours(-2),
            HistoryMovedFrom = FolderSource.Local
        },
        new(Samples.Server, "/home/user/Projects/shop-api", "/home/agents-toolkit/projects/shop-api-9f8e7d6c",
            FolderActivity.FirstPass)
        {
            Progress = new FolderProgress(6000, 925_575_213) { TotalFiles = 30_002, TotalBytes = 1_101_000_000 },
            GitIgnores = GitRules,
            Repository = true
        },
        new(Samples.Server, "/home/user/notes", "/home/agents-toolkit/projects/notes-12345678", FolderActivity.Paused)
        {
            Problems =
            [
                new FolderProblem(FolderProblemKind.Connection,
                    "beta polling error: unable to receive poll response: unable to read message length: unexpected EOF")
            ],
            Ignores = FolderIgnores.Default
        },
        new(Samples.Server, "/home/user/Projects/tools", "/home/agents-toolkit/projects/tools-a1b2c3d4", FolderActivity.Preparing)
        {
            Preparing = FolderPreparation.Download,
            Progress = new FolderProgress(0, 41_000_000) { TotalBytes = 102_386_176 },
            Repository = true
        }
    ];

    public static FoldersChange Change { get; } = new(Folders);

    /// <summary>Mutagen in place with its daemon: a session in step, one receiving on the server, one no mapping owns.</summary>
    public static MutagenInfo Mutagen { get; } = new("0.18.1")
    {
        Installed = true,
        Executable = "/home/user/.local/share/AgentsToolkit/mutagen/0.18.1/mutagen",
        DataFolder = "/home/user/.local/share/AgentsToolkit/mutagen/data",
        DaemonRunning = true,
        Sessions =
        [
            new MutagenSessionInfo("agents-toolkit-site", "sync_GrmJ9cPQ4Tn2xVb7Lk0aWz5uYe3dHf8sRi6oMq1C", "watching")
            {
                MachineId = Samples.Server, LocalFolder = Site, ServerConnected = true, SuccessfulCycles = 42,
                Conflicts = 2, LocalFiles = 1204, LocalBytes = 18_402_117, ServerFiles = 1204, ServerBytes = 18_402_117
            },
            new MutagenSessionInfo("agents-toolkit-shop-api", "sync_Xp2Lw8Qe5Rt1Yu4Io7Pa0Sd3Fg6Hj9Kz2Xc5Vb8N", "staging-beta")
            {
                MachineId = Samples.Server, LocalFolder = "/home/user/Projects/shop-api", ServerConnected = true,
                LocalFiles = 30_002, LocalBytes = 1_101_000_000, ServerFiles = 6000, ServerBytes = 925_575_213
            },
            new MutagenSessionInfo("agents-toolkit-old", "sync_Aa1Bb2Cc3Dd4Ee5Ff6Gg7Hh8Ii9Jj0Kk1Ll2Mm3N", "halted-on-root-deletion")
            {
                Paused = true, SuccessfulCycles = 7, LastError = "root deleted"
            }
        ]
    };

    /// <summary>A repository with git's rules, the paths git ignores now and a CRLF working tree.</summary>
    public static FolderReview Review { get; } = new(Samples.Server, Site, true)
    {
        GitIgnores = GitRules,
        IgnoredNow = [".env", "bin/", "debug.log", "obj/", "src/web/node_modules/"],
        Crlf = new CrlfFacts(4550, false)
    };

    /// <summary>The review, a mapping made, and a switch to LF refused while the tree has uncommitted changes.</summary>
    public static IReadOnlyList<FolderMapOutcome> MapOutcomes { get; } =
    [
        new FolderMapOutcome.Review(Review),
        new FolderMapOutcome.Mapped(Folders[1]),
        new FolderMapOutcome.Refused(FolderRefusal.UncommittedChanges, " M README.md")
    ];

    public static FolderAnswers Answers { get; } = new(["!/.env.example"], LineEndingChoice.Crlf);

    /// <summary>A file conflict kept as this computer's, a diverged branch kept as the server's.</summary>
    public static IReadOnlyList<FolderResolution> Resolutions { get; } =
    [
        new(FolderKeep.Local) { Path = "src/app.ts" },
        new(FolderKeep.Server) { Ref = Main }
    ];

    public static CopySetup Setup { get; } =
        new(true, LineEndingChoice.Crlf) { UserName = "Test User", UserEmail = "user@example.com" };

    /// <summary>A copy's refs with HEAD on main, and one with a rebase open.</summary>
    public static IReadOnlyList<CopyRefs> Refs { get; } =
    [
        new(new Dictionary<string, string>
        {
            [CopyRefs.Head] = CopyRefs.SymbolicPrefix + Main, [Main] = There,
            ["refs/tags/v1"] = "6f810416d9e5fc4fd5e18431146f8b3c5a2056ba"
        }),
        new(new Dictionary<string, string> { [CopyRefs.Head] = Here }) { Busy = "rebase-merge" }
    ];

    /// <summary>A branch moved, a tag deleted, HEAD switched to another branch.</summary>
    public static IReadOnlyList<RefMove> Moves { get; } =
    [
        new(Main) { From = There, To = Here },
        new("refs/tags/v1") { From = "6f810416d9e5fc4fd5e18431146f8b3c5a2056ba" },
        new(CopyRefs.Head) { From = CopyRefs.SymbolicPrefix + Main, To = CopyRefs.SymbolicPrefix + "refs/heads/feature" }
    ];

    public static RefMovesOutcome MovesOutcome { get; } = new([Main, CopyRefs.Head], ["refs/tags/v1"]);
}
