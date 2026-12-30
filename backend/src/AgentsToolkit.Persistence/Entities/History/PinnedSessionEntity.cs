using AgentsToolkit.Domain;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Persistence.Entities.Machines;

namespace AgentsToolkit.Persistence.Entities.History;

/// <summary>
///     pinned_sessions: a session pinned to the top of Recent, the latest pin at <see cref="Position" /> 0, by machine and
///     session (schema 5). No foreign key to accounts: a pin outlives its subscription.
/// </summary>
internal sealed class PinnedSessionEntity : IPositionedEntity
{
    public string MachineId { get; set; } = Domain.Config.Machines.MachineIds.Local;

    public required string SessionId { get; set; }

    public int Position { get; set; }

    public required string Agent { get; set; }

    public string? AccountId { get; set; }

    public required string Title { get; set; }

    public required string Folder { get; set; }

    public DateTimeOffset LastActivity { get; set; }

    /// <summary>
    ///     The pin; null for a bad session id, agent or folder. A bad subscription id reads as none (the main
    ///     subscription), a long title is cut.
    /// </summary>
    public PinnedSession? ToPinnedSession()
    {
        if (!Ids.IsSessionId(SessionId) || AgentKinds.Parse(Agent) is not { } agent ||
            ValueChecks.FullPath(Folder) is not { } folder || !MachineColumn.TryRead(MachineId, out var machine))
            return null;

        var title = Title.Length > PinnedSession.MaxTitleLength ? Title[..PinnedSession.MaxTitleLength] : Title;
        return new PinnedSession(SessionId, agent, Ids.IsAccountId(AccountId) ? AccountId : null, title, folder,
            LastActivity) { MachineId = machine };
    }

    public static PinnedSessionEntity From(PinnedSession pin)
    {
        return new PinnedSessionEntity
        {
            MachineId = MachineColumn.Of(pin.MachineId),
            SessionId = pin.Id,
            Agent = AgentKinds.Code(pin.Agent),
            AccountId = pin.AccountId,
            Title = pin.Title,
            Folder = pin.Cwd,
            LastActivity = pin.LastActivity
        };
    }
}
