using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;

namespace AgentsTray.Core.Instance.Transports;

/// <summary>
///     The instance channel on Windows: a named pipe named after the instance folder, so each data folder (a test's
///     too) has its own. Only the current user may open it, and a client only talks to a pipe the current user made
///     (<see cref="PipeOptions.CurrentUserOnly" />); a pipe of that name made by another process first is refused
///     (<see cref="PipeOptions.FirstPipeInstance" />). The listener keeps one free instance waiting at all times.
/// </summary>
public sealed class NamedPipeTransport(string directory) : IInstanceTransport
{
    public string Name { get; } = NameFor(directory);

    public string Address => PipeFolder + Name;

    private const string PipeFolder = @"\\.\pipe\";
    private const string NamePrefix = "AgentsTray-";

    /// <summary>Bytes of the folder's hash in the name: plenty to tell folders apart.</summary>
    private const int HashBytes = 8;

    private const PipeOptions Options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    /// <summary>How long a client waits for a free instance of a pipe that exists (others are being served).</summary>
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromMilliseconds(500);

    public IInstanceListener Listen()
    {
        try
        {
            return new Listener(this, Create(PipeOptions.FirstPipeInstance));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            throw new IOException($"Could not listen on {Address}: {error.Message}", error);
        }
    }

    public Stream? Connect()
    {
        // Looked up first: connecting waits for a pipe that does not exist yet as long as for a busy one.
        if (!Exists()) return null;

        var pipe = new NamedPipeClientStream(".", Name, PipeDirection.InOut, Options);
        try
        {
            pipe.Connect(ConnectTimeout);
            return pipe;
        }
        catch (Exception error) when (error is TimeoutException or IOException or UnauthorizedAccessException)
        {
            // Gone meanwhile, never free, or made by another user (CurrentUserOnly).
            pipe.Dispose();
            return null;
        }
    }

    /// <summary>The pipe name of a folder: the same for every spelling of its path (Windows paths ignore case).</summary>
    internal static string NameFor(string directory)
    {
        var folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(directory)).ToUpperInvariant();
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(folder));
        return NamePrefix + Convert.ToHexStringLower(hash, 0, HashBytes);
    }

    /// <summary>Whether the pipe exists: listing the pipe folder, unlike opening the pipe, takes none of its instances.</summary>
    private bool Exists()
    {
        try
        {
            return Directory.EnumerateFiles(PipeFolder, Name).Any();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private NamedPipeServerStream Create(PipeOptions extra)
    {
        return new NamedPipeServerStream(Name, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte, Options | extra);
    }

    private sealed class Listener(NamedPipeTransport transport, NamedPipeServerStream first) : IInstanceListener
    {
        private readonly Lock _gate = new();
        private bool _disposed;
        private NamedPipeServerStream? _waiting = first;

        public void Dispose()
        {
            lock (_gate)
            {
                _disposed = true;
                _waiting?.Dispose();
                _waiting = null;
            }
        }

        public async Task<Stream> AcceptAsync(CancellationToken cancellationToken)
        {
            NamedPipeServerStream pipe;
            lock (_gate)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);
                pipe = _waiting ??= transport.Create(PipeOptions.None);
            }

            // Disposing the listener disposes the waiting instance, which ends this wait.
            await pipe.WaitForConnectionAsync(cancellationToken);
            lock (_gate)
            {
                // The next free instance before this client is served, so another never finds them all busy. One
                // that cannot be made now is tried again by the next accept; this client is served either way.
                _waiting = null;
                if (!_disposed) _waiting = TryCreate();
            }

            return pipe;
        }

        private NamedPipeServerStream? TryCreate()
        {
            try
            {
                return transport.Create(PipeOptions.None);
            }
            catch (IOException)
            {
                return null;
            }
        }
    }
}
