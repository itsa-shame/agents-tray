using System.Collections.Concurrent;
using System.ComponentModel;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Abstractions;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Models;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Domain.Processes;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     The agents run without a terminal for other agents (docs/open-session/PLAN.md, step 5). A run is the subscription's
///     launch with its configuration, so it may do what that allows and nothing more: nobody answers a question there. The
///     backend stays while a run goes on; its runs end with it. A run may start none of its own: a caller below one of
///     the runs' processes is refused.
/// </summary>
/// <param name="plan">The interactive launch of a request, as <c>run</c> would start it.</param>
/// <param name="parentOf">A process's parent; null when it is gone.</param>
public sealed class HeadlessRuns(
    IAgentsService agents,
    Func<LaunchRequest, ProcessStartSpec> plan,
    Func<int, int?> parentOf,
    TimeProvider clock,
    ILogger<HeadlessRuns> logger,
    HeadlessLimits? limits = null) : IAsyncDisposable
{
    /// <summary>How far up a caller's process a run is looked for.</summary>
    private const int MaxDepth = 12;

    private readonly Lock _gate = new();
    private readonly HeadlessLimits _limits = limits ?? new HeadlessLimits();
    private readonly ConcurrentDictionary<string, Entry> _runs = new(StringComparer.Ordinal);
    private DateTime _idleSince = DateTime.MinValue;

    /// <summary>When the last run ended; null while one goes on.</summary>
    public DateTime? IdleSince => _runs.Values.Any(entry => entry.IsRunning) ? null : _idleSince;

    /// <summary>The agents' processes of the runs that go on.</summary>
    internal IReadOnlyList<int> Processes => Going.Select(run => run.Pid).ToList();

    /// <summary>The runs that go on and whose agent has started.</summary>
    public IReadOnlyList<GoingRun> Going =>
        _runs.Values.Where(entry => entry is { IsRunning: true, Pid: not null })
            .Select(entry => new GoingRun(entry.Run, entry.Pid!.Value, entry.Prompt)).ToList();

    public async ValueTask DisposeAsync()
    {
        var running = _runs.Values.Where(entry => entry.IsRunning).ToList();
        foreach (var entry in running) entry.Stop();
        await Task.WhenAll(running.Select(entry => entry.Ended)).ConfigureAwait(false);
    }

    /// <param name="caller">The process that asks (an agent's MCP server); 0 when it is not told.</param>
    /// <exception cref="BackendException">The prompt or the caller is refused, a limit is reached, or the agent cannot start.</exception>
    public HeadlessRun Start(LaunchRequest request, string prompt, int caller)
    {
        Validate(request, prompt);
        if (RunOf(caller) is not null)
            throw new BackendException(BackendErrorCode.InvalidArgument,
                "A headless run cannot start another one. Do the work in this run.");

        var headless = agents.Find(request.Agent).Headless;
        var spec = PlanFor(request);
        spec = spec with { Arguments = headless.Arguments(spec.Arguments) };
        Entry entry;
        lock (_gate)
        {
            CheckLimits();
            entry = new Entry(new HeadlessRun(IdeLaunchPasses.NewId(), request.Agent, request.AccountId, request.Folder,
                clock.GetUtcNow(), HeadlessState.Running), prompt, new CancellationTokenSource(_limits.Time, clock));
            _runs[entry.Run.Id] = entry;
        }

        logger.LogInformation("headless: {Id}: {Agent} on {Account} in {Folder}, prompt of {Length} characters",
            entry.Run.Id, request.Agent, request.AccountId, request.Folder, prompt.Length);
        entry.Ended = Task.Run(() => RunAsync(entry, headless, spec, headless.Input(prompt)));
        return entry.Run;
    }

    /// <summary>The run now, or as it is once it ended when that is within <paramref name="wait" />.</summary>
    /// <exception cref="BackendException">No such run.</exception>
    public async Task<HeadlessRun> GetAsync(string id, TimeSpan wait)
    {
        var entry = Find(id);
        if (wait > TimeSpan.Zero)
            await Task.WhenAny(entry.Ended, Task.Delay(wait, clock)).ConfigureAwait(false);
        return entry.Run;
    }

    /// <exception cref="BackendException">No such run.</exception>
    public async Task<HeadlessRun> StopAsync(string id)
    {
        var entry = Find(id);
        entry.Stop();
        await entry.Ended.ConfigureAwait(false);
        return entry.Run;
    }

    private Entry Find(string id)
    {
        return _runs.TryGetValue(id, out var entry)
            ? entry
            : throw new BackendException(BackendErrorCode.InvalidArgument, $"There is no headless run {id}.");
    }

    private static void Validate(LaunchRequest request, string prompt)
    {
        PromptRules.Check(request, prompt);
        if (request.ResumeSessionId is not null)
            throw new BackendException(BackendErrorCode.InvalidArgument, "A headless run starts a new session.");
        if (!Directory.Exists(request.Folder))
            throw new BackendException(BackendErrorCode.InvalidArgument, $"The folder {request.Folder} does not exist.");
    }

    private ProcessStartSpec PlanFor(LaunchRequest request)
    {
        try
        {
            return plan(request);
        }
        catch (Exception error) when (error is RunRefusedException or ArgumentException)
        {
            throw new BackendException(BackendErrorCode.Failed, error.Message);
        }
    }

    /// <summary>Called under the gate; drops what was kept long enough on the way.</summary>
    private void CheckLimits()
    {
        var now = clock.GetUtcNow();
        foreach (var (id, old) in _runs)
            if (old.Run.EndedAt is { } ended && now - ended > _limits.Kept)
                _runs.TryRemove(id, out _);
        if (_runs.Values.Count(entry => entry.IsRunning) >= _limits.AtOnce)
            throw new BackendException(BackendErrorCode.Failed,
                $"{_limits.AtOnce} headless runs go on already, the most at once. Wait for one to end.");
        if (_runs.Values.Count(entry => now - entry.Run.StartedAt < _limits.Window) >= _limits.InWindow)
            throw new BackendException(BackendErrorCode.Failed,
                $"Agents have started {_limits.InWindow} headless runs within {_limits.Window.TotalMinutes:0} minutes, the most allowed. Ask the user before starting more.");
    }

    /// <summary>The run whose agent is <paramref name="pid" /> or started it; null when none did.</summary>
    public string? RunOf(int pid)
    {
        var going = Going;
        int? current = pid;
        for (var depth = 0; going.Count > 0 && depth < MaxDepth && current is > 0; depth++)
        {
            if (going.FirstOrDefault(run => run.Pid == current.Value) is { } run) return run.Run.Id;

            current = parentOf(current.Value);
        }

        return null;
    }

    private async Task RunAsync(Entry entry, IAgentHeadless headless, ProcessStartSpec spec, string input)
    {
        HeadlessRun ended;
        try
        {
            var output = await HeadlessProcess.RunAsync(spec, input, pid => entry.Pid = pid, entry.Token)
                .ConfigureAwait(false);
            ended = Read(entry.Run, headless.Read(output.Output), output);
        }
        catch (OperationCanceledException)
        {
            ended = entry.StopAsked
                ? entry.Run with { State = HeadlessState.Stopped, Error = "The run was stopped." }
                : entry.Run with
                {
                    State = HeadlessState.TimedOut,
                    Error = $"The run took longer than {_limits.Time.TotalMinutes:0} minutes and was stopped."
                };
        }
        catch (Exception error) when (error is Win32Exception or IOException or InvalidDataException
                                          or InvalidOperationException)
        {
            logger.LogError(error, "headless: {Id} failed", entry.Run.Id);
            ended = entry.Run with { State = HeadlessState.Failed, Error = error.Message };
        }

        _idleSince = DateTime.UtcNow;
        entry.Run = ended with { EndedAt = clock.GetUtcNow() };
        logger.LogInformation("headless: {Id}: {State}, session {Session}", ended.Id, ended.State, ended.SessionId ?? "?");
    }

    private static HeadlessRun Read(HeadlessRun run, HeadlessAnswer answer,
        HeadlessOutput output)
    {
        if (answer.Text is { } text)
            return run with { State = HeadlessState.Done, SessionId = answer.SessionId, Answer = text };

        var error = answer.Error is { Length: > 0 } told ? told
            : output.ErrorTail.Length > 0 ? output.ErrorTail
            : $"The agent ended with code {output.ExitCode} and no answer.";
        return run with { State = HeadlessState.Failed, SessionId = answer.SessionId, Error = error };
    }

    private sealed class Entry(HeadlessRun run, string prompt, CancellationTokenSource stop)
    {
        public string Prompt => prompt;

        public HeadlessRun Run { get => Volatile.Read(ref _run); set => Volatile.Write(ref _run, value); }

        public bool IsRunning => Run.State == HeadlessState.Running;

        public bool StopAsked { get; private set; }

        public CancellationToken Token => stop.Token;

        public int? Pid { get; set; }

        public Task Ended { get; set; } = Task.CompletedTask;

        private HeadlessRun _run = run;

        public void Stop()
        {
            if (!IsRunning) return;

            StopAsked = true;
            stop.Cancel();
        }
    }
}
