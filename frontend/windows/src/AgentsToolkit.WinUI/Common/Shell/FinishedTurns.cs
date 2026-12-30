using System.Collections.Immutable;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     The sessions whose turn ended since the user last looked at the card: the tray icon's green lamp. Fed with every
///     scan; the next turn of the session, its end or the opened card takes it off.
/// </summary>
public sealed class FinishedTurns
{
    public static readonly FinishedTurns None = new([], []);

    private readonly ImmutableHashSet<(string? Machine, int Pid)> _finished;
    private readonly ImmutableHashSet<(string? Machine, int Pid)> _working;

    private FinishedTurns(ImmutableHashSet<(string? Machine, int Pid)> finished,
        ImmutableHashSet<(string? Machine, int Pid)> working)
    {
        _finished = finished;
        _working = working;
    }

    public int Count => _finished.Count;

    /// <param name="seen">The card is open: whatever ended, the user sees it.</param>
    public FinishedTurns Next(IReadOnlyList<ActiveSession> sessions, bool seen)
    {
        var working = Keys(sessions, SessionStatus.Busy);
        return new FinishedTurns(
            seen ? [] : _finished.Union(_working).Intersect(Keys(sessions, SessionStatus.Idle)), working);
    }

    private static ImmutableHashSet<(string? Machine, int Pid)> Keys(IReadOnlyList<ActiveSession> sessions,
        SessionStatus status)
    {
        return sessions.Where(session => session.Status == status)
            .Select(session => (session.MachineId, session.Pid))
            .ToImmutableHashSet();
    }
}
