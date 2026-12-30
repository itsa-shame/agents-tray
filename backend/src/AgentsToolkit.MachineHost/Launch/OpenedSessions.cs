using System.Collections.Concurrent;
using System.Collections.Immutable;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Launch.Ide;
using AgentsToolkit.Core.Services.Launch.Run;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.MachineHost.Launch;

/// <summary>
///     The sessions agents open for other agents (docs/open-session/PLAN.md): an ordinary launch whose runner, known by the
///     launch's ticket, then pastes the prompt into the agent's input, and sends it when the caller asked and may. The
///     prompt waits here, never on a command line or in the log. An attempt an agent's question swallowed is made again;
///     one the agent may still read is not, or the prompt could stand there twice.
/// </summary>
public sealed class OpenedSessions(
    IAgentsService agents,
    PromptFiles files,
    TimeProvider clock,
    ILogger<OpenedSessions> logger,
    OpenedSessionTimes? times = null)
{
    /// <summary>How many sessions agents may open within <see cref="OpenedSessionTimes.Window" />.</summary>
    public const int MaxSessions = 5;

    /// <summary>How long a session can be asked about.</summary>
    private static readonly TimeSpan Kept = TimeSpan.FromHours(1);

    private readonly Lock _gate = new();
    /// <summary>The prompts that wait for their runner, by the launch's ticket.</summary>
    private readonly ConcurrentDictionary<string, Pending> _pending = new(StringComparer.Ordinal);

    /// <summary>Every session opened within <see cref="Kept" />, for <see cref="PromptAsync" />.</summary>
    private readonly ConcurrentDictionary<string, Pending> _sessions = new(StringComparer.Ordinal);
    private readonly OpenedSessionTimes _times = times ?? new OpenedSessionTimes();
    private ImmutableList<DateTimeOffset> _opened = [];

    /// <summary>A prompt that did not get into its input: the user can still copy it.</summary>
    public event Action<UntypedPrompt>? PromptNotTyped;

    /// <summary>
    ///     Opens the session and answers at once with its ticket; what became of the prompt tells
    ///     <see cref="PromptAsync" />.
    /// </summary>
    /// <param name="send">Send the prompt once it stands in the input.</param>
    /// <param name="open">How a launch starts here; it gets the request with its ticket.</param>
    /// <exception cref="BackendException">The prompt is empty or too long, the limit is reached, or its file failed.</exception>
    public async Task<OpenedSession> OpenAsync(LaunchRequest request, string prompt, bool send, SessionOpener open)
    {
        PromptRules.Check(request, prompt);
        var slot = TakeSlot();
        var ticket = IdeLaunchPasses.NewId();
        var input = agents.Find(request.Agent).PromptInput;
        var file = input.Shows(prompt) ? null : WriteFile(ticket, prompt, slot);
        var pending = new Pending(file is null ? prompt : $"Carry out the task in the file {file}",
            input.SecondPasteUnfolds, send, clock.GetUtcNow(),
            new UntypedPrompt(request.Agent, request.AccountId, request.Folder, PromptOutcome.NotTyped, prompt));
        // Before the launch: a fast runner attaches before the launch has answered.
        _pending[ticket] = pending;
        Keep(ticket, pending);
        var started = false;
        LaunchOutcome outcome;
        try
        {
            outcome = await open(request with { Ticket = ticket }).ConfigureAwait(false);
            started = outcome is LaunchOutcome.Started;
        }
        finally
        {
            if (!started) Withdraw(ticket, slot, file);
        }

        if (!started) return new OpenedSession(outcome);

        logger.LogInformation("open session: {Agent}, ticket {Ticket}, prompt of {Length} characters{File}{Send}",
            request.Agent, ticket, prompt.Length, file is null ? "" : " in a file", send ? ", to be sent" : "");
        _ = ExpireAsync(ticket, pending);
        return new OpenedSession(outcome, PromptOutcome.Waiting, file) { Ticket = ticket };
    }

    /// <summary>What became of the prompt; <see cref="PromptOutcome.Waiting" /> when that takes longer than a call may.</summary>
    /// <exception cref="BackendException">No session of that ticket was opened lately.</exception>
    public Task<PromptOutcome> PromptAsync(string ticket)
    {
        return _sessions.TryGetValue(ticket, out var pending)
            ? AnswerAsync(pending)
            : throw new BackendException(BackendErrorCode.InvalidArgument, $"No session {ticket} was opened here.");
    }

    /// <summary>A runner attached: when its launch was opened with a prompt, the prompt is typed now.</summary>
    public void RunnerAttached(AttachedRunner runner)
    {
        if (runner.Info.Ticket is { } ticket && _pending.TryRemove(ticket, out var pending))
            _ = Task.Run(() => TypeAsync(runner, ticket, pending));
    }

    private void Keep(string ticket, Pending pending)
    {
        foreach (var (old, session) in _sessions)
            if (clock.GetUtcNow() - session.OpenedAt > Kept)
                _sessions.TryRemove(old, out _);
        _sessions[ticket] = pending;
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
        _sessions.TryRemove(ticket, out _);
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
            var typed = await runner.TypeAsync(pending.Text, pending.SecondUnfolds, pending.Send).ConfigureAwait(false);
            switch (typed.Outcome)
            {
                case RunnerTyping.Typed:
                    return PromptOutcome.Typed;
                case RunnerTyping.Folded:
                    return PromptOutcome.Folded;
                case RunnerTyping.Sent:
                    return PromptOutcome.Sent;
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
        if (outcome is PromptOutcome.NotTyped or PromptOutcome.NotOpened or PromptOutcome.Unsupported)
            PromptNotTyped?.Invoke(pending.Untyped with { Outcome = outcome });
    }

    private sealed class Pending(string text, bool secondUnfolds, bool send, DateTimeOffset openedAt,
        UntypedPrompt untyped)
    {
        public DateTimeOffset OpenedAt => openedAt;

        /// <summary>What the clients are told when the prompt does not get in.</summary>
        public UntypedPrompt Untyped => untyped;

        public string Text => text;

        public bool SecondUnfolds => secondUnfolds;

        public bool Send => send;

        public TaskCompletionSource<PromptOutcome> Done { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
