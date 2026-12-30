using System.Diagnostics;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Sessions.Processes;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class ProcessProbeTests
{
    [Fact]
    public void The_current_process_is_alive_with_and_without_its_start_time()
    {
        using var self = Process.GetCurrentProcess();
        var probe = new WindowsProcessProbe();

        Assert.True(probe.IsAlive(self.Id, null, null));
        Assert.True(probe.IsAlive(self.Id, self.StartTime.ToFileTimeUtc(), null));
    }

    [Fact]
    public void A_reused_pid_with_another_start_time_is_not_the_session()
    {
        using var self = Process.GetCurrentProcess();
        var oneHourEarlier = self.StartTime.AddHours(-1).ToFileTimeUtc();

        Assert.False(new WindowsProcessProbe().IsAlive(self.Id, oneHourEarlier, null));
    }

    [Fact]
    public void A_pid_that_does_not_exist_is_dead()
    {
        Assert.False(new WindowsProcessProbe().IsAlive(int.MaxValue - 1, null, null));
        Assert.False(new PortableProcessProbe().IsAlive(int.MaxValue - 1, null, null));
    }

    [Fact]
    public void Portable_probe_accepts_a_process_that_started_before_the_session()
    {
        using var self = Process.GetCurrentProcess();
        var probe = new PortableProcessProbe();
        var started = new DateTimeOffset(self.StartTime.ToUniversalTime());

        Assert.True(probe.IsAlive(self.Id, 12345, started.AddMinutes(10)));
        Assert.True(probe.IsAlive(self.Id, null, null));
        Assert.True(probe.IsAlive(self.Id, null, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Portable_probe_rejects_a_process_that_started_after_the_session()
    {
        using var self = Process.GetCurrentProcess();
        var started = new DateTimeOffset(self.StartTime.ToUniversalTime());

        Assert.False(new PortableProcessProbe().IsAlive(self.Id, null, started.AddHours(-1)));
    }

    [Fact]
    public void Each_os_gets_its_probe()
    {
        Assert.IsType<WindowsProcessProbe>(ProcessProbes.For(HostOs.Windows));
        Assert.IsType<PortableProcessProbe>(ProcessProbes.For(HostOs.MacOS));
        Assert.IsType<PortableProcessProbe>(ProcessProbes.For(HostOs.Linux));
    }
}