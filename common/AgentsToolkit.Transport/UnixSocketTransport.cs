using System.Net.Sockets;

namespace AgentsToolkit.Transport;

/// <summary>
///     A local channel on macOS and Linux: a Unix domain socket file in a folder. Only its owner reaches it: the folder
///     is made 0700 and the socket 0600. AF_UNIX works on Windows 10 1803+ as well; the app uses a named
///     pipe there (<see cref="NamedPipeTransport" />), the tests use both.
/// </summary>
public sealed class UnixSocketTransport(string directory, string socketName = UnixSocketTransport.DefaultSocketName)
    : ILocalTransport
{
    public string Address { get; } = Path.Combine(directory, socketName);

    /// <summary>The tray app's instance channel.</summary>
    public const string DefaultSocketName = "app.sock";

    private const int Backlog = 8;

    private const UnixFileMode OwnerOnlyFolder =
        UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

    private const UnixFileMode OwnerOnlyFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    public ILocalListener Listen()
    {
        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            Directory.CreateDirectory(directory);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(directory, OwnerOnlyFolder);

            // The listener holds the folder's lock, so a socket file left by one that crashed is stale.
            File.Delete(Address);
            socket.Bind(new UnixDomainSocketEndPoint(Address));
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(Address, OwnerOnlyFile);

            socket.Listen(Backlog);
            return new Listener(socket, Address);
        }
        catch (Exception error) when (error is SocketException or IOException or UnauthorizedAccessException)
        {
            socket.Dispose();
            throw new IOException($"Could not listen on {Address}: {error.Message}", error);
        }
    }

    public Stream? Connect()
    {
        if (!File.Exists(Address)) return null;

        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            socket.Connect(new UnixDomainSocketEndPoint(Address));
            return new NetworkStream(socket, true);
        }
        catch (SocketException)
        {
            // Refused: the socket file of an app that crashed.
            socket.Dispose();
            return null;
        }
    }

    private sealed class Listener(Socket socket, string path) : ILocalListener
    {
        public void Dispose()
        {
            socket.Dispose();
            try
            {
                File.Delete(path);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                // The next app deletes it.
            }
        }

        public async Task<Stream> AcceptAsync(CancellationToken cancellationToken)
        {
            var client = await socket.AcceptAsync(cancellationToken);
            return new NetworkStream(client, true);
        }
    }
}
