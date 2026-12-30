using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Memory.Browse;

/// <summary>A write into the shared memory as the tray recorded it (<see cref="MemoryWriteJournal" />).</summary>
/// <param name="VersionId">The store's id of the version the write made.</param>
/// <param name="Agent">The agent that wrote; null: the user, in the tray's memory browser.</param>
/// <param name="AccountId">The subscription the agent ran under.</param>
/// <param name="SessionId">The agent's session, where the agent tells it.</param>
public sealed record MemoryWrite(string VersionId, AgentKind? Agent, string? AccountId, string? SessionId);
