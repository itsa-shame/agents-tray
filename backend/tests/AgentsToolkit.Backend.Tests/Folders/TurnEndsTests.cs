using AgentsToolkit.Backend.Folders;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Tests.Folders;

public sealed class TurnEndsTests
{
    private static ActiveSession Session(int pid, SessionStatus status, string? machine = "build")
    {
        return new ActiveSession(pid, "abc", "title", status, "/home/agents-toolkit/projects/site-0a1b2c3d", "main", null,
            null, null, null, DateTimeOffset.UnixEpoch, 1) { MachineId = machine };
    }

    [Fact]
    public void A_server_s_session_that_was_working_and_is_not_now_ended_its_turn()
    {
        var turns = new TurnEnds();

        Assert.Empty(turns.Ended([Session(1, SessionStatus.Busy), Session(2, SessionStatus.Idle)]));
        var ended = turns.Ended([Session(1, SessionStatus.Idle), Session(2, SessionStatus.Idle)]);

        Assert.Equal([("build", "/home/agents-toolkit/projects/site-0a1b2c3d")], ended);
        Assert.Empty(turns.Ended([Session(1, SessionStatus.Idle)]));
    }

    [Fact]
    public void This_computer_s_sessions_are_not_watched()
    {
        var turns = new TurnEnds();

        turns.Ended([Session(1, SessionStatus.Busy, null)]);

        Assert.Empty(turns.Ended([Session(1, SessionStatus.Idle, null)]));
    }
}
