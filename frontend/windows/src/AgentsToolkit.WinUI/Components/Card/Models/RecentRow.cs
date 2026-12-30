using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Components.Tips.Helpers;
using AgentsToolkit.WinUI.Components.Tips.Models;

namespace AgentsToolkit.WinUI.Components.Card.Models;

public sealed record RecentRow(string SessionId, string Title, string Details, string Cwd)
{
    public AgentKind Agent { get; init; } = AgentKind.Claude;

    /// <summary>The machine the session ran on (resuming runs there); null = this computer. Calls about it name it.</summary>
    public string? MachineId { get; init; }

    public bool IsLocal => Domain.Config.Machines.MachineIds.IsLocal(MachineId);

    /// <summary>A server's session: the local folder its copy is of (<see cref="Helpers.RecentPlaces" />); null when none.</summary>
    public string? LocalFolder { get; init; }

    /// <summary>
    ///     Where Resume starts the agent: this computer's folder, or for a server's session the local folder its copy is
    ///     of (the launch finds the copy through the mapping); null when no mapping is left.
    /// </summary>
    public string? ResumeFolder => IsLocal ? Cwd : LocalFolder;

    /// <summary>The Codex subscription whose folder holds the thread; resuming runs there.</summary>
    public string? AccountId { get; init; }

    /// <summary>When the session was last active: a pin remembers it.</summary>
    public DateTimeOffset LastActivity { get; init; }

    /// <summary>
    ///     The hover tip: full title, agent, context, prompts, model, last activity, folder (
    ///     <see cref="SessionTooltips" />).
    /// </summary>
    public SessionTip Tip { get; init; } = SessionTip.Empty;

    /// <summary>Pinned to the top of Recent (config <c>pinnedSessions</c>): a pin replaces the history glyph.</summary>
    public bool IsPinned { get; init; }

    public bool IsNotPinned => !IsPinned;

    /// <summary>The session back from the row, for a pin.</summary>
    public RecentSession ToSession()
    {
        return new RecentSession(SessionId, Title, Cwd, LastActivity)
            { Agent = Agent, AccountId = AccountId, MachineId = MachineId };
    }
}