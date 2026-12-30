using System.ComponentModel;
using System.Diagnostics;
using AgentsToolkit.Protocol;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Client;

/// <summary>
///     The backend's channel as a stream: the one that listens, else (when the options name an executable) a backend
///     started and waited for. Nothing is said on it: <see cref="BackendConnector" /> says hello next, the CLI's
///     <c>relay</c> carries another process's messages over it.
/// </summary>
public static class BackendChannel
{
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(100);

    /// <exception cref="BackendException"><see cref="BackendErrorCode.Unavailable" />: none could be reached.</exception>
    public static async Task<Stream> OpenAsync(BackendClientOptions options, ILogger logger, CancellationToken cancel)
    {
        var transport = LocalTransports.For(options.InstanceDir, BackendProtocol.SocketName);
        var stream = transport.Connect();
        if (stream is null && options.Executable is { } executable)
        {
            Start(executable, options, logger);
            var deadline = DateTime.UtcNow + options.StartTimeout;
            while (stream is null && DateTime.UtcNow < deadline)
            {
                await Task.Delay(PollEvery, cancel).ConfigureAwait(false);
                stream = transport.Connect();
            }
        }

        return stream ?? throw new BackendException(BackendErrorCode.Unavailable,
            $"No backend listens on {transport.Address}.");
    }

    private static void Start(string executable, BackendClientOptions options, ILogger logger)
    {
        if (!File.Exists(executable))
            throw new BackendException(BackendErrorCode.Unavailable, $"The backend is missing: {executable}");

        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory,
            // Pipes this process closes at once: the backend gets none of its standard streams.
            RedirectStandardInput = options.DetachStdio,
            RedirectStandardOutput = options.DetachStdio,
            RedirectStandardError = options.DetachStdio
        };
        foreach (var argument in options.Arguments ?? []) start.ArgumentList.Add(argument);
        try
        {
            using var process = Process.Start(start)
                                ?? throw new BackendException(BackendErrorCode.Unavailable, "The backend did not start.");
            if (options.DetachStdio) LetGo(process);
            logger.LogInformation("backend: started {Executable} (pid {Pid})", executable, process.Id);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException)
        {
            throw new BackendException(BackendErrorCode.Unavailable, $"The backend did not start: {error.Message}",
                error);
        }
    }

    /// <summary>
    ///     Closes this end of the backend's standard streams: its stdin reads the end at once, and what it writes goes
    ///     nowhere. So a backend started by <c>relay</c> keeps no hold on the SSH channel that is relay's stdin and stdout.
    /// </summary>
    private static void LetGo(Process process)
    {
        process.StandardInput.Close();
        process.StandardOutput.Close();
        process.StandardError.Close();
    }
}
