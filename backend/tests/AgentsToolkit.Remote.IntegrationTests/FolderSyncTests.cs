using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R6's done-when (docs/remote-agents/PLAN.md) with the real Mutagen (its pinned archive from
///     <c>AGENTS_TOOLKIT_MUTAGEN_ARCHIVES</c>, else downloaded) through the local backend's API: a made-up repository mapped
///     (the review, the first pass), edits both ways, what stays on each side, a <c>.gitignore</c> change, the executable
///     bit, commits and branches each way with a clean status on both sides, diverged history reported and resolved,
///     conflicts of each shape shown and resolved, the server frozen and back, the backend restarted, a CRLF repository
///     under both choices, unmap keeping and deleting the copy, a launch waiting for its first pass and an agent's edit
///     arriving after its turn, then the machine removed or cleaned with every mapping.
/// </summary>
[Trait("Needs", "Docker")]
[SupportedOSPlatform("windows")]
public sealed class FolderSyncTests(ServerPackage package, ITestOutputHelper output) : IClassFixture<ServerPackage>
{
    /// <summary>A change here or there reaches the other side within this (Mutagen's 10 s poll of a Linux side included).</summary>
    private static readonly TimeSpan EditBound = TimeSpan.FromSeconds(20);

    [Theory]
    [InlineData("debian:12-slim", false)]
    [InlineData("ubuntu:26.04", true)]
    public async Task A_repository_edited_on_both_sides_stays_in_step_with_its_history(string image, bool cleanAtEnd)
    {
        if (!OperatingSystem.IsWindows()) return;

        using var local = new TempDir();
        using var writable = new Writable(local.Path);
        using var loggers = OutputLoggers.For(output);
        var key = TestKey.Create(local.Combine("keys"));
        var password = TestKey.NewPassword();
        await using var server = await SetupServer.StartAsync(image, password, SudoKind.Classic, key.PublicKey);
        var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        try
        {
            var setup = new SetupDriver(backend, server, password, output);
            await setup.TrustHostKeyAsync();
            var machine = (await setup.SetUpAsync((await setup.ProbeOkAsync(SetupServer.Admin)).Session!, "Test server",
                AgentKind.Claude)).Machine!;
            await ConnectedAsync(backend, machine);
            await AgentStandIns.InstallAsync(server);

            var site = new FolderDriver(backend, server, machine.Id,
                TestRepo.Create(local.Combine("Projects", "site"), 300), output);
            await FirstPassAsync(site);
            await EditsAndIgnoresAsync(site);
            await HistoryBothWaysAsync(site);
            await DivergedAsync(site);
            await ConflictsAsync(site, server);
            await FrozenServerAsync(site, server);
            await LaunchWaitsAndTurnEndsAsync(backend, server, machine, local);
            // The restarted backend serves another channel (see RestartedAsync): no local runner after this point.
            backend = await RestartedAsync(backend, local, loggers, machine, site);
            await LineEndingsAsync(backend, server, machine, local);
            // Removal (not cleaning) runs the way stale sessions were once left: no link, no daemon in this backend.
            if (!cleanAtEnd) backend = await RestartedOfflineAsync(backend, local, loggers, server);
            await EndAsync(backend, new SetupDriver(backend, server, password, output), machine, site, cleanAtEnd);
            if (!cleanAtEnd) await server.UnpauseAsync();
        }
        finally
        {
            await backend.DisposeAsync();
        }
    }

