using AgentsToolkit.Cli.Runner;

namespace AgentsToolkit.Cli.Tests.Runner;

public sealed class SessionProcessesTests
{
    // The job: runner 10, cmd 11 (npm's shim), node 12 (the session), shell 13, an orphan 14 (its parent gone),
    // the tray 20 started from the shell, its backend 21 and the backend's child 22.
    private static readonly int[] Members = [10, 11, 12, 13, 14, 20, 21, 22];

    private static readonly Dictionary<int, int> Parents = new()
        { [11] = 10, [12] = 11, [13] = 12, [14] = 99, [20] = 13, [21] = 20, [22] = 21 };

    [Fact]
    public void The_backend_is_spared_with_everything_below_it()
    {
        var spared = SessionProcesses.Spared(Members, 21, ParentOf);

        Assert.Equal([21, 22], spared.Order());
    }

    [Fact]
    public void A_backend_outside_the_session_spares_nothing()
    {
        Assert.Empty(SessionProcesses.Spared(Members, 500, ParentOf));
    }

    [Fact]
    public void The_session_ends_first_then_the_rest_but_the_runner_and_the_spared()
    {
        var order = SessionProcesses.StopOrder(Members, 12, 10, new HashSet<int> { 21, 22 });

        Assert.Equal([12, 11, 13, 14, 20], order);
    }

    [Fact]
    public void A_session_process_gone_already_leaves_the_rest()
    {
        var order = SessionProcesses.StopOrder([10, 13, 14], 12, 10, new HashSet<int>());

        Assert.Equal([13, 14], order);
    }

    [Fact]
    public void A_job_with_the_runner_alone_has_nothing_to_end()
    {
        Assert.Empty(SessionProcesses.StopOrder([10], 12, 10, new HashSet<int>()));
    }

    private static int? ParentOf(int pid)
    {
        return Parents.TryGetValue(pid, out var parent) ? parent : null;
    }
}
