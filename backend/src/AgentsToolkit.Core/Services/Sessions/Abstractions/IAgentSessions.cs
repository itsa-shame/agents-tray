using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Services.Sessions.Abstractions;

/// <summary>
///     What an agent brings to the card: its live sessions with the limits they report (one scan), its finished sessions,
///     the folders it was started in, and the records it leaves to prune. Made by the agent over the app's
///     <see cref="SessionSources" /> (<see cref="Agents.Abstractions.IAgent.CreateSessions" />).
/// </summary>
public interface IAgentSessions
{
    /// <summary>
    ///     Whether the agent is scanned while its executable is not found: Claude's session files are read without
    ///     listing processes, and a session may run from a claude the search does not find.
    /// </summary>
    bool ScannedWhenNotInstalled { get; }

    AgentScan Scan(DateTimeOffset now);

    /// <summary>The newest finished sessions not in <paramref name="excludeIds" />, from what the scan read where it can.</summary>
    IReadOnlyList<RecentSession> Recent(AgentScan scan, IReadOnlySet<string> excludeIds, int max);

    /// <summary>Every finished session not in <paramref name="excludeIds" />, newest first, at most <paramref name="max" />.</summary>
    IReadOnlyList<RecentSession> History(IReadOnlySet<string> excludeIds, int max);

    /// <summary>
    ///     The subscription each session on this computer ran under, by the session's id: whose folder holds its file. By
    ///     the files' names alone, so it costs a listing of the folders; empty for an agent whose files name no session.
    /// </summary>
    IReadOnlyDictionary<string, string> Owners();

    /// <summary>The folders the agent was started in lately, newest first (Claude's prompt history); existing ones only.</summary>
    IReadOnlyList<string> RecentFolders(int max);

    /// <summary>Drops records older than <paramref name="retention" /> and others left by ended processes; how many.</summary>
    int Prune(TimeSpan retention, DateTimeOffset now);
}