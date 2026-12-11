using AgentsTray.BackendHost;

namespace AgentsTray.Backend.Tests.Lifetime;

/// <summary>The backend process's rules: when it ends, and the switches it reads.</summary>
public sealed class BackendLifetimeTests
{
    private static readonly DateTime Start = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void While_company_is_connected_it_never_ends()
    {
        Assert.False(BackendLifetime.IsIdle(Start, Start.AddHours(1), true, null));
    }

    [Fact]
    public void After_the_last_one_left_it_ends_3_s_later()
    {
        var left = Start.AddMinutes(5);

        Assert.False(BackendLifetime.IsIdle(Start, left.AddSeconds(2.9), true, left));
        Assert.True(BackendLifetime.IsIdle(Start, left.AddSeconds(3), true, left));
    }

    [Fact]
    public void When_none_came_it_waits_30_s_from_the_start()
    {
        Assert.False(BackendLifetime.IsIdle(Start, Start.AddSeconds(29), false, Start));
        Assert.True(BackendLifetime.IsIdle(Start, Start.AddSeconds(30), false, Start));
    }

    [Fact]
    public void The_server_switch_is_read_beside_the_others()
    {
        var options = HostOptions.Parse(["--server", "--instance", "backend"]);

        Assert.True(options.Server);
        Assert.False(options.Demo);
        Assert.Equal(Path.GetFullPath("backend"), options.InstanceDir);
        Assert.False(HostOptions.Parse([]).Server);
    }
}
