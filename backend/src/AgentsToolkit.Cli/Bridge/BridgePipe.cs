using System.Text;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Bridge;

/// <summary>
///     Carries the lines between an agent and the store's MCP bridge both ways, byte for byte, and shows each to the
///     recorder. The agent closing its input ends the bridge's; the bridge closing its output ends the command.
/// </summary>
internal static class BridgePipe
{
    private const byte NewLine = (byte)'\n';
    private const int BufferSize = 16 * 1024;

    /// <param name="input">From the agent.</param>
    /// <param name="output">To the agent.</param>
    /// <param name="bridgeInput">To the bridge; closed when the agent's input ends.</param>
    /// <param name="bridgeOutput">From the bridge.</param>
    public static async Task RunAsync(Stream input, Stream output, Stream bridgeInput, Stream bridgeOutput,
        MemoryWriteRecorder recorder, ILogger logger)
    {
        var asking = AskAsync();
        await CopyAsync(bridgeOutput, output, recorder.Answered);
        // The agent may keep its side open after the bridge ended: that copy is not waited for.
        if (asking.IsCompleted) await asking;
        return;

        async Task AskAsync()
        {
            try
            {
                await CopyAsync(input, bridgeInput, recorder.Asked);
            }
            catch (IOException error)
            {
                logger.LogDebug("memory-bridge: the bridge's input ended: {Message}", error.Message);
            }
            finally
            {
                await CloseAsync(bridgeInput);
            }
        }
    }

    private static async Task CopyAsync(Stream from, Stream to, Action<string> seen)
    {
        var buffer = new byte[BufferSize];
        using var line = new MemoryStream();
        while (await from.ReadAsync(buffer) is > 0 and var read)
        {
            var rest = buffer.AsMemory(0, read);
            while (rest.Span.IndexOf(NewLine) is >= 0 and var at)
            {
                line.Write(rest.Span[..(at + 1)]);
                await PassAsync();
                rest = rest[(at + 1)..];
            }

            line.Write(rest.Span);
        }

        // A last line without its break.
        if (line.Length > 0) await PassAsync();
        return;

        async Task PassAsync()
        {
            var bytes = line.ToArray();
            line.SetLength(0);
            seen(Encoding.UTF8.GetString(bytes));
            await to.WriteAsync(bytes);
            await to.FlushAsync();
        }
    }

    private static async Task CloseAsync(Stream stream)
    {
        try
        {
            await stream.DisposeAsync();
        }
        catch (IOException)
        {
            // The bridge is gone already.
        }
    }
}
