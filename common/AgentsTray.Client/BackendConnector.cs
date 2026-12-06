using System.Diagnostics;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Rpc;
using AgentsTray.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Client;

/// <summary>
///     Opens a connection to the backend: its channel if it listens, else (when the options name an executable) a
///     backend started and waited for; then the hello. A backend of another protocol, or of another build when this
///     client may start one, is told to exit and started again, once.
/// </summary>
public sealed class BackendConnector(BackendClientOptions options, ILogger logger)
{
    private static readonly TimeSpan PollEvery = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan ExitWait = TimeSpan.FromSeconds(5);

    /// <summary>A connection that said hello, with the backend's welcome.</summary>
    /// <exception cref="BackendException"><see cref="BackendErrorCode.Unavailable" />: none could be reached.</exception>
    public async Task<(RpcConnection Connection, BackendWelcome Welcome)> ConnectAsync(RpcHandlers handlers,
        CancellationToken cancel = default)
    {
        for (var attempt = 0;; attempt++)
        {
            var connection = await OpenAsync(handlers, cancel).ConfigureAwait(false);
            BackendWelcome welcome;
            try
            {
                welcome = await connection.CallAsync<BackendWelcome>(BackendProtocol.Hello,
                    new BackendHello(BackendProtocol.Version, options.ClientName, BackendBuild.Current), cancel)
                    .ConfigureAwait(false);
            }
            catch
            {
                await connection.DisposeAsync().ConfigureAwait(false);
                throw;
            }

            var otherBuild = options.Executable is not null && welcome.Build != BackendBuild.Current;
            if (welcome.Protocol == BackendProtocol.Version && !otherBuild) return (connection, welcome);

            logger.LogWarning(
                "backend: it speaks protocol {Theirs} (build {TheirBuild}), this client {Ours} ({OurBuild}); starting it again",
                welcome.Protocol, welcome.Build ?? "?", BackendProtocol.Version, BackendBuild.Current);
            await RetireAsync(connection, LocalTransports.For(options.InstanceDir, BackendProtocol.SocketName))
                .ConfigureAwait(false);
            if (attempt > 0 || options.Executable is null)
                throw new BackendException(BackendErrorCode.Unavailable,
                    $"The backend speaks protocol {welcome.Protocol}, this client {BackendProtocol.Version}.");
        }
    }

    private async Task<RpcConnection> OpenAsync(RpcHandlers handlers, CancellationToken cancel)
    {
        var transport = LocalTransports.For(options.InstanceDir, BackendProtocol.SocketName);
        var stream = transport.Connect();
        if (stream is null && options.Executable is { } executable)
        {
            Start(executable);
            var deadline = DateTime.UtcNow + options.StartTimeout;
            while (stream is null && DateTime.UtcNow < deadline)
            {
                await Task.Delay(PollEvery, cancel).ConfigureAwait(false);
                stream = transport.Connect();
            }
        }

        if (stream is null)
            throw new BackendException(BackendErrorCode.Unavailable, $"No backend listens on {transport.Address}.");

        var connection = new RpcConnection(stream, handlers);
        connection.Start();
        return connection;
    }

    private void Start(string executable)
    {
        if (!File.Exists(executable))
            throw new BackendException(BackendErrorCode.Unavailable, $"The backend is missing: {executable}");

        var start = new ProcessStartInfo(executable)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
        };
        foreach (var argument in options.Arguments ?? []) start.ArgumentList.Add(argument);
        try
        {
            using var process = Process.Start(start)
                                ?? throw new BackendException(BackendErrorCode.Unavailable, "The backend did not start.");
            logger.LogInformation("backend: started {Executable} (pid {Pid})", executable, process.Id);
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            throw new BackendException(BackendErrorCode.Unavailable, $"The backend did not start: {error.Message}",
                error);
        }
    }

    /// <summary>Tells a backend to exit and waits until it has let the channel go.</summary>
    private static async Task RetireAsync(RpcConnection connection, ILocalTransport transport)
    {
        try
        {
            await connection.CallAsync(BackendProtocol.Exit, null).WaitAsync(ExitWait).ConfigureAwait(false);
        }
        catch (Exception error) when (error is BackendException or TimeoutException)
        {
            // Gone already, or it does not answer: the wait below is the same.
        }

        await connection.DisposeAsync().ConfigureAwait(false);
        var deadline = DateTime.UtcNow + ExitWait;
        while (DateTime.UtcNow < deadline)
        {
            await using var still = transport.Connect();
            if (still is null) break;

            await Task.Delay(PollEvery).ConfigureAwait(false);
        }

        // The channel goes before the process and its lock; a new backend started at once would find the lock taken.
        await Task.Delay(ExitWait / 5).ConfigureAwait(false);
    }
}
