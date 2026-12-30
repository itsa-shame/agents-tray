using AgentsToolkit.Backend.Rpc;

namespace AgentsToolkit.Backend.Tests.Lifetime;

/// <summary>
///     A desktop's backend stays while a server's setup, update or clean goes on (docs/remote-agents/PLAN.md, R3's open
///     item): a client that quits mid-run does not end the run.
/// </summary>
public sealed class SetupRunLifetimeTests
{
    private static readonly DateTime ClientsGone = new(2026, 12, 11, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void A_running_setup_keeps_the_backend_with_no_client()
    {
        Assert.Null(BackendServer.DesktopIdle(false, ClientsGone, null));
    }

    [Fact]
    public void The_idle_time_counts_from_the_later_of_the_last_client_and_the_last_run()
    {
        var runEnded = ClientsGone.AddMinutes(3);

        Assert.Equal(runEnded, BackendServer.DesktopIdle(false, ClientsGone, runEnded));
        Assert.Equal(ClientsGone, BackendServer.DesktopIdle(false, ClientsGone, DateTime.MinValue));
    }

    [Fact]
    public void A_connected_client_keeps_it_whatever_the_runs()
    {
        Assert.Null(BackendServer.DesktopIdle(true, ClientsGone, DateTime.MinValue));
    }
}
