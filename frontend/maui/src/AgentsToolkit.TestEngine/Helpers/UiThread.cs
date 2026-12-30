using AgentsToolkit.TestEngine.Services.Models;

namespace AgentsToolkit.TestEngine.Helpers;

/// <summary>
///     Runs the engine's work on the UI thread through the application's dispatcher, which every head has (the GTK4
///     backend has no MainThread helper).
/// </summary>
public static class UiThread
{
    public static Task<T> RunAsync<T>(Func<T> work)
    {
        return Dispatcher().DispatchAsync(work);
    }

    public static Task<T> RunAsync<T>(Func<Task<T>> work)
    {
        return Dispatcher().DispatchAsync(work);
    }

    public static Task RunAsync(Action work)
    {
        return Dispatcher().DispatchAsync(work);
    }

    private static IDispatcher Dispatcher()
    {
        return Application.Current?.Dispatcher
               ?? throw new EngineException(RpcErrorCodes.WrongState, "The app has not started its UI yet.");
    }
}
