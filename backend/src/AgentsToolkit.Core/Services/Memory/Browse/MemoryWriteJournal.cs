using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     Which agent, or the user in the memory browser, wrote which version of a page (<c>&lt;data&gt;/memory/writes.jsonl</c>; docs/memory-browser/PLAN.md):
///     the store keeps no author for what is written with its own token, so the CLI that carries an agent's calls to it
///     adds a line per version. Several agents' processes append to the file, each line in one write; a line that does
///     not read is skipped.
/// </summary>
/// <param name="memoryDir"><see cref="Paths.AppPaths.MemoryDir" />.</param>
public sealed class MemoryWriteJournal(string memoryDir)
{
    public const string FileName = "writes.jsonl";

    /// <summary>What stands for the agent in a line of the user's own edit.</summary>
    private const string User = "user";

    /// <summary>How long a line waits for the other writers; one line takes well under a millisecond.</summary>
    private static readonly TimeSpan WriteLimit = TimeSpan.FromSeconds(3);

    /// <summary>The longest pause between two tries; each is random, so that waiting writers do not meet again.</summary>
    private const int MaxPauseMilliseconds = 25;

    private readonly string _file = Path.Combine(memoryDir, FileName);

    /// <summary>Adds a line per write.</summary>
    /// <exception cref="IOException">The file cannot be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file cannot be written.</exception>
    public void Append(IEnumerable<MemoryWrite> writes)
    {
        var text = string.Concat(writes.Select(write => Line(write) + "\n"));
        if (text.Length == 0) return;

        Directory.CreateDirectory(memoryDir);
        var waited = Stopwatch.StartNew();
        while (true)
            try
            {
                // One writer at a time: another agent's line never lands inside this one.
                using var stream = new FileStream(_file, FileMode.Append, FileAccess.Write, FileShare.Read);
                stream.Write(Encoding.UTF8.GetBytes(text));
                return;
            }
            catch (IOException) when (waited.Elapsed < WriteLimit)
            {
                Thread.Sleep(Random.Shared.Next(1, MaxPauseMilliseconds));
            }
    }

    /// <summary>Every recorded write by its version's id; empty when there is no file or it cannot be read.</summary>
    public IReadOnlyDictionary<string, MemoryWrite> Read()
    {
        try
        {
            if (!File.Exists(_file)) return new Dictionary<string, MemoryWrite>();

            return SharedFile.ReadAllText(_file).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(Parse).OfType<MemoryWrite>()
                .GroupBy(write => write.VersionId, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return new Dictionary<string, MemoryWrite>();
        }
    }

    /// <summary>The store was emptied: its versions are gone, and so is who wrote them.</summary>
    public void Forget()
    {
        SharedFile.TryDelete(_file);
    }

    private static string Line(MemoryWrite write)
    {
        var line = new JsonObject
            { ["version"] = write.VersionId, ["agent"] = write.Agent is { } agent ? AgentKinds.Code(agent) : User };
        if (write.AccountId is { } account) line["account"] = account;
        if (write.SessionId is { } session) line["session"] = session;
        return line.ToJsonString();
    }

    private static MemoryWrite? Parse(string line)
    {
        try
        {
            if (JsonNode.Parse(line) is not JsonObject item || Text(item, "version") is not { Length: > 0 } version)
                return null;

            var writer = Text(item, "agent");
            var agent = AgentKinds.Parse(writer);
            return agent is not null || writer == User
                ? new MemoryWrite(version, agent, Text(item, "account"), Text(item, "session"))
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? Text(JsonObject item, string key)
    {
        return item[key] is JsonValue value && value.TryGetValue<string>(out var text) ? text : null;
    }
}
