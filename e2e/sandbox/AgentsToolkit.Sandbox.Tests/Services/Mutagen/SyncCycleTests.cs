using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Sandbox.Emulators.Tools;
using AgentsToolkit.Sandbox.Services.Mutagen;
using AgentsToolkit.Sandbox.Services.Mutagen.Models;

namespace AgentsToolkit.Sandbox.Tests.Services.Mutagen;

/// <summary>The Mutagen stand-in's two-way-safe cycle on scratch folders, its list read by the tray's own reader.</summary>
public sealed class SyncCycleTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-sync-" + Guid.NewGuid().ToString("N")[..8]);
    private readonly SyncTree _alpha;
    private readonly SyncTree _beta;
    private IReadOnlyDictionary<string, SyncEntry> _ancestors = new Dictionary<string, SyncEntry>();

    public SyncCycleTests()
    {
        var ignores = new IgnoreRules(["build/", "*.log", "!keep.log", "/out"]);
        _alpha = new SyncTree(Path.Combine(_root, "alpha"), ignores);
        _beta = new SyncTree(Path.Combine(_root, "beta"), ignores);
        Directory.CreateDirectory(_alpha.Root);
        Directory.CreateDirectory(_beta.Root);
    }

    public void Dispose()
    {
        Directory.Delete(_root, true);
    }

    [Fact]
    public void Files_go_both_ways_and_deletions_follow_but_ignored_paths_stay()
    {
        Write(_alpha, "src/a.txt", "a");
        Write(_beta, "docs/b.txt", "b");
        Write(_alpha, "build/out.o", "x");
        Write(_alpha, "run.log", "x");
        Write(_alpha, "keep.log", "k");
        Write(_alpha, "out/x", "x");
        Write(_alpha, "sub/out/y", "y");
        Cycle();
        File.Delete(_beta.PathOf("src/a.txt"));
        var conflicts = Cycle();

        Assert.Empty(conflicts);
        Assert.Equal("b", File.ReadAllText(_alpha.PathOf("docs/b.txt")));
        Assert.False(File.Exists(_alpha.PathOf("src/a.txt")));
        Assert.False(File.Exists(_beta.PathOf("build/out.o")));
        Assert.False(File.Exists(_beta.PathOf("run.log")));
        Assert.True(File.Exists(_beta.PathOf("keep.log")));
        Assert.False(File.Exists(_beta.PathOf("out/x")));
        Assert.True(File.Exists(_beta.PathOf("sub/out/y")));
        Assert.False(Directory.Exists(_beta.PathOf(".git")));
    }

    [Fact]
    public void Both_sides_changing_a_file_is_a_conflict_and_each_keeps_its_own_until_one_is_moved_aside()
    {
        Write(_alpha, "f.txt", "base");
        Cycle();
        Write(_alpha, "f.txt", "local");
        Write(_beta, "f.txt", "server");

        var conflict = Assert.Single(Cycle());
        Assert.Equal("local", File.ReadAllText(_alpha.PathOf("f.txt")));
        Assert.Equal("server", File.ReadAllText(_beta.PathOf("f.txt")));
        Assert.Equal(FolderConflictKind.BothChanged, Listed([conflict]).Kind);

        File.Delete(_beta.PathOf("f.txt"));
        Assert.Empty(Cycle());
        Assert.Equal("local", File.ReadAllText(_beta.PathOf("f.txt")));
    }

    [Fact]
    public void Both_sides_making_a_path_differently_are_conflicts_of_their_shapes()
    {
        Write(_alpha, "new.txt", "one");
        Write(_beta, "new.txt", "two");
        Write(_alpha, "shape", "a file");
        Write(_beta, "shape/inside.txt", "a folder");

        var conflicts = Cycle().OrderBy(conflict => conflict.Root, StringComparer.Ordinal).ToList();

        Assert.Equal(FolderConflictKind.BothCreated, Listed([conflicts[0]]).Kind);
        Assert.Equal(FolderConflictKind.KindsDiffer, Listed([conflicts[1]]).Kind);
    }

    [Fact]
    public void An_edit_wins_over_a_deletion_on_the_other_side()
    {
        Write(_alpha, "f.txt", "base");
        Cycle();
        File.Delete(_alpha.PathOf("f.txt"));
        Write(_beta, "f.txt", "edited");

        Assert.Empty(Cycle());
        Assert.Equal("edited", File.ReadAllText(_alpha.PathOf("f.txt")));
    }

    [Fact]
    public void The_list_reads_as_the_trays_folder_states()
    {
        var first = new SyncSession("at-0123", "sync_1", _alpha.Root, "agents-tray-s1", "/home/agents-toolkit/projects/site-0a1b2c3d")
            { Status = "watching", BetaConnected = true };
        var paused = first with { Name = "at-paused", Paused = true };
        var cut = first with { Name = "at-cut", BetaConnected = false, Status = "connecting-beta", LastError = "unable to connect" };
        var inStep = first with { Name = "at-step", SuccessfulCycles = 3 };

        var states = MutagenJson.Sessions(MutagenListJson.Of([first, paused, cut, inStep])).Select(SessionStates.Of).ToList();

        Assert.Equal([FolderActivity.FirstPass, FolderActivity.Paused, FolderActivity.Paused, FolderActivity.InStep],
            states.Select(state => state.Activity));
    }

    [Fact]
    public void The_ignores_are_read_from_the_configuration_file_the_tray_writes()
    {
        var file = Path.Combine(_root, "ignores.yml");
        File.WriteAllText(file, MutagenCli.Configuration(["build/", "*.log", "!keep \"quoted\".log", "a\\b"]));

        Assert.Equal(["build/", "*.log", "!keep \"quoted\".log", "a\\b"], MutagenEmulator.Ignores(file));
        File.WriteAllText(file, MutagenCli.Configuration([]));
        Assert.Empty(MutagenEmulator.Ignores(file));
    }

    private List<SyncConflict> Cycle()
    {
        var (ancestors, conflicts) = SyncCycle.Run(_alpha, _beta, _ancestors);
        _ancestors = ancestors;
        return conflicts;
    }

    /// <summary>A conflict as the tray reads it from the list.</summary>
    private FolderConflict Listed(IReadOnlyList<SyncConflict> conflicts)
    {
        var session = new SyncSession("at-c", "sync_c", _alpha.Root, "agents-tray-s1", "/p") { Conflicts = conflicts, SuccessfulCycles = 1, BetaConnected = true };
        return SessionStates.Conflict(MutagenJson.Sessions(MutagenListJson.Of([session]))[0].Conflicts[0]);
    }

    private static void Write(SyncTree tree, string path, string text)
    {
        var file = tree.PathOf(path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }
}
