using AgentsToolkit.WinUI.TestEngine.Services.Models;
using Microsoft.UI.Dispatching;

namespace AgentsToolkit.WinUI.TestEngine.Helpers;

/// <summary>Runs the engine's work on the app's UI thread through its dispatcher queue (set when the app starts).</summary>
public static class UiThread
{
    private static DispatcherQueue? _queue;

    public static void Attach(DispatcherQueue queue)
    {
        _queue = queue;
    }

    public static Task<T> RunAsync<T>(Func<T> work)
    {
        var queue = Queue();
        if (queue.HasThreadAccess) return Task.FromResult(work());

        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(queue, done, () => done.TrySetResult(work()));
        return done.Task;
    }

    public static Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        var queue = Queue();
        if (queue.HasThreadAccess) return work();

        var done = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        Enqueue(queue, done, async () => done.TrySetResult(await work()));
        return done.Task;
    }

    public static Task RunAsync(Action work)
    {
        return RunAsync(() =>
        {
            work();
            return true;
        });
    }

    private static void Enqueue<T>(DispatcherQueue queue, TaskCompletionSource<T> done, Action work)
    {
        var queued = queue.TryEnqueue(() =>
        {
            try
            {
                work();
            }
            catch (Exception error)
            {
                done.TrySetException(error);
            }
        });
        if (!queued) done.TrySetException(new EngineException(RpcErrorCodes.WrongState, "The app's UI thread is gone."));
    }

    private static void Enqueue<T>(DispatcherQueue queue, TaskCompletionSource<T> done, Func<Task> work)
    {
        var queued = queue.TryEnqueue(async () =>
        {
            try
            {
                await work();
            }
            catch (Exception error)
            {
                done.TrySetException(error);
            }
        });
        if (!queued) done.TrySetException(new EngineException(RpcErrorCodes.WrongState, "The app's UI thread is gone."));
    }

    private static DispatcherQueue Queue()
    {
        return _queue ?? throw new EngineException(RpcErrorCodes.WrongState, "The app has not started its UI yet.");
    }
}
