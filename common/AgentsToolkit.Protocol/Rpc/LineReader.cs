namespace AgentsToolkit.Protocol.Rpc;

/// <summary>
///     Reads a stream as lines of UTF-8 ending in <c>\n</c> (a <c>\r</c> before it is dropped), each at most
///     <paramref name="maxBytes" /> long: a longer one ends the stream with an error instead of growing without end.
/// </summary>
public sealed class LineReader(Stream stream, int maxBytes)
{
    private readonly byte[] _buffer = new byte[64 * 1024];
    private int _count;
    private int _start;

    /// <summary>The next line's bytes, or null at the end of the stream.</summary>
    /// <exception cref="InvalidDataException">A line is longer than allowed.</exception>
    public async Task<byte[]?> ReadLineAsync(CancellationToken cancellationToken)
    {
        using var line = new MemoryStream();
        while (true)
        {
            var newline = Array.IndexOf(_buffer, (byte)'\n', _start, _count - _start);
            if (newline >= 0)
            {
                line.Write(_buffer, _start, newline - _start);
                _start = newline + 1;
                if (line.Length > maxBytes)
                    throw new InvalidDataException($"A message is longer than {maxBytes} bytes.");

                return Trimmed(line);
            }

            line.Write(_buffer, _start, _count - _start);
            if (line.Length > maxBytes) throw new InvalidDataException($"A message is longer than {maxBytes} bytes.");

            _start = 0;
            _count = await stream.ReadAsync(_buffer, cancellationToken).ConfigureAwait(false);
            if (_count == 0) return line.Length > 0 ? Trimmed(line) : null;
        }
    }

    private static byte[] Trimmed(MemoryStream line)
    {
        var bytes = line.ToArray();
        return bytes.Length > 0 && bytes[^1] == (byte)'\r' ? bytes[..^1] : bytes;
    }
}
