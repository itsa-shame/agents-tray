namespace AgentsToolkit.Cli.Relay;

/// <summary>
///     Copies bytes both ways between two ends until either side closes: ssh's stdin into the backend's channel, the
///     channel into ssh's stdout, each chunk flushed at once (a JSON-RPC line must not wait in a buffer). Nothing is read
///     or changed on the way: relay carries the backend's protocol as it is.
/// </summary>
internal static class ByteRelay
{
    private const int BufferBytes = 64 * 1024;

    /// <summary>Which side closed first; the other direction is abandoned (the caller closes both ends).</summary>
    /// <param name="input">What arrives for the backend (relay's stdin).</param>
    /// <param name="output">Where the backend's bytes go (relay's stdout).</param>
    /// <param name="backend">The backend's channel.</param>
    public static async Task<RelayEnd> RunAsync(Stream input, Stream output, Stream backend, CancellationToken cancel)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var up = CopyAsync(input, backend, stop.Token);
        var down = CopyAsync(backend, output, stop.Token);
        var first = await Task.WhenAny(up, down).ConfigureAwait(false);
        await stop.CancelAsync().ConfigureAwait(false);
        return first == up ? RelayEnd.Input : RelayEnd.Backend;
    }

    /// <summary>Until the source ends, fails, or the relay stops; a failure counts as an end.</summary>
    private static async Task CopyAsync(Stream source, Stream target, CancellationToken cancel)
    {
        var buffer = new byte[BufferBytes];
        try
        {
            int read;
            while ((read = await source.ReadAsync(buffer, cancel).ConfigureAwait(false)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
                await target.FlushAsync(cancel).ConfigureAwait(false);
            }
        }
        catch (Exception error) when (error is IOException or ObjectDisposedException or OperationCanceledException)
        {
            // The other end went: the relay is over either way.
        }
    }
}
