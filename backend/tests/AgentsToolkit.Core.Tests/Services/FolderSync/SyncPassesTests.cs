using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

public sealed class SyncPassesTests
{
    private static readonly MutagenStaging Receiving = new("src/app.cs", 1, 3, 120);

    [Fact]
    public void A_new_mapping_s_first_pass_comes_from_this_computer()
    {
        var passes = new SyncPasses();

        Assert.Null(passes.Observe(Session(0, "scanning", 10, 10, 0, 0), false));
        Assert.Null(passes.Observe(Session(0, "staging-beta", 10, 10, 0, 0, beta: Receiving), false));

        Assert.Equal(FolderSource.Local, passes.Observe(Session(1, "watching", 10, 10, 10, 10), false));
    }

    [Fact]
    public void A_new_mapping_s_first_pass_counts_when_it_ended_before_the_first_look()
    {
        var passes = new SyncPasses(true);

        Assert.Equal(FolderSource.Local, passes.Observe(Session(1, "watching", 10, 10, 10, 10), false));
        Assert.Null(passes.Observe(Session(2, "watching", 10, 10, 10, 10), false));
    }

    [Fact]
    public void A_session_found_in_step_is_the_baseline_and_no_pass()
    {
        var passes = new SyncPasses();

        Assert.Null(passes.Observe(Session(7, "watching", 10, 10, 10, 10), false));
        Assert.Null(passes.Observe(Session(7, "watching", 10, 10, 10, 10), false));
    }

    [Fact]
    public void Files_staged_here_make_the_server_the_source()
    {
        var passes = InStep(7);

        Assert.Null(passes.Observe(Session(7, "staging-alpha", 10, 10, 11, 14), true));

        Assert.Equal(FolderSource.Server, passes.Observe(Session(8, "watching", 11, 14, 11, 14), false));
    }

    [Fact]
    public void A_pass_whose_staging_was_never_seen_is_this_computer_s_when_something_changed()
    {
        var passes = InStep(7);

        Assert.Equal(FolderSource.Local, passes.Observe(Session(8, "watching", 10, 12, 10, 12), false));
    }

    [Fact]
    public void Files_staged_on_both_sides_make_both_the_source()
    {
        var passes = InStep(7);

        Assert.Null(passes.Observe(Session(7, "staging-beta", 11, 14, 10, 10, beta: Receiving), false));
        Assert.Null(passes.Observe(Session(7, "staging-alpha", 11, 14, 11, 12), true));

        Assert.Equal(FolderSource.Both, passes.Observe(Session(8, "watching", 12, 16, 12, 16), false));
    }

    [Fact]
    public void A_cycle_that_moved_nothing_is_no_pass()
    {
        var passes = InStep(7);

        Assert.Null(passes.Observe(Session(9, "watching", 10, 10, 10, 10), false));
    }

    [Fact]
    public void A_pass_is_told_once_and_the_next_one_starts_clean()
    {
        var passes = InStep(7);
        passes.Observe(Session(7, "staging-alpha", 10, 10, 11, 14), true);
        passes.Observe(Session(8, "watching", 11, 14, 11, 14), false);

        Assert.Null(passes.Observe(Session(8, "watching", 11, 14, 11, 14), false));
        Assert.Equal(FolderSource.Local, passes.Observe(Session(9, "watching", 11, 15, 11, 15), false));
    }

    [Fact]
    public void A_paused_or_busy_session_ends_no_pass()
    {
        var passes = InStep(7);

        Assert.Null(passes.Observe(Session(8, "watching", 10, 12, 10, 12) with { Paused = true }, false));
        Assert.Null(passes.Observe(Session(8, "reconciling", 10, 12, 10, 12), false));
        Assert.Equal(FolderSource.Local, passes.Observe(Session(8, "watching", 10, 12, 10, 12), false));
    }

    /// <summary>Passes that have seen a session in step after <paramref name="cycles" /> cycles, ten files of ten bytes each side.</summary>
    private static SyncPasses InStep(long cycles)
    {
        var passes = new SyncPasses();
        passes.Observe(Session(cycles, "watching", 10, 10, 10, 10), false);
        return passes;
    }

    private static MutagenSession Session(long cycles, string status, long localFiles, long localSize, long serverFiles,
        long serverSize, MutagenStaging? alpha = null, MutagenStaging? beta = null)
    {
        return new MutagenSession("agents-toolkit-site", status,
            new MutagenEndpoint(true, true) { Files = localFiles, TotalFileSize = localSize, Staging = alpha },
            new MutagenEndpoint(true, true) { Files = serverFiles, TotalFileSize = serverSize, Staging = beta })
        {
            SuccessfulCycles = cycles
        };
    }
}
