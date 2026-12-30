using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Tests.Machines;

public sealed class ServerMachineHostTests
{
    private static readonly Machine Build = Machine.Server("build", "Build",
        new SshEndpoint("203.0.113.10", 22, "agents-toolkit", null), "0.10.0+1111111");

    [Fact]
    public async Task What_belongs_to_the_server_comes_back_stamped_with_its_machine()
    {
        var host = Host();

        var snapshot = await host.Installations.SnapshotAsync(CancellationToken.None);
        var scan = await host.Installations.ScanAsync(AgentKind.Claude, CancellationToken.None);

        Assert.NotEmpty(snapshot.Installs);
        Assert.All(snapshot.Installs, installs => Assert.Equal("build", installs.MachineId));
        Assert.All(snapshot.Installs.SelectMany(installs => installs.Installs),
            install => Assert.Equal("build", install.MachineId));
        Assert.Equal("build", scan.MachineId);
    }

    [Fact]
    public async Task A_server_that_does_not_answer_in_time_is_unavailable()
    {
        var refused = await Assert.ThrowsAsync<BackendException>(() => Host().AskAsync(
            async (_, cancel) =>
            {
                await Task.Delay(Timeout.Infinite, cancel);
                return 0;
            }, TimeSpan.FromMilliseconds(50)));

        Assert.Equal(BackendErrorCode.MachineUnavailable, refused.Code);
        Assert.Contains("\"Build\" did not answer", refused.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_link_lost_during_a_call_is_unavailable_and_the_server_s_own_refusal_stays_as_it_is()
    {
        var lost = await Assert.ThrowsAsync<BackendException>(() => Host().AskAsync<int>((_, _) =>
            throw new BackendException(BackendErrorCode.Unavailable, "the peer went")));
        var own = await Assert.ThrowsAsync<BackendException>(() => Host().AskAsync<int>((_, _) =>
            throw new BackendException(BackendErrorCode.InvalidArgument, "no such subscription")));

        Assert.Equal(BackendErrorCode.MachineUnavailable, lost.Code);
        Assert.Contains("\"Build\" was lost", lost.Message, StringComparison.Ordinal);
        Assert.Equal(BackendErrorCode.InvalidArgument, own.Code);
    }

    /// <summary>The server on a link whose other end is a made-up backend's own machine.</summary>
    private static ServerMachineHost Host()
    {
        return new ServerMachineHost(new ServerLink(Build, FakeServers.Demo().LocalMachine, Task.CompletedTask,
            new Nothing()));
    }

    private sealed class Nothing : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            return ValueTask.CompletedTask;
        }
    }
}
