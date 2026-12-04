namespace AgentsTray.Core.Instance;

/// <summary>
///     The channel between the running tray app and the processes started after it (a second start, the CLI), one per
///     user and data folder: a named pipe on Windows, a Unix domain socket on macOS and Linux
///     (<see cref="InstanceTransports.For" />). A connection carries one request and at most one answer
///     (<see cref="InstanceProtocol" />).
/// </summary>
public interface IInstanceTransport
{
    /// <summary>Where it listens: the pipe or the socket file, for messages.</summary>
    string Address { get; }

    /// <summary>Starts listening, for the app (which holds the instance lock).</summary>
    /// <exception cref="IOException">The address cannot be taken.</exception>
    IInstanceListener Listen();

    /// <summary>A connection to the app; null at once when none listens (it does not wait for one to start).</summary>
    Stream? Connect();
}

/// <summary>The app's end of the channel.</summary>
public interface IInstanceListener : IDisposable
{
    Task<Stream> AcceptAsync(CancellationToken cancellationToken);
}
