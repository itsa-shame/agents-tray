using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Cli.Tests;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using Microsoft.Extensions.Logging;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Stage R6 on a real machine (docs/remote-agents/PLAN.md), named by <see cref="RealServer" />'s variables (without them
///     the test does nothing): set up with the three agents; a shallow clone of a public open-source repository (django,
///     a few thousand files, its working tree as Git for Windows checks it out) mapped through the local backend's API
///     with the real Mutagen; S4's timings again through the product's own path (first pass, an edit each way, 300 files
///     each way, a commit each way); the connection cut (port 22 dropped on the server) and restored; cleaned fully at the
///     end and compared with the machine before.
/// </summary>
[Trait("Needs", "Server")]
[Collection(ServerCollection.Name)]
[SupportedOSPlatform("windows")]
public sealed class RealFolderSyncTests(ServerPackage package, ITestOutputHelper output)
{
    /// <summary>The public repository cloned for the run (not this project's).</summary>
    private const string Public = "https://github.com/django/django.git";

    private static readonly TimeSpan Bound = TimeSpan.FromSeconds(60);

    [Fact]
    public async Task A_real_repository_stays_in_step_with_a_real_server_through_a_cut_connection()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var log = RunLog.Open(output);
        using var loggers = OutputLoggers.For(log.AsOutput());
        using var server = RealServer.FromEnvironment(loggers.CreateLogger<RealFolderSyncTests>());
        if (server is null)
        {
            output.WriteLine($"{RealServer.AddressVariable} and the other variables name no server: nothing to do.");
            return;
        }

