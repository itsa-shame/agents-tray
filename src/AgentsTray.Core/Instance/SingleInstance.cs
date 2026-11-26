using System.Net.Sockets;
using System.Text;

namespace AgentsTray.Core.Instance;

public enum InstanceMessage
{
    Show,
    Exit,
}

/// <summary>
/// One tray app per user. The first instance holds an exclusive lock file and listens on a Unix
/// domain socket next to it (AF_UNIX works on Windows 10 1803+, macOS and Linux); a later start
/// sends "show" (open the card) or "exit" (the installers use it) and quits.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private const string LockName = "app.lock";
    private const string SocketName = "app.sock";
    private const int MaxMessageBytes = 16;

    private readonly FileStream _lock;
    private readonly Socket _listener;
    private readonly string _socketPath;
    private readonly CancellationTokenSource _stop = new();

    private SingleInstance(FileStream fileLock, Socket listener, string socketPath, Action<InstanceMessage> onMessage)
    {
        _lock = fileLock;
        _listener = listener;
        _socketPath = socketPath;
        _ = Task.Run(() => AcceptLoop(onMessage));
    }

    /// <summary>Null when another instance runs. <paramref name="onMessage"/> is called on a thread-pool thread.</summary>
    public static SingleInstance? TryAcquire(string directory, Action<InstanceMessage> onMessage)
    {
        Directory.CreateDirectory(directory);
        FileStream fileLock;
        try
        {
            fileLock = new FileStream(Path.Combine(directory, LockName), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException)
        {
            return null;
        }

        var socketPath = Path.Combine(directory, SocketName);
        try
        {
            // The lock is ours, so a socket file left by a crashed instance is stale.
            File.Delete(socketPath);
            var listener = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            listener.Bind(new UnixDomainSocketEndPoint(socketPath));
            listener.Listen(4);
            return new SingleInstance(fileLock, listener, socketPath, onMessage);
        }
        catch (Exception error) when (error is SocketException or IOException or UnauthorizedAccessException)
        {
            fileLock.Dispose();
            throw new IOException($"Could not listen on {socketPath}: {error.Message}", error);
        }
    }

    /// <summary>Tells the running instance something; false when none answers.</summary>
    public static bool Signal(string directory, InstanceMessage message)
    {
        var socketPath = Path.Combine(directory, SocketName);
        if (!File.Exists(socketPath))
        {
            return false;
        }

        try
        {
            using var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
            socket.Connect(new UnixDomainSocketEndPoint(socketPath));
            socket.Send(Encoding.ASCII.GetBytes(Encode(message) + "\n"));
            socket.Shutdown(SocketShutdown.Both);
            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        _stop.Cancel();
        _listener.Dispose();
        try
        {
            File.Delete(_socketPath);
        }
        catch (IOException)
        {
            // The next instance deletes it.
        }

        _lock.Dispose();
        _stop.Dispose();
    }

    internal static string Encode(InstanceMessage message) => message == InstanceMessage.Exit ? "exit" : "show";

    internal static InstanceMessage? Decode(string text) => text.Trim() switch
    {
        "show" => InstanceMessage.Show,
        "exit" => InstanceMessage.Exit,
        _ => null,
    };

    private async Task AcceptLoop(Action<InstanceMessage> onMessage)
    {
        var buffer = new byte[MaxMessageBytes];
        while (!_stop.IsCancellationRequested)
        {
            try
            {
                using var client = await _listener.AcceptAsync(_stop.Token);
                var read = await client.ReceiveAsync(buffer, SocketFlags.None, _stop.Token);
                if (Decode(Encoding.ASCII.GetString(buffer, 0, read)) is { } message)
                {
                    onMessage(message);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            catch (SocketException)
            {
                // A client that hung up early; keep listening.
            }
        }
    }
}
