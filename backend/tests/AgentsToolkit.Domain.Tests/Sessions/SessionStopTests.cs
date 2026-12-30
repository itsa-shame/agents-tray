using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Domain.Tests.Sessions;

public class SessionStopTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void A_stop_names_the_session_s_machine_and_process()
    {
        var session = new ActiveSession(41_001, "11111111-2222-4333-8444-555555555551", "Add dark mode",
            SessionStatus.Busy, "/home/user/Projects/site", "main", null, null, null, null, Now, 133_000_000_000);

        var local = SessionStop.Of(session);
        var remote = SessionStop.Of(session with { MachineId = "build-server" });

        Assert.Equal(new SessionStop(41_001, 133_000_000_000, Now, "11111111-2222-4333-8444-555555555551"), local);
        Assert.Null(local.MachineId);
        Assert.Equal("build-server", remote.MachineId);
    }
}
