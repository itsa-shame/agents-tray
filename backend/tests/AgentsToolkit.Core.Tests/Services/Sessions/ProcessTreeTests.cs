using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class ProcessTreeTests
{
    private static readonly DateTime T0 = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

    private static ProcessNode Node(int pid, int? parent, int minute)
    {
        return new ProcessNode(pid, parent, T0.AddMinutes(minute));
    }

    [Fact]
    public void The_root_comes_first_then_every_descendant()
    {
        // claude (100) -> powershell (200) -> ping (300), conhost (301); an unrelated process (900).
        var processes = new[]
            { Node(100, 1, 0), Node(200, 100, 1), Node(300, 200, 2), Node(301, 200, 2), Node(900, 1, 0) };

        var order = ProcessTree.KillOrder(100, processes);

        Assert.Equal(100, order[0]);
        Assert.Equal([100, 200, 300, 301], order.Order());
    }

    [Fact]
    public void Grandchildren_are_found_after_their_parent_is_listed_anywhere()
    {
        var processes = new[] { Node(300, 200, 2), Node(200, 100, 1), Node(100, 1, 0) };

        Assert.Equal([100, 200, 300], ProcessTree.KillOrder(100, processes).Order());
    }

    [Fact]
    public void A_process_older_than_its_parent_is_a_reused_pid_and_is_left_alone()
    {
        // 500 names 100 as its parent but started before 100: its real parent was an earlier process with that pid.
        var processes = new[] { Node(100, 1, 10), Node(500, 100, 5), Node(200, 100, 11) };

        Assert.Equal([100, 200], ProcessTree.KillOrder(100, processes).Order());
    }

    [Fact]
    public void An_unknown_start_time_still_counts_by_its_parent()
    {
        var processes = new[] { Node(100, 1, 0), new ProcessNode(200, 100, null) };

        Assert.Equal([100, 200], ProcessTree.KillOrder(100, processes).Order());
    }

    [Fact]
    public void A_loop_in_the_parent_ids_does_not_hang()
    {
        var processes = new[] { Node(100, 200, 0), Node(200, 100, 0) };

        Assert.Equal([100, 200], ProcessTree.KillOrder(100, processes).Order());
    }

    [Fact]
    public void The_spared_process_and_what_it_started_are_left_running()
    {
        // The tray (400) was started from a terminal inside the session (100); it started a terminal of its own (401).
        var processes = new[]
            { Node(100, 1, 0), Node(200, 100, 1), Node(400, 200, 2), Node(401, 400, 3), Node(300, 200, 2) };

        Assert.Equal([100, 200, 300], ProcessTree.KillOrder(100, processes, 400).Order());
    }

    [Fact]
    public void A_root_missing_from_the_snapshot_is_still_returned()
    {
        Assert.Equal([42], ProcessTree.KillOrder(42, []));
    }
}