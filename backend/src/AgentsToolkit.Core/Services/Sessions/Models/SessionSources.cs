using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Core.Services.Sessions.Models;

/// <summary>
///     What the agents' sessions are read with, from the app: its folders (status-line records, launch markers), the
///     machine's processes and how to tell one still runs, a transcript cache shared by every read, and the folders of
///     each agent's subscriptions (asked on every scan, so added ones show up).
/// </summary>
public sealed record SessionSources(
    AppPaths App,
    IProcessLister Processes,
    IProcessProbe Probe,
    HostOs Os,
    TranscriptCache Cache,
    Func<AgentKind, IReadOnlyList<SubscriptionFolder>> Folders)
{
    /// <summary>This machine's processes.</summary>
    public static SessionSources For(AppPaths app, HostOs os, Func<AgentKind, IReadOnlyList<SubscriptionFolder>> folders)
    {
        return new SessionSources(app, new SystemProcessLister(ProcessInspectors.For(os)), ProcessProbes.For(os), os,
            new TranscriptCache(), folders);
    }
}