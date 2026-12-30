using System.Diagnostics;
using System.Runtime.Versioning;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Domain.Sessions;
using Xunit.Abstractions;
using ServerMachine = AgentsToolkit.Domain.Config.Machines.Machine;

namespace AgentsToolkit.Remote.IntegrationTests;

/// <summary>
///     Starts agents on a test server through the local backend's API and runs the terminal the backend would have opened
///     (its local runner) in a pseudo console; reads the server's side through its scan and, as the service user, tmux.
/// </summary>
[SupportedOSPlatform("windows")]
internal sealed class SessionDriver(TestBackend backend, ITestServer server, ServerMachine machine, string folder,
    ITestOutputHelper output)
{
    public const string Socket = AgentStandIns.Home + "/.local/share/AgentsToolkit/tmux/sessions";

    public ServerMachine Machine => machine;

    public TestBackend Backend => backend;

    /// <summary>A new Claude agent on the server, in the test's local folder.</summary>
    public LaunchRequest Request => new(folder, AccountsState.MainId, null) { MachineId = machine.Id };

    private static readonly SessionsQuery Quick = new(false, 0, 0);
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(60);

    /// <summary>A new agent there, its terminal here; once the agent's prompt shows and the card has the session, attached.</summary>
    public async Task<LocalTerminal> LaunchAsync()
    {
        var watch = Stopwatch.StartNew();
        var terminal = await OpenLaunchAsync(Request);
        Assert.True(await terminal.Console.WaitForAsync("stand-in claude in", Wait), terminal.Console.Text);
        var session = await UntilAsync(terminal.Launch, s => !s.IsDetached, Wait);
        Assert.StartsWith(AgentStandIns.Home + "/projects/site-", session.Cwd, StringComparison.Ordinal);
        output.WriteLine($"launch {terminal.Launch}: pid {session.Pid} in {session.Cwd} after {watch.ElapsedMilliseconds} ms");
        return terminal;
    }

    /// <summary>The launch's terminal here, its runner in a pseudo console (whatever the agent shows).</summary>
    public Task<LocalTerminal> OpenLaunchAsync(LaunchRequest request)
    {
        return OpenAsync(() => LaunchMappedAsync(request));
    }

    /// <summary>
    ///     The launch as a client without the review's screen makes it (R6): a folder without a copy there is mapped with
    ///     the review's own proposal (CRLF kept as it is), then launched again, which waits for the first pass.
    /// </summary>
    public async Task<LaunchOutcome> LaunchMappedAsync(LaunchRequest request)
    {
        var outcome = await backend.Client.Launch.LaunchAsync(request);
        if (outcome is not LaunchOutcome.FolderNotMapped { Review: var review }) return outcome;

        var answers = new Domain.Folders.FolderAnswers(review.Ignores,
            review.Crlf is null ? Domain.Config.Machines.LineEndingChoice.None : Domain.Config.Machines.LineEndingChoice.Crlf);
        Assert.IsType<Domain.Folders.FolderMapOutcome.Mapped>(
            await backend.Client.Folders.MapAsync(review.MachineId, review.LocalFolder, answers));
        return await backend.Client.Launch.LaunchAsync(request);
    }

    /// <summary>
    ///     A terminal attached again to a session the scan does not show (an agent that is not signed in writes no
    ///     session file): the runner's command as <c>sessions.attach</c> would open it, with the pass the backend would
    ///     write.
    /// </summary>
    public LocalTerminal AttachByLaunch(string launch, LaunchRequest request)
    {
        new Core.Services.Launch.Ide.IdeLaunchPasses(new Core.Paths.AppPaths(backend.DataDir))
            .WritePass(launch, DateTimeOffset.UtcNow);
        string[] command =
        [
            TestBackend.Cli, "run", "--agent", Domain.Agents.AgentKinds.Code(request.Agent), "--account", request.AccountId,
            "--machine", machine.Id, "--launch", launch
        ];
        var console = PseudoConsole.Start(WindowsCommandLine.Of(command), folder, backend.CliEnvironment);
        return new LocalTerminal(this, console, launch);
    }

    /// <summary>A terminal attached again to the detached session of <paramref name="gone" />: the same screen shows.</summary>
    public async Task<LocalTerminal> AttachAgainAsync(LocalTerminal gone)
    {
        var session = await UntilAsync(gone.Launch, s => s.IsDetached, Wait);
        var terminal = await OpenAsync(() => backend.Client.Sessions.AttachAsync(machine.Id, session.Pid));
        Assert.Equal(gone.Launch, terminal.Launch);
        Assert.True(await terminal.Console.WaitForAsync("you said: " + gone.Typed, Wait), terminal.Console.Text);
        await UntilAsync(terminal.Launch, s => !s.IsDetached && s.Pid == session.Pid, Wait);
        return terminal;
    }

    /// <summary>Scans until the server's session of <paramref name="launch" /> is as <paramref name="wanted" /> says.</summary>
    public async Task<ActiveSession> UntilAsync(string launch, Func<ActiveSession, bool> wanted, TimeSpan limit)
    {
        var watch = Stopwatch.StartNew();
        while (true)
        {
            var scan = await backend.Client.Sessions.ScanAsync(Quick);
            if (scan.Sessions.FirstOrDefault(s => s.MachineId == machine.Id && s.Launch == launch) is { } session &&
                wanted(session))
                return session;

            if (watch.Elapsed > limit) throw new TimeoutException($"session {launch} did not come as wanted");

            await Task.Delay(300);
        }
    }

    /// <summary>Scans until the server's session of <paramref name="launch" /> is gone.</summary>
    public async Task UntilGoneAsync(string launch)
    {
        var watch = Stopwatch.StartNew();
        while ((await backend.Client.Sessions.ScanAsync(Quick)).Sessions.Any(s => s.Launch == launch))
        {
            if (watch.Elapsed > Wait) throw new TimeoutException($"session {launch} did not go");

            await Task.Delay(300);
        }
    }

    public async Task<bool> AgentRunsAsync(int pid)
    {
        return (await server.RunAsync($"test -d /proc/{pid} && echo yes || echo no")).Trim() == "yes";
    }

    public async Task<bool> TmuxHasAsync(string launch)
    {
        return (await server.RunAsync(
            $"runuser -u agents-toolkit -- tmux -S {Socket} has-session -t ={launch} 2>/dev/null && echo yes || echo no"))
            .Trim() == "yes";
    }

    /// <summary>The session's screen as tmux has it.</summary>
    public Task<string> ScreenAsync(string launch)
    {
        return server.RunAsync($"runuser -u agents-toolkit -- tmux -S {Socket} capture-pane -p -t ={launch}:");
    }

    /// <summary>The call that opens a terminal here, then that terminal's runner in a pseudo console.</summary>
    private async Task<LocalTerminal> OpenAsync(Func<Task<LaunchOutcome>> open)
    {
        var before = backend.Terminals.Count;
        var started = Assert.IsType<LaunchOutcome.Started>(await open());
        var terminal = Assert.Single(backend.Terminals.Skip(before));
        output.WriteLine("terminal: " + terminal.FileName + " " + string.Join(' ', terminal.Arguments));
        var (command, at) = RunnerOf(terminal);
        Assert.Contains("--machine", command);
        var console = PseudoConsole.Start(WindowsCommandLine.Of(command), at, backend.CliEnvironment);
        return new LocalTerminal(this, console, started.LaunchId!);
    }

    /// <summary>The CLI's run in a recorded Windows Terminal command, and the folder the tab opens in.</summary>
    private static (IReadOnlyList<string> Command, string Folder) RunnerOf(ProcessStartSpec terminal)
    {
        var words = terminal.Arguments.ToList();
        var cli = words.FindIndex(word => word.Equals(TestBackend.Cli, StringComparison.OrdinalIgnoreCase));
        var folder = words.IndexOf("-d");
        if (cli < 0 || folder < 0) throw new InvalidOperationException("no runner in " + string.Join(' ', words));

        return (words.Skip(cli).ToList(), words[folder + 1]);
    }
}
