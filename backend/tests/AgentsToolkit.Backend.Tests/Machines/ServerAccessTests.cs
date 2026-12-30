using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Machines;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Backend.Tests.Machines;

/// <summary>What each server may have, by the launches it was given for (docs/server-access/PLAN.md, decision 6).</summary>
public sealed class ServerAccessTests : IDisposable
{
    private const string Build = "build";

    private static readonly ServerAccessAnswer Docs = new(["docs"], false, false, false);

    private static readonly ServerAccessAnswer Memory = ServerAccessAnswer.Nothing with { Memory = true };

    private readonly SteppedTime _time = new();
    private readonly string _root = Path.Combine(Path.GetTempPath(), "at-access-" + Guid.NewGuid().ToString("N"));

    private string File => Path.Combine(_root, "server-access.json");

    public void Dispose()
    {
        if (Directory.Exists(_root)) Directory.Delete(_root, true);
    }

    [Fact]
    public void A_server_has_what_its_running_launches_were_given_together()
    {
        var access = new ServerAccess(null, _time);
        access.Give(Build, "a", Docs);
        access.Give(Build, "b", Memory);

        Assert.Equal(new ServerAccessAnswer(["docs"], false, true, false), access.Of(Build));
        Assert.Equal(ServerAccessAnswer.Nothing, access.Of("other"));
        Assert.Equal(Memory, access.LastOf(Build));
    }

    [Fact]
    public void What_a_launch_was_given_goes_once_its_session_ended()
    {
        var access = new ServerAccess(null, _time);
        var changes = 0;
        access.Changed += (_, _) => changes++;
        access.Give(Build, "a", Docs);
        access.Give(Build, "b", Memory);
        Observe(access, "a", "b");

        _time.Step(TimeSpan.FromSeconds(5));
        Observe(access, "b");
        Assert.Equal(["docs"], access.Of(Build).Servers);
        _time.Step(ServerAccess.Settled);
        Observe(access, "b");

        Assert.Equal(Memory, access.Of(Build));
        Assert.Equal(3, changes);
    }

    [Fact]
    public void A_launch_whose_session_does_not_show_keeps_it_for_a_while_only()
    {
        var access = new ServerAccess(null, _time);
        access.Give(Build, "a", Docs);

        _time.Step(ServerAccess.Unseen);
        Observe(access);
        Assert.Equal(Docs, access.Of(Build));

        _time.Step(TimeSpan.FromSeconds(1));
        Observe(access);
        Assert.Equal(ServerAccessAnswer.Nothing, access.Of(Build));
    }

    [Fact]
    public void An_answer_from_before_the_launch_and_a_session_missing_for_a_moment_take_nothing()
    {
        var access = new ServerAccess(null, _time);
        var before = _time.GetUtcNow();
        _time.Step(TimeSpan.FromSeconds(1));
        access.Give(Build, "a", Docs);
        access.Observe(Build, before, []);
        Observe(access, "a");

        _time.Step(TimeSpan.FromSeconds(3));
        Observe(access);
        _time.Step(TimeSpan.FromSeconds(3));
        Observe(access, "a");
        _time.Step(TimeSpan.FromHours(1));
        Observe(access);
        access.Observe("other", _time.GetUtcNow(), []);

        Assert.Equal(Docs, access.Of(Build));
    }

    [Fact]
    public void An_answer_that_gives_nothing_is_the_last_one_and_gives_nothing()
    {
        var access = new ServerAccess(null, _time);
        access.Give(Build, "a", Docs);
        access.TakeBack(Build, "a");
        access.Give(Build, "b", ServerAccessAnswer.Nothing);

        Assert.Equal(ServerAccessAnswer.Nothing, access.Of(Build));
        Assert.Equal(ServerAccessAnswer.Nothing, access.LastOf(Build));
    }

    [Fact]
    public void It_outlives_a_restart_and_a_damaged_file_gives_nothing()
    {
        new ServerAccess(File, _time).Give(Build, "a", Docs);

        var again = new ServerAccess(File, _time);
        Assert.Equal(Docs, again.Of(Build));
        Assert.Equal(Docs, again.LastOf(Build));

        System.IO.File.WriteAllText(File, "{ broken");
        Assert.Equal(ServerAccessAnswer.Nothing, new ServerAccess(File, _time).Of(Build));
    }

    private void Observe(ServerAccess access, params string[] launches)
    {
        access.Observe(Build, _time.GetUtcNow(), launches.Select((launch, i) => new ActiveSession(100 + i, launch, "",
                SessionStatus.Busy, "/home/user/p", "main", null, null, null, null, _time.GetUtcNow(), null)
            { MachineId = Build, Launch = launch }).ToList());
    }

    private sealed class SteppedTime : TimeProvider
    {
        private DateTimeOffset _now = DateTimeOffset.FromUnixTimeSeconds(1_798_000_000);

        public override DateTimeOffset GetUtcNow()
        {
            return _now;
        }

        public void Step(TimeSpan by)
        {
            _now += by;
        }
    }
}
