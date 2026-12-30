using System.Text.Json;
using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Tests.Services.FolderSync;

/// <summary>Mutagen 0.18's list in machine form (S4's shapes), and what the clients see of it.</summary>
public sealed class MutagenJsonTests
{
    /// <summary>A session in step with conflicts of each shape and a scan problem, as <c>sync list --template '{{ json . }}'</c> printed it.</summary>
    private const string InStep =
        """
        [{"identifier":"sync_x","version":1,"name":"at-0123456789abcdef","labels":{"agents-tray-machine":"build-server"},
          "alpha":{"protocol":"local","path":"/home/user/Projects/site","connected":true,"scanned":true,"files":306,"totalFileSize":425781},
          "beta":{"protocol":"ssh","host":"agents-tray-build-server","path":"/home/agents-toolkit/projects/site-0a1b2c3d",
                  "connected":true,"scanned":true,"files":306,"totalFileSize":425781,
                  "scanProblems":[{"path":"link-abs","error":"invalid symbolic link: target is absolute"}]},
          "mode":"two-way-safe","ignore":{"paths":[".git","bin/"],"vcs":true},"paused":false,"status":"watching",
          "successfulCycles":4,
          "conflicts":[
            {"root":"c/both.txt","alphaChanges":[{"path":"c/both.txt","old":{"kind":"file","digest":"aa"},"new":{"kind":"file","digest":"bb"}}],
                                 "betaChanges":[{"path":"c/both.txt","old":{"kind":"file","digest":"aa"},"new":{"kind":"file","digest":"cc"}}]},
            {"root":"c/new.txt","alphaChanges":[{"path":"c/new.txt","old":null,"new":{"kind":"file","digest":"dd"}}],
                                "betaChanges":[{"path":"c/new.txt","old":null,"new":{"kind":"file","digest":"ee","executable":true}}]},
            {"root":"c/type.txt","alphaChanges":[{"path":"c/type.txt","old":{"kind":"file","digest":"ff"},"new":{"kind":"directory","contents":null}}],
                                 "betaChanges":[{"path":"c/type.txt","old":{"kind":"file","digest":"ff"},"new":{"kind":"file","digest":"11"}}]}]}]
        """;

    private const string FirstPass =
        """
        Some status text Mutagen drew first
        [{"name":"at-1","status":"staging-beta","alpha":{"connected":true,"scanned":true,"files":30000,"totalFileSize":1100000000},
          "beta":{"connected":true,"scanned":true,"stagingProgress":{"path":"large.bin","receivedSize":5,"expectedSize":9,
                  "receivedFiles":6000,"expectedFiles":30002,"totalReceivedSize":925575213}}}]
        """;

    [Fact]
    public void A_session_reads_with_its_counts_labels_ignores_and_conflicts()
    {
        var session = Assert.Single(MutagenJson.Sessions(InStep));

        Assert.Equal("at-0123456789abcdef", session.Name);
        Assert.Equal("watching", session.Status);
        Assert.Equal(4, session.SuccessfulCycles);
        Assert.Equal("build-server", session.Labels["agents-tray-machine"]);
        Assert.Equal([".git", "bin/"], session.Ignores);
        Assert.Equal(306, session.Beta.Files);
        Assert.Equal(3, session.Conflicts.Count);
        Assert.Null(session.Conflicts[1].AlphaChanges[0].Old);
    }

    [Fact]
    public void In_step_with_each_conflict_s_shape_and_sides_and_its_scan_problem()
    {
        var view = SessionStates.Of(Assert.Single(MutagenJson.Sessions(InStep)));

        Assert.Equal(FolderActivity.InStep, view.Activity);
        Assert.Equal([FolderConflictKind.BothChanged, FolderConflictKind.BothCreated, FolderConflictKind.KindsDiffer],
            view.Conflicts.Select(conflict => conflict.Kind));
        Assert.Equal(new FolderSide(FolderEntryKind.File) { Digest = "bb" }, view.Conflicts[0].Local);
        Assert.Equal(new FolderSide(FolderEntryKind.File) { Digest = "ee", Executable = true }, view.Conflicts[1].Server);
        Assert.Equal(FolderEntryKind.Directory, view.Conflicts[2].Local.Kind);
        var problem = Assert.Single(view.Problems);
        Assert.Equal(FolderProblemKind.Scan, problem.Kind);
        Assert.Equal("link-abs", problem.Path);
    }

    [Fact]
    public void A_first_pass_shows_what_the_server_received_of_what_is_here()
    {
        var view = SessionStates.Of(Assert.Single(MutagenJson.Sessions(FirstPass)));

        Assert.Equal(FolderActivity.FirstPass, view.Activity);
        Assert.Equal(new FolderProgress(6000, 925_575_213) { TotalFiles = 30_002, TotalBytes = 1_100_000_000 }, view.Progress);
    }

    [Fact]
    public void A_lost_server_pauses_with_Mutagen_s_error_and_a_halted_session_stops()
    {
        var lost = MutagenJson.Sessions("""
            [{"name":"a","status":"connecting-beta","successfulCycles":3,"lastError":"beta polling error: EOF",
              "alpha":{"connected":true},"beta":{"connected":false}}]
            """)[0];
        var halted = MutagenJson.Sessions("""
            [{"name":"a","status":"halted-on-root-deletion","successfulCycles":3,
              "alpha":{"connected":true},"beta":{"connected":true}}]
            """)[0];

        var paused = SessionStates.Of(lost);
        var stopped = SessionStates.Of(halted);

        Assert.Equal(FolderActivity.Paused, paused.Activity);
        Assert.Equal(new FolderProblem(FolderProblemKind.Connection, "beta polling error: EOF"), paused.Problems[0]);
        Assert.Equal(FolderActivity.Stopped, stopped.Activity);
        Assert.Equal(FolderProblemKind.Halted, stopped.Problems[0].Kind);
    }

    [Fact]
    public void A_change_on_its_way_after_the_first_pass_is_syncing()
    {
        var session = MutagenJson.Sessions("""
            [{"name":"a","status":"staging-beta","successfulCycles":9,"alpha":{"connected":true},"beta":{"connected":true,
              "stagingProgress":{"receivedFiles":2,"expectedFiles":3,"totalReceivedSize":10}}}]
            """)[0];

        var view = SessionStates.Of(session);

        Assert.Equal(FolderActivity.Syncing, view.Activity);
        Assert.Equal(new FolderProgress(2, 10) { TotalFiles = 3 }, view.Progress);
    }

    [Fact]
    public void Missing_fields_read_as_their_defaults_and_a_text_without_an_array_is_refused()
    {
        var session = Assert.Single(MutagenJson.Sessions("[{\"name\":\"bare\"}]"));

        Assert.Equal("", session.Status);
        Assert.False(session.Beta.Connected);
        Assert.Empty(session.Conflicts);
        Assert.Empty(MutagenJson.Sessions("[]"));
        Assert.Throws<JsonException>(() => MutagenJson.Sessions("Error: unable to connect to daemon"));
    }
}
