using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.MachineHost.Launch;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Launch;

/// <summary>The headless runs among a scan's sessions.</summary>
public sealed class HeadlessSessionsTests : IAsyncLifetime
{
    private const int Child = 987_654;

    private readonly string _folder = Directory.CreateTempSubdirectory("at-headless-rows-").FullName;
    private readonly HeadlessRuns _runs;
    private int _agent;

    public HeadlessSessionsTests()
    {
        _runs = new HeadlessRuns(AgentsService.Default(), _ => Hanging(), pid => pid == Child ? _agent : null,
            TimeProvider.System, NullLogger<HeadlessRuns>.Instance);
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
    public async Task A_run_the_agent_s_files_do_not_tell_of_gets_a_row_with_the_prompt_s_first_line()
    {
        var run = await StartAsync("  Review the cache\nand say what is wrong");

        var row = Assert.Single(HeadlessSessions.In(Scan(), _runs).Sessions);

        Assert.Equal((_agent, run.Id, "Review the cache", _folder), (row.Pid, row.SessionId, row.Title, row.Cwd));
        Assert.Equal((AgentKind.Codex, "codex", SessionStatus.Busy), (row.Agent, row.AccountId, row.Status));
        Assert.True(row.IsHeadless);
    }

    [Fact]
    public async Task A_session_below_the_run_s_process_is_marked_instead_and_the_others_stay()
    {
        await StartAsync("PING");

        var scan = HeadlessSessions.In(Scan(Session(Child), Session(1234)), _runs);

        Assert.Equal([(Child, true), (1234, false)], scan.Sessions.Select(session => (session.Pid, session.IsHeadless)));
        Assert.Null(scan.Sessions[1].Headless);
    }

    [Fact]
    public async Task A_run_that_ended_is_not_shown()
    {
        await _runs.StopAsync((await StartAsync("PING")).Id);

        Assert.Empty(HeadlessSessions.In(Scan(), _runs).Sessions);
        Assert.Null(_runs.RunOf(_agent));
    }

    private async Task<HeadlessRun> StartAsync(string prompt)
    {
        var run = _runs.Start(new LaunchRequest(_folder, "codex", null, AgentKind.Codex), prompt, 0);
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (_runs.Going.Count == 0 && DateTime.UtcNow < deadline) await Task.Delay(20);
        _agent = Assert.Single(_runs.Going).Pid;
        return run;
    }

    private static SessionsSnapshot Scan(params ActiveSession[] sessions)
    {
        return new SessionsSnapshot(sessions, null, new Dictionary<string, AccountUsage>(), null, [], [], false,
            DateTimeOffset.UnixEpoch);
    }

    private static ActiveSession Session(int pid)
    {
        return new ActiveSession(pid, "s-" + pid, "Site", SessionStatus.Idle, "/p", "main", null, null, null, null,
            DateTimeOffset.UnixEpoch, null);
    }

    private ProcessStartSpec Hanging()
    {
        // A script, which takes the agent's own arguments that a run adds.
        var windows = OperatingSystem.IsWindows();
        var script = Path.Combine(_folder, windows ? "agent.cmd" : "agent.sh");
        File.WriteAllText(script, windows ? "@ping -n 60 127.0.0.1 >nul" : "sleep 60");
        return new ProcessStartSpec(windows ? script : "/bin/sh", windows ? [] : [script], ProcessStartSpec.NoEnvironment,
            _folder);
    }
}
