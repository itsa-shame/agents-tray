using System.Diagnostics;
using AgentsToolkit.MachineHost.Launch;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>Headless runs of a script that stands in for Claude Code.</summary>
public sealed class HeadlessRunsTests : IAsyncLifetime
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(30);

    private readonly string _folder = Directory.CreateTempSubdirectory("at-headless-").FullName;
    private HeadlessRuns _runs;

    public HeadlessRunsTests()
    {
        _runs = Make(Answering());
    }

    public Task InitializeAsync()
    {
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        await _runs.DisposeAsync();
        await TestFolders.DeleteAsync(_folder);
    }

    [Fact]
    public async Task The_prompt_goes_in_and_the_answer_comes_out()
    {
        var started = _runs.Start(Request(), "PING", 0);
        var run = await _runs.GetAsync(started.Id, Wait);

        Assert.Equal(HeadlessState.Running, started.State);
        Assert.Equal((HeadlessState.Done, "PING", "s-1", null), (run.State, run.Answer, run.SessionId, run.Error));
        Assert.NotNull(run.EndedAt);
        Assert.NotNull(_runs.IdleSince);
    }

    [Fact]
    public async Task An_agent_that_ends_without_an_answer_failed_with_its_own_words()
    {
        _runs = Make(Script("echo no login>&2", "echo no login >&2"));

        var run = await _runs.GetAsync(_runs.Start(Request(), "PING", 0).Id, Wait);

        Assert.Equal((HeadlessState.Failed, "no login"), (run.State, run.Error));
    }

    [Fact]
    public async Task An_agent_that_is_not_there_fails_the_run()
    {
        _runs = Make(ProcessStartSpec.Of(Path.Combine(_folder, "nowhere")));

        Assert.Equal(HeadlessState.Failed, (await _runs.GetAsync(_runs.Start(Request(), "PING", 0).Id, Wait)).State);
    }

    [Fact]
    public async Task A_stopped_run_ends_soon_and_keeps_the_backend_no_longer()
    {
        _runs = Make(Hanging());
        var id = _runs.Start(Request(), "PING", 0).Id;
        Assert.Null(_runs.IdleSince);

        var watch = Stopwatch.StartNew();
        var run = await _runs.StopAsync(id);

        Assert.Equal(HeadlessState.Stopped, run.State);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(20));
        Assert.NotNull(_runs.IdleSince);
        Assert.Equal(HeadlessState.Stopped, (await _runs.StopAsync(id)).State);
    }

    [Fact]
    public async Task A_run_over_its_time_is_stopped()
    {
        _runs = Make(Hanging(), new HeadlessLimits { Time = TimeSpan.FromMilliseconds(300) });

        Assert.Equal(HeadlessState.TimedOut, (await _runs.GetAsync(_runs.Start(Request(), "PING", 0).Id, Wait)).State);
    }

    [Fact]
    public void Only_so_many_runs_go_on_at_once()
    {
        _runs = Make(Hanging(), new HeadlessLimits { AtOnce = 1 });
        _runs.Start(Request(), "PING", 0);

        var error = Assert.Throws<BackendException>(() => _runs.Start(Request(), "PING", 0));

        Assert.Contains("Wait for one to end", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Only_so_many_runs_start_in_a_while()
    {
        _runs = Make(Answering(), new HeadlessLimits { InWindow = 1 });
        await _runs.GetAsync(_runs.Start(Request(), "PING", 0).Id, Wait);

        var error = Assert.Throws<BackendException>(() => _runs.Start(Request(), "PING", 0));

        Assert.Contains("Ask the user", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_run_cannot_start_another_one()
    {
        // Every process is a child of the first run's in this test: the callers below it are refused, none before it.
        var agent = 0;
        _runs = Make(Hanging(), parentOf: pid => pid == 4242 ? agent : null);
        _runs.Start(Request(), "PING", 4242);
        while (agent == 0)
        {
            agent = _runs.Processes.FirstOrDefault();
            await Task.Delay(20);
        }

        var error = Assert.Throws<BackendException>(() => _runs.Start(Request(), "PING", 4242));

        Assert.Contains("cannot start another", error.Message, StringComparison.Ordinal);
        _runs.Start(Request(), "PING", 4343);
    }

    [Fact]
    public async Task A_folder_that_is_not_there_and_an_unknown_run_are_refused()
    {
        Assert.Throws<BackendException>(() => _runs.Start(Request() with { Folder = Path.Combine(_folder, "x") }, "PING", 0));
        await Assert.ThrowsAsync<BackendException>(() => _runs.GetAsync("nope", TimeSpan.Zero));
    }

    private static HeadlessRuns Make(ProcessStartSpec agent, HeadlessLimits? limits = null, Func<int, int?>? parentOf = null)
    {
        return new HeadlessRuns(AgentsService.Default(), _ => agent, parentOf ?? (_ => null), TimeProvider.System,
            NullLogger<HeadlessRuns>.Instance, limits);
    }

    private LaunchRequest Request()
    {
        return new LaunchRequest(_folder, "main", null);
    }

    private ProcessStartSpec Answering()
    {
        return Script("set /p line=\r\necho {\"type\":\"result\",\"session_id\":\"s-1\",\"result\":\"%line%\"}",
            "read -r line || true\nprintf '{\"type\":\"result\",\"session_id\":\"s-1\",\"result\":\"%s\"}\\n' \"$line\"");
    }

    private ProcessStartSpec Hanging()
    {
        return Script("ping -n 60 127.0.0.1", "sleep 60");
    }

    private ProcessStartSpec Script(string windows, string unix)
    {
        var name = Guid.NewGuid().ToString("N")[..8];
        if (OperatingSystem.IsWindows())
        {
            var path = Path.Combine(_folder, name + ".cmd");
            File.WriteAllText(path, "@echo off\r\n" + windows + "\r\n");
            return new ProcessStartSpec(path, [], ProcessStartSpec.NoEnvironment, _folder);
        }

        var script = Path.Combine(_folder, name + ".sh");
        File.WriteAllText(script, unix + "\n");
        return new ProcessStartSpec("/bin/sh", [script], ProcessStartSpec.NoEnvironment, _folder);
    }
}
