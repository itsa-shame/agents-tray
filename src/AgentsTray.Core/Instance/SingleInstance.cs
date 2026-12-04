using System.Net.Sockets;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Core.Instance.Transports;

namespace AgentsTray.Core.Instance;

/// <summary>
///     One tray app per user and data folder. The first instance holds an exclusive lock file in the instance folder and
///     listens on the instance channel (<see cref="IInstanceTransport" />): a later start sends "show" (open the card) or
///     "exit" (the installers use it) and quits, and the CLI asks it for a launch's settings (<see cref="InstanceClient" />).
///     Each connection is served on its own, so a client that goes quiet holds up nobody.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string LockName = "app.lock";

    /// <summary>How long a client may take to send its request.</summary>
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(2);

    /// <summary>The pause after the listener failed to take a connection, before it tries again.</summary>
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    private readonly IInstanceListener _listener;
    private readonly FileStream _lock;
    private readonly IInstanceRequests _requests;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(FileStream fileLock, IInstanceListener listener, IInstanceRequests requests)
    {
        _lock = fileLock;
        _listener = listener;
        _requests = requests;
        _ = Task.Run(AcceptLoop);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Dispose();
        _lock.Dispose();
        _stop.Dispose();
    }

    /// <summary>Null when another instance runs.</summary>
    /// <exception cref="IOException">The lock is ours but the channel cannot be listened on.</exception>
    public static SingleInstance? TryAcquire(string directory, IInstanceTransport transport,
        IInstanceRequests requests)
    {
        Directory.CreateDirectory(directory);
        FileStream fileLock;
        try
        {
            fileLock = new FileStream(Path.Combine(directory, LockName), FileMode.OpenOrCreate, FileAccess.ReadWrite,
                FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }

        try
        {
            return new SingleInstance(fileLock, transport.Listen(), requests);
        }
        catch (IOException)
        {
            fileLock.Dispose();
            throw;
        }
    }

    private async Task AcceptLoop()
    {
        while (!_stop.IsCancellationRequested)
        {
            Stream connection;
            try
            {
                connection = await _listener.AcceptAsync(_stop.Token);
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (Exception error) when (error is IOException or SocketException)
            {
                // A client that hung up while connecting, or a pipe instance that could not be made: try again.
                if (!await PauseAsync()) return;

                continue;
            }

            _ = ServeAsync(connection);
        }
    }

    private async Task ServeAsync(Stream connection)
    {
        await using (connection)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_stop.Token);
                timeout.CancelAfter(RequestTimeout);
                var line = await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxRequestBytes,
                    timeout.Token);
                switch (line is null ? null : InstanceProtocol.Decode(line))
                {
                    case MessageRequest request:
                        _requests.Deliver(request.Message);
                        break;
                    case LaunchSettingsRequest request:
                        await InstanceProtocol.WriteLineAsync(connection,
                            LaunchWire.Encode(_requests.Answer(request.Query)), timeout.Token);
                        break;
                }
            }
            catch (Exception error) when (error is IOException or SocketException or OperationCanceledException
                                              or ObjectDisposedException)
            {
                // A client that hung up or went quiet; the CLI reads the database instead.
            }
        }
    }

    private async Task<bool> PauseAsync()
    {
        try
        {
            await Task.Delay(RetryDelay, _stop.Token);
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }
}
