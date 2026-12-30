using System.Buffers.Binary;
using AgentsToolkit.Core.Services.Memory.Browse;
using AgentsToolkit.Domain.Agents;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Bridge;

/// <summary>
///     Records the pages one agent's process writes into the shared memory: what <see cref="MemoryWriteWatch" /> finds in
///     the lines goes into the tray's <see cref="MemoryWriteJournal" />.
/// </summary>
internal sealed class MemoryWriteRecorder(
    MemoryWriteJournal journal,
    AgentKind agent,
    string? accountId,
    string? sessionId,
    ILogger logger)
{
    /// <summary>How old a version may be and still be the one just written.</summary>
    private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(1);

    private readonly MemoryWriteWatch _watch = new();

    public void Asked(string line)
    {
        _watch.Asked(line);
    }

    /// <summary>Recorded before the agent gets the answer; a failure is logged and stays here.</summary>
    public void Answered(string line)
    {
        var versions = _watch.Answered(line).Where(IsNew).ToList();
        if (versions.Count == 0) return;

        try
        {
            journal.Append(versions.Select(version => new MemoryWrite(version, agent, accountId, sessionId)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning("memory-bridge: who wrote {Versions} was not recorded: {Message}",
                string.Join(", ", versions), error.Message);
        }
    }

    /// <summary>
    ///     A write of the text a page has already makes no version: the store answers with the present one, which is
    ///     its own writer's. An id of the store's (a version 7 UUID) begins with its time in milliseconds.
    /// </summary>
    private static bool IsNew(string version)
    {
        if (!Guid.TryParse(version, out var id) || id.Version != 7) return true;

        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, true, out _);
        var made = DateTimeOffset.FromUnixTimeMilliseconds(BinaryPrimitives.ReadInt64BigEndian(bytes) >> 16);
        return DateTimeOffset.UtcNow - made < Fresh;
    }
}
