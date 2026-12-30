using System.Diagnostics;
using AgentsToolkit.Cli.Runner;
using AgentsToolkit.Cli.Runner.Remote;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;

namespace AgentsToolkit.Cli.Tests.Runner;

/// <summary>
///     The local runner of a server's session: the system's platform works on its ssh, and a stop that comes after the
///     server already ended the session (ssh gone) still ends the run as a success.
/// </summary>
public sealed class RemoteRunnerPlatformTests
{
    [Fact]
    public async Task A_stop_after_ssh_ended_counts_and_asks_nothing_of_the_system()
    {
        using var ssh = Ended();
        var system = new SystemPlatform();
        using var platform = new RemoteRunnerPlatform(system, ssh);

        Assert.False(await platform.WaitForStopAsync(TimeSpan.FromMilliseconds(150)));
        var result = platform.Stop(ssh.Id, 1, true);

        Assert.Equal(new RunnerStopResult(0, 0), result);
        Assert.True(platform.Stopped);
        Assert.True(platform.CloseWindowAsked);
        Assert.True(await platform.WaitForStopAsync(TimeSpan.Zero));
        Assert.Empty(system.Stops);
    }

    [Fact]
    public void Anything_else_is_the_system_s_platform_s_work()
    {
        using var ssh = Ended();
        var system = new SystemPlatform();
        using var platform = new RemoteRunnerPlatform(system, ssh);

        platform.Stop(ssh.Id + 1, 1, false);
        platform.Focus(ssh.Id);

        Assert.Equal([ssh.Id + 1], system.Stops);
        Assert.Equal([ssh.Id], system.Focused);
        Assert.Equal(system.Can, platform.Can);
        Assert.True(platform.Stopped);
    }

    /// <summary>A process that has ended, as ssh after the server ended its session.</summary>
    private static Process Ended()
    {
        var start = OperatingSystem.IsWindows()
            ? new ProcessStartInfo("cmd.exe", ["/c", "exit", "0"])
            : new ProcessStartInfo("true");
        start.UseShellExecute = false;
        start.CreateNoWindow = true;
        var process = Process.Start(start) ?? throw new InvalidOperationException("The process did not start.");
        process.WaitForExit();
        return process;
    }

    private sealed class SystemPlatform : IRunnerPlatform
    {
        public List<int> Stops { get; } = [];

        public List<int> Focused { get; } = [];

        public IReadOnlyList<string> Can { get; } = [RunnerProtocol.CanFocus, RunnerProtocol.CanStop];

        public bool Stopped => Stops.Count > 0;

        public bool CloseWindowAsked => false;

        public string? Tty => null;

        public RunnerFocusResult Focus(int pid)
        {
            Focused.Add(pid);
            return new RunnerFocusResult(true, null);
        }

        public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
        {
            Stops.Add(pid);
            return new RunnerStopResult(1, 1);
        }

        public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
        {
            return new RunnerTypeResult(RunnerTyping.Typed);
        }

        public void CloseWindow()
        {
        }

        public void Dispose()
        {
        }
    }
}
