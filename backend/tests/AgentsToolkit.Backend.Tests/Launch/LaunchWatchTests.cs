using System.Collections.Concurrent;
using AgentsToolkit.Backend.Launch;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Protocol.Models;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Backend.Tests.Launch;

public sealed class LaunchWatchTests : IDisposable
{
    private const string Folder = @"C:\Users\user\Projects\site";
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    private readonly ConcurrentQueue<LaunchSettled> _settled = new();
    private readonly LaunchWatch _watch;

    public LaunchWatchTests()
    {
        _watch = Make(TimeSpan.FromMinutes(1));
    }

    public void Dispose()
    {
        _watch.Dispose();
    }

    [Fact]
    public void A_terminal_launch_opens_when_a_runner_of_its_agent_subscription_and_folder_attaches()
    {
        var id = _watch.Watch(Request(), null);

        _watch.RunnerAttached(Runner(AgentKind.Codex, "main", Folder));
        _watch.RunnerAttached(Runner(AgentKind.Claude, "work", Folder));
        Assert.Empty(_settled);

        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", @"c:/users/user/projects/SITE/"));
        Assert.Equal([new LaunchSettled(id, LaunchSettlement.Opened)], _settled);
    }

    [Fact]
    public void A_cancelled_launch_settles_as_dropped_once_and_an_unknown_one_is_not_cancelled()
    {
        var id = _watch.Watch(Request(), null);

        Assert.True(_watch.Cancel(id));
        Assert.False(_watch.Cancel(id));
        Assert.False(_watch.Cancel("0123456789abcdef0123456789abcdef"));
        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));

        Assert.Equal([new LaunchSettled(id, LaunchSettlement.Dropped)], _settled);
    }

    [Fact]
    public void An_ide_launch_opens_only_by_its_launch_id()
    {
        var id = _watch.Watch(Request(), "0123456789abcdef0123456789abcdef");

        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));
        Assert.Empty(_settled);

        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", @"D:\elsewhere", id));
        Assert.Equal([new LaunchSettled("0123456789abcdef0123456789abcdef", LaunchSettlement.Opened)], _settled);
    }

    [Fact]
    public void Launches_of_one_folder_open_oldest_first_and_each_once()
    {
        var first = _watch.Watch(Request(), null);
        var second = _watch.Watch(Request(), null);

        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));
        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));
        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));

        Assert.Equal([first, second], _settled.Select(settled => settled.Launch));
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void A_dropped_ide_launch_settles_as_dropped_and_an_unknown_id_is_ignored()
    {
        var id = _watch.Watch(Request(), "fedcba9876543210fedcba9876543210");

        _watch.Dropped("00000000000000000000000000000000");
        _watch.Dropped(null);
        _watch.Dropped(id);
        _watch.Dropped(id);

        Assert.Equal([new LaunchSettled(id, LaunchSettlement.Dropped)], _settled);
    }

    [Fact]
    public void A_runner_that_attached_just_before_its_launch_was_watched_opens_it_at_once()
    {
        _watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));

        var id = _watch.Watch(Request(), null);
        var later = _watch.Watch(Request(), null);

        Assert.Equal([new LaunchSettled(id, LaunchSettlement.Opened)], _settled);
        Assert.DoesNotContain(_settled, settled => settled.Launch == later);
    }

    [Fact]
    public void A_launch_whose_runner_never_attaches_times_out_once()
    {
        using var watch = Make(TimeSpan.FromMilliseconds(50));
        var id = watch.Watch(Request(), null);

        Assert.True(SpinWait.SpinUntil(() => !_settled.IsEmpty, Wait));
        watch.RunnerAttached(Runner(AgentKind.Claude, "main", Folder));

        Assert.Equal([new LaunchSettled(id, LaunchSettlement.TimedOut)], _settled);
    }

    private LaunchWatch Make(TimeSpan time)
    {
        var watch = new LaunchWatch(HostOs.Windows, TimeProvider.System, NullLogger<LaunchWatch>.Instance, time, time);
        watch.Settled += _settled.Enqueue;
        return watch;
    }

    private static LaunchRequest Request()
    {
        return new LaunchRequest(Folder, "main", null);
    }

    private static RunnerAttach Runner(AgentKind agent, string account, string folder, string? launch = null)
    {
        return new RunnerAttach(1, 100, 101, agent, account, folder, [], DateTimeOffset.UtcNow, Launch: launch);
    }
}
