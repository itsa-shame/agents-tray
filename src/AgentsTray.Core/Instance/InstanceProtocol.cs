using System.Text;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Instance;

/// <summary>
///     What goes over the instance channel: one request line from the client, then for some requests one answer line;
///     UTF-8, each ended by '\n'. <c>show</c> and <c>exit</c> are the words every version sent (a second start, the
///     installers) and get no answer; <c>launch {json}</c> asks for a launch's settings and gets one JSON line
///     (<see cref="LaunchWire" />). A changed format takes a new word: an app that does not know a word closes the
///     connection without a word, and the CLI then reads the database.
/// </summary>
internal static class InstanceProtocol
{
    public const int MaxRequestBytes = 4 * 1024;

    public const int MaxAnswerBytes = 256 * 1024;

    private const string ShowWord = "show";
    private const string ExitWord = "exit";
    private const string LaunchWord = "launch";
    private const int ChunkBytes = 4 * 1024;

    public static string Encode(InstanceMessage message)
    {
        return message == InstanceMessage.Exit ? ExitWord : ShowWord;
    }

    public static string Encode(LaunchQuery query)
    {
        return LaunchWord + " " + LaunchWire.Encode(query);
    }

    /// <summary>The request on a line; null for anything else.</summary>
    public static InstanceRequest? Decode(string line)
    {
        var text = line.Trim();
        var space = text.IndexOf(' ');
        var word = space < 0 ? text : text[..space];
        return word switch
        {
            ShowWord when space < 0 => new MessageRequest(InstanceMessage.Show),
            ExitWord when space < 0 => new MessageRequest(InstanceMessage.Exit),
            LaunchWord when space > 0 && LaunchWire.DecodeQuery(text[(space + 1)..]) is { } query =>
                new LaunchSettingsRequest(query),
            _ => null
        };
    }

    /// <summary>
    ///     The next line, without its '\n'; at the end of the stream, what came before it (empty when nothing did). Null
    ///     when it is longer than <paramref name="maxBytes" />.
    /// </summary>
    public static async Task<string?> ReadLineAsync(Stream stream, int maxBytes, CancellationToken cancellationToken)
    {
        var chunk = new byte[ChunkBytes];
        using var line = new MemoryStream();
        while (true)
        {
            var read = await stream.ReadAsync(chunk, cancellationToken);
            if (read == 0) break;

            var end = Array.IndexOf(chunk, (byte)'\n', 0, read);
            line.Write(chunk, 0, end < 0 ? read : end);
            if (line.Length > maxBytes) return null;
            if (end >= 0) break;
        }

        return Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length);
    }

    public static async Task WriteLineAsync(Stream stream, string line, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(Bytes(line), cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    public static void WriteLine(Stream stream, string line)
    {
        stream.Write(Bytes(line));
        stream.Flush();
    }

    private static byte[] Bytes(string line)
    {
        return Encoding.UTF8.GetBytes(line + "\n");
    }
}

internal abstract record InstanceRequest;

internal sealed record MessageRequest(InstanceMessage Message) : InstanceRequest;

internal sealed record LaunchSettingsRequest(LaunchQuery Query) : InstanceRequest;
