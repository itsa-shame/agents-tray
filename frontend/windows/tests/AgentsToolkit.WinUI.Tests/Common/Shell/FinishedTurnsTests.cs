using AgentsToolkit.Domain.Sessions;
using AgentsToolkit.WinUI.Common.Shell;

namespace AgentsToolkit.WinUI.Tests.Common.Shell;

public class FinishedTurnsTests
{
    private static ActiveSession Session(int pid, SessionStatus status, string? machine = null)
    {
        return new ActiveSession(pid, "s-" + pid, "Site", status, "/p", "main", null, null, null, null,
            DateTimeOffset.UnixEpoch, null) { MachineId = machine };
    }

    [Fact]
    public void A_turn_that_ended_counts_until_the_user_looks()
    {
        var turns = FinishedTurns.None.Next([Session(1, SessionStatus.Busy), Session(2, SessionStatus.Idle)], false);
        Assert.Equal(0, turns.Count);

        turns = turns.Next([Session(1, SessionStatus.Idle), Session(2, SessionStatus.Idle)], false);
        Assert.Equal(1, turns.Count);

        turns = turns.Next([Session(1, SessionStatus.Idle), Session(2, SessionStatus.Idle)], false);
        Assert.Equal(1, turns.Count);

        turns = turns.Next([Session(1, SessionStatus.Idle), Session(2, SessionStatus.Idle)], true);
        Assert.Equal(0, turns.Count);
        Assert.Equal(0, turns.Next([Session(1, SessionStatus.Idle)], false).Count);
    }

    [Theory]
    [InlineData(SessionStatus.Busy)]
    [InlineData(SessionStatus.Waiting)]
    public void The_next_turn_takes_the_mark_away(SessionStatus status)
    {
        var turns = FinishedTurns.None.Next([Session(1, SessionStatus.Busy)], false)
            .Next([Session(1, SessionStatus.Idle)], false);

        Assert.Equal(0, turns.Next([Session(1, status)], false).Count);
    }

    [Fact]
    public void A_session_that_ended_leaves_no_mark()
    {
        var turns = FinishedTurns.None.Next([Session(1, SessionStatus.Busy), Session(2, SessionStatus.Busy)], false)
            .Next([Session(2, SessionStatus.Idle)], false);

        Assert.Equal(1, turns.Count);
        Assert.Equal(0, turns.Next([], false).Count);
    }

    [Fact]
    public void A_turn_that_ended_under_the_open_card_was_seen()
    {
        var turns = FinishedTurns.None.Next([Session(1, SessionStatus.Busy)], true)
            .Next([Session(1, SessionStatus.Idle)], true);

        Assert.Equal(0, turns.Count);
        Assert.Equal(0, turns.Next([Session(1, SessionStatus.Idle)], false).Count);
    }

    [Fact]
    public void The_same_process_number_on_a_server_is_another_session()
    {
        var turns = FinishedTurns.None.Next([Session(1, SessionStatus.Busy, "build")], false);

        Assert.Equal(0, turns.Next([Session(1, SessionStatus.Idle)], false).Count);
        Assert.Equal(1, turns.Next([Session(1, SessionStatus.Idle, "build")], false).Count);
    }
}
