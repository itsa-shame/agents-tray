using System.Security.Cryptography;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Services.Subscriptions.Models;
using AgentsTray.Protocol;

namespace AgentsTray.MachineHost.Errors;

/// <summary>
///     Core's failures as the API reports them: a <see cref="BackendException" /> with its code and the failure's
///     message (Core's messages carry no secrets). What is not listed here is a bug and goes up as it is.
/// </summary>
public static class BackendErrors
{
    public static T Run<T>(Func<T> call)
    {
        try
        {
            return call();
        }
        catch (Exception error) when (Translate(error) is { } translated)
        {
            throw translated;
        }
    }

    public static void Run(Action call)
    {
        Run(() =>
        {
            call();
            return true;
        });
    }

    public static async Task<T> RunAsync<T>(Func<Task<T>> call)
    {
        try
        {
            return await call().ConfigureAwait(false);
        }
        catch (Exception error) when (Translate(error) is { } translated)
        {
            throw translated;
        }
    }

    public static async Task RunAsync(Func<Task> call)
    {
        await RunAsync(async () =>
        {
            await call().ConfigureAwait(false);
            return true;
        }).ConfigureAwait(false);
    }

    /// <summary>The call on the caller's thread, as a task: its result, or its failure translated (never thrown here).</summary>
    public static Task<T> Now<T>(Func<T> call)
    {
        try
        {
            return Task.FromResult(Run(call));
        }
        catch (Exception error)
        {
            return Task.FromException<T>(error);
        }
    }

    public static Task Now(Action call)
    {
        return Now(() =>
        {
            call();
            return true;
        });
    }

    /// <summary>The call on a thread-pool thread (a scan, a download, a file copy), its failures translated.</summary>
    public static Task<T> OffThread<T>(Func<T> call, CancellationToken cancel = default)
    {
        return RunAsync(() => Task.Run(call, cancel));
    }

    public static BackendException? Translate(Exception error)
    {
        return error switch
        {
            BackendException => null,
            // A server without OpenSSL: the part refused instead of aborting the process.
            MissingLibraryException => new BackendException(BackendErrorCode.Unsupported, error.Message, error),
            TokenProtectionException or CryptographicException or PlatformNotSupportedException =>
                new BackendException(BackendErrorCode.TokenProtection, error.Message, error),
            IOException or UnauthorizedAccessException =>
                new BackendException(BackendErrorCode.Storage, error.Message, error),
            HttpRequestException =>
                new BackendException(BackendErrorCode.Network, error.Message, error),
            TaskCanceledException { CancellationToken.IsCancellationRequested: false } =>
                new BackendException(BackendErrorCode.Network, error.Message, error),
            ArgumentException =>
                new BackendException(BackendErrorCode.InvalidArgument, error.Message, error),
            // A file of the user's or a download that does not read as expected (an agent's settings, a version list).
            FormatException => new BackendException(BackendErrorCode.Failed, error.Message, error),
            // The folder mappings: Mutagen's and git's own messages.
            Core.Services.FolderSync.Models.MutagenException or Core.Services.FolderSync.Models.GitException =>
                new BackendException(BackendErrorCode.Failed, error.Message, error),
            _ => null
        };
    }
}
