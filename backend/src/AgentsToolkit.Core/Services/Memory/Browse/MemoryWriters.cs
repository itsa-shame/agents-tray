using AgentsToolkit.Core.Services.Memory.Connection.Antigravity;
using AgentsToolkit.Core.Services.Memory.Connection.Claude;
using AgentsToolkit.Core.Services.Memory.Connection.Codex;
using AgentsToolkit.Core.Services.Memory.Servers;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>
///     Tells who wrote a version of a page (docs/memory-browser/PLAN.md), from what there is, the surest first: the
///     tray's record of the agents' writes; the session a summary is of; the server whose key wrote it; the page's
///     place, for the tray's import (<c>imported/&lt;agent&gt;/</c>) and the store's own upkeep (<c>_lint/</c>).
/// </summary>
/// <param name="recorded">The agents' writes by version (<see cref="MemoryWriteJournal.Read" />).</param>
/// <param name="owners">The subscription each known session ran under, by the session's id.</param>
/// <param name="serverIds">The servers that have a key of the store.</param>
public sealed class MemoryWriters(
    IReadOnlyDictionary<string, MemoryWrite> recorded,
    IReadOnlyDictionary<string, string> owners,
    IReadOnlyCollection<string> serverIds)
{
    private const string ImportFolder = "imported";
    private const string UpkeepFolder = "_lint";

    /// <param name="versionId">The version asked about.</param>
    /// <param name="author">The store's user who wrote it.</param>
    public MemoryWriter Of(StorePage page, string versionId, string? author)
    {
        if (recorded.TryGetValue(versionId, out var write))
            return write.Agent is null ? new MemoryWriter(MemoryWriterKind.User) : new MemoryWriter(MemoryWriterKind.Agent)
                { Agent = write.Agent, AccountId = write.AccountId, SessionId = write.SessionId };

        var machine = author is null ? null : serverIds.FirstOrDefault(id => MemoryKeys.UserOf(id) == author);
        if (page.SessionId is { } sessionId) return OfSession(page, sessionId, machine);
        if (machine is not null) return new MemoryWriter(MemoryWriterKind.Agent) { MachineId = machine };

        return page.Place.Path.Split('/') switch
        {
            [ImportFolder, var agent, _, ..] when AgentKinds.Parse(agent) is { } kind =>
                new MemoryWriter(MemoryWriterKind.Import) { Agent = kind },
            [UpkeepFolder, ..] => new MemoryWriter(MemoryWriterKind.Store),
            _ => MemoryWriter.Unknown
        };
    }

    /// <summary>
    ///     Who wrote the versions of a session's summary, to be recorded before a person's edit: the store's tool does not
    ///     take the page's marks of the session, so after the edit the page tells it no more. Empty for any other page.
    ///     What is recorded already, or carries a server's user, is told without the marks and left out.
    /// </summary>
    public IReadOnlyList<MemoryWrite> OfSummary(StorePage page, IEnumerable<StoreVersion> versions)
    {
        if (page.SessionId is null) return [];

        return versions.Where(version => !recorded.ContainsKey(version.Id))
            .Select(version => (version.Id, Writer: Of(page, version.Id, version.Author)))
            .Where(version => version.Writer is { Agent: not null, MachineId: null })
            .Select(version => new MemoryWrite(version.Id, version.Writer.Agent, version.Writer.AccountId,
                version.Writer.SessionId))
            .ToList();
    }

    private MemoryWriter OfSession(StorePage page, string sessionId, string? machine)
    {
        return new MemoryWriter(MemoryWriterKind.Agent)
        {
            Agent = AgentOf(page.Agent),
            AccountId = owners.GetValueOrDefault(sessionId),
            SessionId = sessionId,
            MachineId = machine
        };
    }

    /// <summary>The agent of the store's name for it; null for one the tray does not know.</summary>
    private static AgentKind? AgentOf(string? name)
    {
        return name switch
        {
            ClaudeMemoryEntries.Agent => AgentKind.Claude,
            CodexMemoryEntries.Agent => AgentKind.Codex,
            AgyMemoryEntries.Agent => AgentKind.Antigravity,
            _ => null
        };
    }
}