        using var local = new TempDir();
        using var writable = new Writable(local.Path);
        await using var backend = await TestBackend.StartAsync(local, package.Archives, loggers);
        var run = await RealRun.StartAsync(server, backend, local, loggers, log, [.. AgentKinds.All]);
        var (key, probe) = await log.StageAsync("host key, key, probe", run.ProbeAsync);
        var machine = await log.StageAsync("setUp with the three agents", () => run.SetUpAsync(probe, key, false));
        try
        {
            await log.StageAsync("connected", () => run.MergedAsync(machine));
            var repo = await log.StageAsync("a shallow clone of a public repository", () => CloneAsync(local, log));
            var site = new FolderDriver(backend, server, machine.Id, repo, log.AsOutput());
            await log.StageAsync("mapped, first pass", () => FirstPassAsync(site, log));
            await log.StageAsync("an edit and 300 files each way", () => EditsAsync(site, log));
            await log.StageAsync("a commit each way", () => CommitsAsync(site, log));
            await log.StageAsync("the connection cut and restored", () => CutAsync(site, server, log));
            await backend.Client.Folders.UnmapAsync(machine.Id, repo.Folder, true);
        }
        finally
        {
            await log.StageAsync("full clean through the helper", () => run.FullCleanThroughHelperAsync(machine, key));
        }
    }

    private static Task<TestRepo> CloneAsync(TempDir local, RunLog log)
    {
        var folder = local.Combine("Projects", "django");
        Directory.CreateDirectory(Path.GetDirectoryName(folder)!);
        var watch = Stopwatch.StartNew();
        // As Git for Windows' installer leaves it: a CRLF working tree (decision 19's question).
        var clone = Process.Start(new ProcessStartInfo("git",
            ["-c", "core.autocrlf=true", "clone", "-q", "--depth", "1", "--config", "core.autocrlf=true", Public, folder])
            { UseShellExecute = false })!;
        clone.WaitForExit();
        Assert.Equal(0, clone.ExitCode);
        var repo = new TestRepo(folder);
        repo.Git("config", "user.name", "Test User");
        repo.Git("config", "user.email", "user@example.com");
        log.Line($"cloned in {watch.Elapsed.TotalSeconds:0.0} s: " +
                 $"{Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Count()} files with .git");
        return Task.FromResult(repo);
    }

    /// <summary>The review (a CRLF tree from Git for Windows: kept), the first pass with Mutagen's agent installed there.</summary>
    private static async Task FirstPassAsync(FolderDriver site, RunLog log)
    {
        var watch = Stopwatch.StartNew();
        var review = await site.MapAsync(r => new FolderAnswers(r.Ignores,
            r.Crlf is null ? LineEndingChoice.None : LineEndingChoice.Crlf));
        log.Line($"review: crlf {review.Crlf}, {review.GitIgnores.Count} rules, ignored now {review.IgnoredNow.Count}");
        await site.UntilAsync(state => state.Activity == FolderActivity.InStep, TimeSpan.FromMinutes(10));
        log.Line($"first pass and first exchange: {watch.Elapsed.TotalSeconds:0.0} s; server: " +
                 (await site.OnServerAsync("find . -path ./.git -prune -o -type f -print | wc -l")).Trim() + " files");
        Assert.Empty(await site.ServerStatusAsync());
        Assert.Empty(site.Repo.Status());
    }

    private static async Task EditsAsync(FolderDriver site, RunLog log)
    {
        site.Repo.Write("at-r6/here.txt", "made here\n");
        var there = await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("at-r6/here.txt"), Bound, "an edit here");
        await site.OnServerAsync("mkdir -p at-r6 && echo there > at-r6/there.txt");
        var back = await FolderDriver.EventuallyAsync(() => Task.FromResult(site.Repo.Has("at-r6/there.txt")), Bound,
            "an edit there");
        log.Line($"one new file: here → there {there.TotalMilliseconds:0} ms, there → here {back.TotalMilliseconds:0} ms");

        var watch = Stopwatch.StartNew();
        for (var i = 0; i < 300; i++) site.Repo.Write($"at-r6/many-here/f{i:000}.txt", $"file {i}\n");
        await FolderDriver.EventuallyAsync(async () =>
            (await site.OnServerAsync("ls at-r6/many-here 2>/dev/null | wc -l")).Trim() == "300", Bound, "300 files here");
        log.Line($"300 files here → there: {watch.Elapsed.TotalSeconds:0.0} s");
        watch.Restart();
        await site.OnServerAsync("mkdir -p at-r6/many-there && for i in $(seq 1 300); do echo $i > at-r6/many-there/f$i.txt; done");
        await FolderDriver.EventuallyAsync(() => Task.FromResult(
            Directory.Exists(Path.Combine(site.Repo.Folder, "at-r6", "many-there")) &&
            Directory.GetFiles(Path.Combine(site.Repo.Folder, "at-r6", "many-there")).Length == 300), Bound, "300 files there");
        log.Line($"300 files there → here: {watch.Elapsed.TotalSeconds:0.0} s");
    }

    private static async Task CommitsAsync(FolderDriver site, RunLog log)
    {
        var made = site.Repo.Commit("files made for the run");
        var watch = Stopwatch.StartNew();
        await site.ExchangeAsync();
        Assert.Equal(made, (await site.ServerGitAsync("rev-parse HEAD")).Trim());
        log.Line($"a commit here reached there in {watch.Elapsed.TotalSeconds:0.0} s (flush and exchange)");

        await site.OnServerAsync("echo agent > at-r6/agent.txt && git -c core.hooksPath=/dev/null add -A && " +
                                 "git -c core.hooksPath=/dev/null commit -q -m \"made there\"");
        watch.Restart();
        await site.ExchangeAsync();
        Assert.Equal("made there", site.Repo.Git("log", "-1", "--format=%s").Trim());
        await FolderDriver.EventuallyAsync(() => Task.FromResult(site.Repo.Status().Count == 0), Bound, "a clean status here");
        Assert.Empty(await site.ServerStatusAsync());
        log.Line($"a commit there reached here in {watch.Elapsed.TotalSeconds:0.0} s, both statuses clean");
    }

    /// <summary>
    ///     Port 22 dropped on the server for 45 s by two timers (the drop starts after this ssh call has returned, and
    ///     removes itself): paused, then in step, a change made meanwhile carried.
    /// </summary>
    private static async Task CutAsync(FolderDriver site, RealServer server, RunLog log)
    {
        await server.RunAsync("systemd-run --quiet --on-active=2 --unit at-r6-cut sh -c \"nft add table inet at_r6_cut && " +
                              "nft add chain inet at_r6_cut input '{ type filter hook input priority -10; }' && " +
                              "nft add rule inet at_r6_cut input tcp dport 22 drop\" && " +
                              "systemd-run --quiet --on-active=47 --unit at-r6-uncut nft delete table inet at_r6_cut");
        await Task.Delay(TimeSpan.FromSeconds(2));
        var watch = Stopwatch.StartNew();
        site.Repo.Write("at-r6/while-cut.txt", "made while the connection was cut\n");
        await site.UntilAsync(state => state.Activity == FolderActivity.Paused, TimeSpan.FromSeconds(60));
        log.Line($"paused {watch.Elapsed.TotalSeconds:0.0} s after the cut");
        await site.UntilAsync(state => state.Activity == FolderActivity.InStep, TimeSpan.FromMinutes(3));
        await FolderDriver.EventuallyAsync(() => site.ServerHasAsync("at-r6/while-cut.txt"), Bound, "the change made while cut");
        log.Line($"in step again {watch.Elapsed.TotalSeconds:0.0} s after the cut (the drop ended after 45 s)");
        Assert.False(await server.HoldsAsync("nft list table inet at_r6_cut"));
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
}