    /// <summary>The review (git's rules, what git ignores now), the first pass, the copy's git and modes.</summary>
    private async Task FirstPassAsync(FolderDriver site)
    {
        var watch = Stopwatch.StartNew();
        var review = await site.MapAsync(FolderDriver.Defaults);
        Assert.True(review.Repository);
        Assert.Contains("bin/", review.GitIgnores);
        Assert.Contains(".env", review.GitIgnores);
        Assert.Contains("bin/", review.IgnoredNow);
        Assert.Null(review.Crlf);
        var state = await site.InStepAsync();
        output.WriteLine($"first pass and first exchange: {watch.Elapsed.TotalSeconds:0.0} s");

        Assert.True(state.Repository);
        // The first pass only copies to the new copy: it is told as this computer's, with its time.
        var first = await site.UntilAsync(s => s.SyncedAt is not null, FolderDriver.Wait);
        Assert.Equal(FolderSource.Local, first.SyncedFrom);
        Assert.Equal("300", (await site.OnServerAsync("find src -type f | wc -l")).Trim());
        Assert.False(await site.ServerHasAsync("bin/app.dll"));
        Assert.False(await site.ServerHasAsync(".env"));
        Assert.False(await site.ServerHasAsync("debug.log"));
        Assert.True(await site.ServerHasAsync("obj/kept/tracked.txt"));
        Assert.True(await site.ServerHasAsync("logs/kept.log"));
        Assert.Equal("run-ok", (await site.OnServerAsync("./scripts/run.sh")).Trim());
        Assert.Empty(await site.ServerStatusAsync());
        Assert.Empty(site.Repo.Status());
        Assert.Equal("first", (await site.ServerGitAsync("log -1 --format=%s")).Trim());
        Assert.Equal("Test User", (await site.ServerGitAsync("log -1 --format=%an")).Trim());
    }

    /// <summary>Edits each way within the bound, build output staying on its side, a new ignore rule taken up.</summary>
    private async Task EditsAndIgnoresAsync(FolderDriver site)
    {
        site.Repo.Write("src/new-here.txt", "made here\n");
        var there = await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("src/new-here.txt"), EditBound,
            "a file made here reaching the server");
        await site.OnServerAsync("echo made-there > src/new-there.txt && mkdir -p bin && echo linux > bin/linux.out");
        var here = await FolderDriver.EventuallyAsync(() => Task.FromResult(site.Repo.Has("src/new-there.txt")), EditBound,
            "a file made there reaching here");
        output.WriteLine($"edits: here → there {there.TotalMilliseconds:0} ms, there → here {here.TotalMilliseconds:0} ms");
        // What this computer received names the server as the source (Mutagen's staging folder here got the file).
        var fromServer = await site.UntilAsync(s => s.SyncedFrom == FolderSource.Server, FolderDriver.Wait);
        Assert.NotNull(fromServer.SyncedAt);

        await site.ExchangeAsync();
        Assert.False(site.Repo.Has("bin/linux.out"));
        Assert.True(site.Repo.Has("bin/app.dll"));
        Assert.True(await site.ServerHasAsync("bin/linux.out"));

