namespace AgentsToolkit.Transport;

/// <summary>
///     A local channel between processes of one user and data folder: a named pipe on Windows, a Unix domain socket on
///     macOS and Linux (<see cref="LocalTransports.For(string, string)" />). The tray app's instance channel (a second
///     start, the test engine) and the backend's channel (its clients) are each one.
/// </summary>
public interface ILocalTransport
{
    /// <summary>Where it listens: the pipe or the socket file, for messages.</summary>
    string Address { get; }

    /// <summary>Starts listening, for the process that holds the folder's lock.</summary>
    /// <exception cref="IOException">The address cannot be taken.</exception>
    ILocalListener Listen();

    /// <summary>A connection; null at once when none listens (it does not wait for one to start).</summary>
    Stream? Connect();
}
