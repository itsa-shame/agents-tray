namespace AgentsToolkit.WinUI.TestEngine.Services.Shell;

/// <summary>
///     Answers the app waits for while the engine drives it (a folder for the picker, a chord for shortcut recording, a
///     button for a dialog): a request waits until the client answers; an answer that comes first waits for the next
///     request. Safe from any thread.
/// </summary>
public sealed class PendingAnswers<T>
{
    /// <summary>What the oldest open request is about (for <c>pending</c> queries), or null when none waits.</summary>
    public object? Waiting
    {
        get
        {
            lock (_gate)
            {
                return _waiting.Count > 0 ? _waiting.Peek().About : null;
            }
        }
    }

    private readonly Lock _gate = new();
    private readonly Queue<T> _queued = new();
    private readonly Queue<(TaskCompletionSource<T> Answer, object About)> _waiting = new();

    /// <summary>Waits for the client's answer to a request described by <paramref name="about" />.</summary>
    public Task<T> RequestAsync(object about)
    {
        lock (_gate)
        {
            if (_queued.TryDequeue(out var early)) return Task.FromResult(early);

            var answer = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            _waiting.Enqueue((answer, about));
            return answer.Task;
        }
    }

    /// <summary>Answers the oldest open request; with none open, keeps the answer for the next. True when one was open.</summary>
    public bool Answer(T value)
    {
        lock (_gate)
        {
            if (_waiting.TryDequeue(out var open))
            {
                open.Answer.TrySetResult(value);
                return true;
            }

            _queued.Enqueue(value);
            return false;
        }
    }

    /// <summary>Ends every open request with <paramref name="value" /> (a cancelled recording, the engine stopping).</summary>
    public void CancelAll(T value)
    {
        lock (_gate)
        {
            while (_waiting.TryDequeue(out var open)) open.Answer.TrySetResult(value);
        }
    }
}
