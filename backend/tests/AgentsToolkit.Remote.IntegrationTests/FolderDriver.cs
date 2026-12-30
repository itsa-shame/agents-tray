using System.Diagnostics;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;
using Xunit.Abstractions;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Drives a folder mapping through the local backend's API (R6) and looks at the copy on the server as the service
///     user: its files, its git, its modes.
/// </summary>
internal sealed class FolderDriver(TestBackend backend, ITestServer server, string machineId, TestRepo repo,
    ITestOutputHelper output)
{
    public TestRepo Repo => repo;

    public string MachineId => machineId;

    public ITestServer Server => server;

    /// <summary>The copy's full path (once mapped).</summary>
    public string Copy { get; private set; } = "";

    public static readonly TimeSpan Wait = TimeSpan.FromSeconds(90);

    /// <summary>A mapping made before (another backend's driver of it).</summary>
    public void UseCopy(string copy)
    {
        Copy = copy;
    }

    public Task<FolderState> ResolveAsync(FolderResolution resolution)
    {
        return backend.Client.Folders.ResolveAsync(machineId, repo.Folder, resolution);
    }

    /// <summary>The review, then the mapping with these answers; returns the review.</summary>
    public async Task<FolderReview> MapAsync(Func<FolderReview, FolderAnswers> answer)
    {
        var review = Assert.IsType<FolderMapOutcome.Review>(
            await backend.Client.Folders.MapAsync(machineId, repo.Folder, null)).Folder;
        output.WriteLine($"review: repository {review.Repository}, git's rules [{string.Join(' ', review.GitIgnores)}], " +
                         $"own [{string.Join(' ', review.Ignores)}], ignored now [{string.Join(' ', review.IgnoredNow)}], " +
                         $"crlf {review.Crlf}");
        var mapped = Assert.IsType<FolderMapOutcome.Mapped>(
            await backend.Client.Folders.MapAsync(machineId, repo.Folder, answer(review)));
        Copy = mapped.Folder.ServerFolder;
        output.WriteLine($"mapped {repo.Folder} → {Copy}: {mapped.Folder.Activity}");
        return review;
    }

    /// <summary>The mapping's state now.</summary>
    public async Task<FolderState> StateAsync()
    {
        return (await backend.Client.Folders.ListAsync()).Single(state => state.IsOf(machineId, repo.Folder));
    }

    /// <summary>Waits until the state is as wanted; the states seen on the way are logged once each.</summary>
    public async Task<FolderState> UntilAsync(Func<FolderState, bool> wanted, TimeSpan? limit = null)
    {
        var watch = Stopwatch.StartNew();
        string? last = null;
        while (true)
        {
            var state = await StateAsync();
            var brief = $"{state.Activity} {state.Progress} c={state.Conflicts.Count} " +
                        string.Join(";", state.Problems.Select(problem => $"{problem.Kind}:{problem.Detail}"));
            if (brief != last) output.WriteLine($"  +{watch.Elapsed.TotalSeconds:0.0}s {brief}");
            last = brief;
            if (wanted(state)) return state;
            if (watch.Elapsed > (limit ?? Wait)) throw new TimeoutException($"the folder did not come as wanted: {brief}");

            await Task.Delay(250);
        }
    }

    public Task<FolderState> InStepAsync()
    {
        return UntilAsync(state => state.Activity == FolderActivity.InStep);
    }

    /// <summary>A shell script run as the service user in the copy; its stdout.</summary>
    public Task<string> OnServerAsync(string script)
    {
        return server.RunAsync($"cd {Copy} && runuser -u agents-toolkit -- sh -c '{script.Replace("'", "'\\''")}'");
    }

    /// <summary>Git in the copy, as the service user.</summary>
    public Task<string> ServerGitAsync(string arguments)
    {
        return OnServerAsync("git -c core.hooksPath=/dev/null " + arguments);
    }

    public async Task<IReadOnlyList<string>> ServerStatusAsync()
    {
        return (await ServerGitAsync("status --porcelain=v1 -uall")).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    }

    public async Task<bool> ServerHasAsync(string relative)
    {
        return (await OnServerAsync($"test -e '{relative}' && echo yes || echo no")).Trim() == "yes";
    }

    /// <summary>Waits until a condition holds (each try a fresh read).</summary>
    public static async Task<TimeSpan> EventuallyAsync(Func<Task<bool>> condition, TimeSpan limit, string what)
    {
        var watch = Stopwatch.StartNew();
        while (!await condition())
        {
            if (watch.Elapsed > limit) throw new TimeoutException($"{what} did not happen within {limit.TotalSeconds:0} s");

            await Task.Delay(100);
        }

        return watch.Elapsed;
    }

    /// <summary>The history exchanged now (after a flush), as a client's on-demand call.</summary>
    public Task<FolderState> ExchangeAsync()
    {
        return backend.Client.Folders.ExchangeAsync(machineId, repo.Folder);
    }

    /// <summary>The answers a client without the review's screen gives.</summary>
    public static FolderAnswers Defaults(FolderReview review)
    {
        return new FolderAnswers(review.Ignores, review.Crlf is null ? LineEndingChoice.None : LineEndingChoice.Crlf);
    }
}
