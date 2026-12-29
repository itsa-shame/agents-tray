using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentsTray.Core.Services.Agents;
using AgentsTray.Core.Services.Launch.Ide;
using AgentsTray.Core.Services.Launch.Run;
using AgentsTray.Domain.Launch;
using AgentsTray.MachineHost.Runners;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Launch;

/// <summary>
///     The sessions agents open for other agents (docs/open-session/PLAN.md): an ordinary launch whose runner, known by the
///     launch's ticket, then pastes the prompt into the agent's input. The prompt waits here, never on a command line or
///     in the log, and is never sent. An attempt an agent's question swallowed is made again; one the agent may still
///     read is not, or the prompt could stand there twice.
/// </summary>
internal sealed class OpenedSessions(
    IAgentsService agents,
    PromptFiles files,
    TimeProvider clock,
    ILogger<OpenedSessions> logger,
    OpenedSessionTimes? times = null)
{
    /// <summary>How many sessions agents may open within <see cref="OpenedSessionTimes.Window" />.</summary>
    public const int MaxSessions = 5;

    private readonly Lock _gate = new();
    private readonly ConcurrentDictionary<string, Pending> _pending = new(StringComparer.Ordinal);
    private readonly OpenedSessionTimes _times = times ?? new OpenedSessionTimes();
    private ImmutableList<DateTimeOffset> _opened = [];

    /// <param name="launch">How a launch starts here; it gets the request with its ticket.</param>
    /// <exception cref="BackendException">The prompt is empty or too long, the limit is reached, or its file failed.</exception>
    public async Task<OpenedSession> OpenAsync(LaunchRequest request, string prompt,
        Func<LaunchRequest, Task<LaunchOutcome>> launch)
    {
        PromptRules.Check(request, prompt);
        var slot = TakeSlot();
        var ticket = IdeLaunchPasses.NewId();
        var input = agents.Find(request.Agent).PromptInput;
        var file = input.Shows(prompt) ? null : WriteFile(ticket, prompt, slot);
        var pending = new Pending(file is null ? prompt : $"Carry out the task in the file {file}",
            input.SecondPasteUnfolds);
        // Before the launch: a fast runner attaches before the launch has answered.
        _pending[ticket] = pending;
        var started = false;
        LaunchOutcome outcome;
        try
        {
            outcome = await launch(request with { Ticket = ticket }).ConfigureAwait(false);
            started = outcome is LaunchOutcome.Started;
        }
        finally
        {
            if (!started) Withdraw(ticket, slot, file);
        }

        if (!started) return new OpenedSession(outcome);

        logger.LogInformation("open session: {Agent}, ticket {Ticket}, prompt of {Length} characters{File}",
            request.Agent, ticket, prompt.Length, file is null ? "" : " in a file");
        _ = ExpireAsync(ticket, pending);
        return new OpenedSession(outcome, await AnswerAsync(pending).ConfigureAwait(false), file);
    }

    /// <summary>A runner attached: when its launch was opened with a prompt, the prompt is typed now.</summary>
    public void RunnerAttached(AttachedRunner runner)
    {
        if (runner.Info.Ticket is { } ticket && _pending.TryRemove(ticket, out var pending))
            _ = Task.Run(() => TypeAsync(runner, ticket, pending));
    }

    private DateTimeOffset TakeSlot()
    {
        lock (_gate)
        {
            var now = clock.GetUtcNow();
            var recent = _opened.RemoveAll(at => now - at >= _times.Window);
            if (recent.Count >= MaxSessions)
                throw new BackendException(BackendErrorCode.Failed,
                    $"Agents have opened {MaxSessions} sessions within {_times.Window.TotalMinutes:0} minutes, the most allowed. Ask the user before opening more.");

            _opened = recent.Add(now);
            return now;
        }
    }

    private void GiveBack(DateTimeOffset slot)
    {
        lock (_gate)
        {
            _opened = _opened.Remove(slot);
        }
    }

    private string WriteFile(string ticket, string prompt, DateTimeOffset slot)
    {
        try
        {
            return files.Write(ticket, prompt, clock.GetUtcNow());
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GiveBack(slot);
            throw new BackendException(BackendErrorCode.Storage, $"The prompt's file was not written: {error.Message}");
        }
    }

    private void Withdraw(string ticket, DateTimeOffset slot, string? file)
    {
        _pending.TryRemove(ticket, out _);
        GiveBack(slot);
        if (file is not null) files.Delete(file);
    }

    private async Task<PromptOutcome> AnswerAsync(Pending pending)
    {
        try
        {
            return await pending.Done.Task.WaitAsync(_times.Answer, clock).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return PromptOutcome.Waiting;
        }
    }

    private async Task ExpireAsync(string ticket, Pending pending)
    {
        await Task.Delay(_times.Open, clock).ConfigureAwait(false);
        if (_pending.TryRemove(KeyValuePair.Create(ticket, pending))) Settle(ticket, pending, PromptOutcome.NotOpened);
    }

    private async Task TypeAsync(AttachedRunner runner, string ticket, Pending pending)
    {
        var outcome = PromptOutcome.NotTyped;
        try
        {
            outcome = runner.Can(RunnerProtocol.CanType)
                ? await TryAsync(runner, pending).ConfigureAwait(false)
                : PromptOutcome.Unsupported;
        }
        catch (Exception error) when (error is BackendException or OperationCanceledException)
        {
            // The session ended, its console failed, or the runner did not answer in time.
            logger.LogWarning("open session: the runner (pid {Runner}) of ticket {Ticket} did not type: {Message}",
                runner.Info.Pid, ticket, error.Message);
        }
        finally
        {
            Settle(ticket, pending, outcome);
        }
    }

    private async Task<PromptOutcome> TryAsync(AttachedRunner runner, Pending pending)
    {
        var until = clock.GetUtcNow() + _times.Try;
        while (true)
        {
            var typed = await runner.TypeAsync(pending.Text, pending.SecondUnfolds).ConfigureAwait(false);
            switch (typed.Outcome)
            {
                case RunnerTyping.Typed:
                    return PromptOutcome.Typed;
                case RunnerTyping.Folded:
                    return PromptOutcome.Folded;
                case RunnerTyping.Unread:
                    return PromptOutcome.NotTyped;
            }

            if (clock.GetUtcNow() >= until) return PromptOutcome.NotTyped;

            await Task.Delay(_times.BetweenTries, clock).ConfigureAwait(false);
        }
    }

    private void Settle(string ticket, Pending pending, PromptOutcome outcome)
    {
        logger.LogInformation("open session: ticket {Ticket}: {Outcome}", ticket, outcome);
        pending.Done.TrySetResult(outcome);
    }

    private sealed class Pending(string text, bool secondUnfolds)
    {
        public string Text => text;

        public bool SecondUnfolds => secondUnfolds;

        public TaskCompletionSource<PromptOutcome> Done { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
