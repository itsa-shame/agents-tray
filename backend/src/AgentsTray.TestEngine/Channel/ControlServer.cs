using AgentsTray.Core.Instance.Transports;
using AgentsTray.Core.Platform;
using AgentsTray.TestEngine.Storage;
using Microsoft.Extensions.Logging;

namespace AgentsTray.TestEngine.Channel;

/// <summary>
///     Listens for clients on the control folder's channel — the same kind the app's single instance uses: a named pipe
///     on Windows, a Unix socket on macOS and Linux — and serves each in a <see cref="ControlSession" />. Once it listens
///     it announces itself in the control folder (<see cref="EngineAnnouncement" />): the client waits for that file,
///     then connects to the address in it.
/// </summary>
public sealed class ControlServer : IDisposable
{
    public string Address => _transport.Address;

    public const int ProtocolVersion = 1;

    private readonly CommandTable _commands;
    private readonly string _controlDir;
    private readonly ActionJournal _journal;
    private readonly ILogger _logger;
    private readonly CancellationTokenSource _stop = new();
    private readonly IInstanceTransport _transport;
    private IInstanceListener? _listener;

    public ControlServer(string controlDir, CommandTable commands, ActionJournal journal, ILogger logger)
    {
        _controlDir = controlDir;
        _commands = commands;
        _journal = journal;
        _logger = logger;
        Directory.CreateDirectory(controlDir);
        _transport = InstanceTransports.For(Host.Current, controlDir);
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener?.Dispose();
        _stop.Dispose();
    }

    /// <summary>Starts listening and announces the address; the accept loop runs in the background.</summary>
    /// <exception cref="IOException">The address cannot be taken.</exception>
    public void Start()
    {
        _listener = _transport.Listen();
        EngineAnnouncement.Write(_controlDir, ProtocolVersion, _transport.Address, _commands.Methods);
        _ = Task.Run(() => AcceptLoopAsync(_listener, _stop.Token));
        _logger.LogInformation("test engine: listening on {Address}", _transport.Address);
    }

    private async Task AcceptLoopAsync(IInstanceListener listener, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            Stream stream;
            try
            {
                stream = await listener.AcceptAsync(cancellationToken);
            }
            catch (Exception error) when (error is OperationCanceledException or ObjectDisposedException)
            {
                return;
            }
            catch (IOException error)
            {
                _logger.LogWarning(error, "test engine: accepting a client failed");
                continue;
            }

            _ = ServeAsync(stream, cancellationToken);
        }
    }

    private async Task ServeAsync(Stream stream, CancellationToken cancellationToken)
    {
        await using (stream)
        {
            try
            {
                await new ControlSession(stream, _commands, _journal, _logger).RunAsync(cancellationToken);
            }
            catch (Exception error) when (error is IOException or OperationCanceledException or ObjectDisposedException)
            {
                _logger.LogDebug(error, "test engine: a client connection ended");
            }
        }
    }
}