        site.Repo.Write(".gitignore", TestRepo.Ignore + "dist/\n");
        await site.ExchangeAsync();
        var state = await site.InStepAsync();
        Assert.Contains("dist/", state.GitIgnores);
        site.Repo.Write("dist/bundle.js", "built here\n");
        site.Repo.Write("src/after-rule.txt", "synchronized\n");
        await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("src/after-rule.txt"), EditBound, "a file after the rule");
        var fromHere = await site.UntilAsync(s => s.SyncedFrom == FolderSource.Local, FolderDriver.Wait);
        Assert.True(fromHere.SyncedAt >= fromServer.SyncedAt);
        await site.ExchangeAsync();
        Assert.False(await site.ServerHasAsync("dist/bundle.js"));
    }

    /// <summary>A commit each way arrives as a commit, the statuses clean on both sides; a branch made and switched each way.</summary>
    private async Task HistoryBothWaysAsync(FolderDriver site)
    {
        var here = site.Repo.Commit("made here");
        await site.ExchangeAsync();
        Assert.Equal(here, (await site.ServerGitAsync("rev-parse HEAD")).Trim());
        Assert.Empty(await site.ServerStatusAsync());
        Assert.Equal(FolderSource.Local, (await site.UntilAsync(s => s.HistoryMovedAt is not null, FolderDriver.Wait))
            .HistoryMovedFrom);

        await site.OnServerAsync("echo agent > src/agent.txt && git -c core.hooksPath=/dev/null add -A && " +
                                 "git -c core.hooksPath=/dev/null commit -q -m \"made there\"");
        await site.ExchangeAsync();
        Assert.Equal("made there", site.Repo.Git("log", "-1", "--format=%s").Trim());
        await site.UntilAsync(s => s.HistoryMovedFrom == FolderSource.Server, FolderDriver.Wait);
        await FolderDriver.EventuallyAsync(() => Task.FromResult(site.Repo.Status().Count == 0), EditBound,
            "a clean status here after the server's commit");
        Assert.Empty(await site.ServerStatusAsync());

        site.Repo.Git("checkout", "-q", "-b", "feature");
        site.Repo.Write("src/feature.txt", "feature\n");
        site.Repo.Commit("feature here");
        await site.ExchangeAsync();
        Assert.Equal("refs/heads/feature", (await site.ServerGitAsync("symbolic-ref HEAD")).Trim());
        Assert.Empty(await site.ServerStatusAsync());

        await site.ServerGitAsync("checkout -q main");
        await FolderDriver.EventuallyAsync(() => Task.FromResult(!site.Repo.Has("src/feature.txt")), EditBound,
            "the server's checkout reaching here");
        await site.ExchangeAsync();
        Assert.Equal("refs/heads/main", site.Repo.Git("symbolic-ref", "HEAD").Trim());
        Assert.Empty(site.Repo.Status());
    }

    /// <summary>Both sides commit: diverged, reported and not merged; resolved keeping this computer's.</summary>
    private async Task DivergedAsync(FolderDriver site)
    {
        site.Repo.Write("src/both-here.txt", "here\n");
        var here = site.Repo.Commit("both here");
        await site.OnServerAsync("echo there > src/both-there.txt && git -c core.hooksPath=/dev/null add src/both-there.txt && " +
                                 "git -c core.hooksPath=/dev/null commit -q -m \"both there\"");
        var there = (await site.ServerGitAsync("rev-parse HEAD")).Trim();
        var state = await site.ExchangeAsync();

        var diverged = Assert.Single(state.Problems, problem => problem.Kind == FolderProblemKind.Diverged);
        Assert.Equal("refs/heads/main", diverged.Ref);
        Assert.Equal(here, diverged.Local);
        Assert.Equal(there, diverged.Server);
        Assert.Equal(there, (await site.ServerGitAsync("rev-parse main")).Trim());
        Assert.Equal(there, site.Repo.Git("rev-parse", $"refs/agents-tray/{site.MachineId}/heads/main").Trim());

        state = await site.ResolveAsync(new FolderResolution(FolderKeep.Local) { Ref = "refs/heads/main" });
        Assert.DoesNotContain(state.Problems, problem => problem.Kind == FolderProblemKind.Diverged);
        // The side kept is where the history came from last: this computer's main went to the server.
        Assert.Equal(FolderSource.Local, state.HistoryMovedFrom);
        Assert.Equal(here, (await site.ServerGitAsync("rev-parse main")).Trim());
        Assert.Contains(there, await site.ServerGitAsync("for-each-ref --format=\"%(objectname)\" refs/agents-tray/kept/"));
        // The server's commit is no longer on main; its file stays, untracked, on both sides (nothing is lost).
        await FolderDriver.EventuallyAsync(async () =>
                (await site.ServerStatusAsync()).SequenceEqual(site.Repo.Status()) &&
                site.Repo.Status().SequenceEqual(["?? src/both-there.txt"]), EditBound,
            "the same status on both sides after the resolution");
        File.Delete(Path.Combine(site.Repo.Folder, "src", "both-there.txt"));
    }

    /// <summary>Both edited, both made, a file against a folder: listed with both sides, each resolved one way.</summary>
    private async Task ConflictsAsync(FolderDriver site, SetupServer server)
    {
        site.Repo.Write("c/both.txt", "base\n");
        site.Repo.Write("c/type.txt", "base\n");
        site.Repo.Write("c/edit-del.txt", "base\n");
        await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("c/edit-del.txt"), EditBound, "the base files");
        await site.ExchangeAsync();

        // The server's agent stopped while both sides change, so neither change travels before the other is made.
        await server.RunAsync("pkill -STOP -f '[m]utagen-agent'");
        site.Repo.Write("c/both.txt", "here\n");
        site.Repo.Write("c/new.txt", "new here\n");
        File.Delete(Path.Combine(site.Repo.Folder, "c", "type.txt"));
        site.Repo.Write("c/type.txt/inner.txt", "a folder here\n");
        site.Repo.Write("c/edit-del.txt", "edited here\n");
        await site.OnServerAsync("echo there > c/both.txt && echo new-there > c/new.txt && echo file-there > c/type.txt.tmp " +
                                 "&& rm c/type.txt && mv c/type.txt.tmp c/type.txt && rm c/edit-del.txt");
        await server.RunAsync("pkill -CONT -f '[m]utagen-agent'");

        var state = await site.UntilAsync(s => s.Conflicts.Count >= 3, FolderDriver.Wait);
        Assert.Equal(FolderConflictKind.BothChanged, state.Conflicts.Single(c => c.Path == "c/both.txt").Kind);
        Assert.Equal(FolderConflictKind.BothCreated, state.Conflicts.Single(c => c.Path == "c/new.txt").Kind);
        var type = state.Conflicts.Single(c => c.Path == "c/type.txt");
        Assert.Equal(FolderConflictKind.KindsDiffer, type.Kind);
        Assert.Equal(FolderEntryKind.Directory, type.Local.Kind);
        Assert.Equal(FolderEntryKind.File, type.Server.Kind);
        Assert.Equal("edited here", (await site.OnServerAsync("cat c/edit-del.txt")).Trim());

        await site.ResolveAsync(new FolderResolution(FolderKeep.Local) { Path = "c/both.txt" });
        await site.ResolveAsync(new FolderResolution(FolderKeep.Server) { Path = "c/new.txt" });
        await site.ResolveAsync(new FolderResolution(FolderKeep.Local) { Path = "c/type.txt" });
        await site.UntilAsync(s => s.Conflicts.Count == 0, FolderDriver.Wait);
        Assert.Equal("here", (await site.OnServerAsync("cat c/both.txt")).Trim());
        Assert.Equal("new-there", site.Repo.Read("c/new.txt").Trim());
        Assert.True(await site.ServerHasAsync("c/type.txt/inner.txt"));
        Assert.Contains("aside", await site.OnServerAsync("ls ~/.local/share/AgentsToolkit/folders"));
    }

    /// <summary>The server frozen: paused, a change made here meanwhile arrives once it is back.</summary>
    private async Task FrozenServerAsync(FolderDriver site, SetupServer server)
    {
        await server.PauseAsync();
        try
        {
            site.Repo.Write("src/while-frozen.txt", "made while the server was frozen\n");
            await site.UntilAsync(state => state.Activity == FolderActivity.Paused, TimeSpan.FromSeconds(60));
        }
        finally
        {
            await server.UnpauseAsync();
        }

        var back = Stopwatch.StartNew();
        await site.InStepAsync();
        await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("src/while-frozen.txt"), FolderDriver.Wait,
            "the change made while frozen");
        output.WriteLine($"thawed: in step again after {back.Elapsed.TotalSeconds:0.0} s");
    }

    /// <summary>The backend restarted on the same data folder: the mapping's session picked up, in step again.</summary>
    private async Task<TestBackend> RestartedAsync(TestBackend backend, TempDir local, ILoggerFactory loggers,
        ServerMachine machine, FolderDriver site)
    {
        await backend.DisposeAsync();
        var restarted = await TestBackend.StartAsync(local, package.Archives, loggers, "backend-again");

        await ConnectedAsync(restarted, machine);
        var again = new FolderDriver(restarted, site.Server, machine.Id, site.Repo, output);
        again.UseCopy(site.Copy);
        await again.InStepAsync();
        // The daemon resumed each mapping's own session: no second one of its name was made next to it.
        await FolderDriver.EventuallyAsync(async () => (await restarted.Client.Folders.ListAsync())
            .All(state => state.Activity == FolderActivity.InStep), FolderDriver.Wait, "every mapping in step again");
        Assert.Equal((await restarted.Client.Folders.ListAsync()).Count,
            Directory.GetFiles(Path.Combine(restarted.DataDir, "mutagen", "data", "sessions")).Length);
        site.Repo.Write("src/after-restart.txt", "after the restart\n");
        await FolderDriver.EventuallyAsync(() => again.ServerHasAsync("src/after-restart.txt"), EditBound,
            "a change after the backend's restart");
        return restarted;
    }

    /// <summary>
    ///     The backend restarted while the server is frozen: no link, so no mapping starts Mutagen's daemon in it, while the
    ///     data folder still holds the sessions. A machine removed now must end them all the same (a left session resumed
    ///     later against a new empty copy once emptied a local folder).
    /// </summary>
    private async Task<TestBackend> RestartedOfflineAsync(TestBackend backend, TempDir local, ILoggerFactory loggers,
        SetupServer server)
    {
        await server.PauseAsync();
        await backend.DisposeAsync();
        var offline = await TestBackend.StartAsync(local, package.Archives, loggers, "backend-offline");
        await FolderDriver.EventuallyAsync(async () => (await offline.Client.Folders.ListAsync()).Count > 0 &&
                                                       (await offline.Client.Folders.ListAsync()).All(state =>
                                                           state.Activity == FolderActivity.Paused),
            FolderDriver.Wait, "the mappings to wait for the link");
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(offline.DataDir, "mutagen", "data", "sessions")));
        return offline;
    }

    /// <summary>A CRLF working tree: kept (the copy's git converts) or switched to LF (refused with uncommitted changes).</summary>
    private async Task LineEndingsAsync(TestBackend backend, SetupServer server, ServerMachine machine, TempDir local)
    {
        var kept = new FolderDriver(backend, server, machine.Id, TestRepo.Create(local.Combine("Projects", "crlf-kept"), 40, true),
            output);
        var review = await kept.MapAsync(r => new FolderAnswers([], LineEndingChoice.Crlf));
        Assert.NotNull(review.Crlf);
        Assert.True(review.Crlf!.Files > 0);
        await kept.InStepAsync();
        Assert.Empty(await kept.ServerStatusAsync());
        Assert.Equal("true", (await kept.ServerGitAsync("config core.autocrlf")).Trim());
        await kept.OnServerAsync("printf 'one\\r\\ntwo\\r\\n' > src/there.txt && git -c core.hooksPath=/dev/null add src/there.txt " +
                                 "&& git -c core.hooksPath=/dev/null commit -q -m crlf");
        Assert.Equal("0", (await kept.ServerGitAsync("show HEAD:src/there.txt | grep -c $(printf \"\\r\") || true")).Trim());

        var switched = new FolderDriver(backend, server, machine.Id,
            TestRepo.Create(local.Combine("Projects", "crlf-switched"), 40, true), output);
        switched.Repo.Write("README.md", "uncommitted\r\n");
        var refused = await backend.Client.Folders.MapAsync(machine.Id, switched.Repo.Folder,
            new FolderAnswers([], LineEndingChoice.Lf));
        Assert.Equal(FolderRefusal.UncommittedChanges, Assert.IsType<FolderMapOutcome.Refused>(refused).Reason);
        switched.Repo.Git("checkout", "--", "README.md");
        await switched.MapAsync(r => new FolderAnswers([], LineEndingChoice.Lf));
        Assert.DoesNotContain('\r', switched.Repo.Read("README.md"));
        await switched.InStepAsync();
        Assert.Empty(await switched.ServerStatusAsync());
        Assert.Empty(switched.Repo.Status());

        await backend.Client.Folders.UnmapAsync(machine.Id, kept.Repo.Folder, false);
        await backend.Client.Folders.UnmapAsync(machine.Id, switched.Repo.Folder, true);
        Assert.True(await server.HoldsAsync($"test -d {kept.Copy}"));
        Assert.False(await server.HoldsAsync($"test -e {switched.Copy}"));
        Assert.DoesNotContain(await backend.Client.Folders.ListAsync(), state => state.LocalFolder == kept.Repo.Folder);
        Assert.True(Directory.Exists(kept.Repo.Folder));
        Assert.True(Directory.Exists(switched.Repo.Folder));
    }

    /// <summary>A launch in an unmapped folder: the review, then the launch waits for the first pass; an agent's edit after its turn.</summary>
    private async Task LaunchWaitsAndTurnEndsAsync(TestBackend backend, SetupServer server, ServerMachine machine, TempDir local)
    {
        var repo = TestRepo.Create(local.Combine("Launched", "site"), 120);
        var sessions = new SessionDriver(backend, server, machine, repo.Folder, output);
        var refusedFirst = await backend.Client.Launch.LaunchAsync(sessions.Request);
        Assert.IsType<Domain.Launch.LaunchOutcome.FolderNotMapped>(refusedFirst);

        await using var terminal = await sessions.LaunchAsync();
        var session = await sessions.UntilAsync(terminal.Launch, s => !s.IsDetached, FolderDriver.Wait);
        Assert.Contains("file00116.txt", await server.RunAsync($"ls {session.Cwd}/src"));

        var watch = Stopwatch.StartNew();
        terminal.Console.Type("write agent-made.txt\r");
        await FolderDriver.EventuallyAsync(async () =>
        {
            await backend.Client.Sessions.ScanAsync(new SessionsQuery(false, 0, 0));
            return repo.Has("agent-made.txt");
        }, EditBound, "the agent's file after its turn");
        output.WriteLine($"an agent's edit arrived here {watch.Elapsed.TotalSeconds:0.0} s after the line was typed");
        terminal.Console.Type("exit\r");
        await terminal.Console.ExitAsync(TimeSpan.FromSeconds(30));
    }

    /// <summary>The machine removed (or cleaned): every mapping and session gone, nothing of Mutagen left running.</summary>
    private async Task EndAsync(TestBackend backend, SetupDriver setup, ServerMachine machine, FolderDriver site, bool clean)
    {
        if (clean)
            Assert.True((await setup.CleanAsync(machine.Id, null, CleanData.Everything)).Succeeded);
        else
            await backend.Client.Machines.RemoveAsync(machine.Id);

        await FolderDriver.EventuallyAsync(async () => (await backend.Client.Folders.ListAsync()).Count == 0,
            FolderDriver.Wait, "the mappings to go");
        var sessions = Path.Combine(backend.DataDir, "mutagen", "data", "sessions");
        await FolderDriver.EventuallyAsync(
            () => Task.FromResult(!Directory.Exists(sessions) || Directory.GetFiles(sessions).Length == 0),
            FolderDriver.Wait, "the sessions to end");
        Assert.True(Directory.Exists(site.Repo.Folder));
    }

    /// <summary>Git's objects are read-only on Windows: made writable before the scratch folder is deleted.</summary>
    private sealed class Writable(string folder) : IDisposable
    {
        public void Dispose()
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    private static async Task ConnectedAsync(TestBackend backend, ServerMachine machine)
    {
        await FolderDriver.EventuallyAsync(async () => (await backend.Client.Machines.ListAsync())
            .Any(m => m.Id == machine.Id && m.Connection?.IsConnected == true), FolderDriver.Wait, "the link");
    }
}
