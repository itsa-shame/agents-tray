using AgentsToolkit.MachineHost.Runners;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;

namespace AgentsToolkit.Backend.Tests.Runners;

public sealed class RunnerRegistryTests
{
    // runner 100 -> cmd 101 (npm's shim) -> node 102 (the agent) -> shell 103; runner 200 -> agent 201.
    private static readonly Dictionary<int, int> Parents = new() { [101] = 100, [102] = 101, [103] = 102, [201] = 200 };

    private readonly RunnerRegistry _registry = new(pid => Parents.TryGetValue(pid, out var parent) ? parent : null);

    [Fact]
    public void A_session_belongs_to_the_runner_above_its_process()
    {
        var first = Attach(100, 101);
        var second = Attach(200, 201);

        Assert.Same(first, _registry.Find(102, RunnerProtocol.CanFocus)?.Connection);
        Assert.Same(first, _registry.Find(103, RunnerProtocol.CanStop)?.Connection);
        Assert.Same(second, _registry.Find(201, RunnerProtocol.CanFocus)?.Connection);
        Assert.Equal(2, _registry.Count);
    }

    [Fact]
    public void A_session_without_a_runner_above_it_has_none()
    {
        Attach(200, 201);

        Assert.Null(_registry.Find(102, RunnerProtocol.CanFocus));
        Assert.Null(_registry.Find(999, RunnerProtocol.CanFocus));
    }

    [Fact]
    public void A_runner_that_cannot_do_it_is_passed_over()
    {
        Attach(100, 101, RunnerProtocol.CanStop);

        Assert.Null(_registry.Find(102, RunnerProtocol.CanFocus));
        Assert.NotNull(_registry.Find(102, RunnerProtocol.CanStop));
    }

    [Fact]
    public void A_runner_is_gone_with_its_connection()
    {
        var connection = Attach(100, 101);

        Assert.True(_registry.IsRunner(connection));
        Assert.Equal(100, _registry.Detach(connection)?.Pid);
        Assert.False(_registry.IsRunner(connection));
        Assert.Null(_registry.Detach(connection));
        Assert.Null(_registry.Find(102, RunnerProtocol.CanFocus));
    }

    [Fact]
    public void A_loop_in_the_parents_ends_the_search()
    {
        var looping = new RunnerRegistry(pid => pid == 7 ? 8 : 7);
        looping.Attach(Connection(), Runner(100, 101));

        Assert.Null(looping.Find(7, RunnerProtocol.CanFocus));
    }

    [Fact]
    public void A_server_s_session_belongs_to_the_local_runner_of_its_machine_and_launch_the_newest_first()
    {
        const string launch = "0123456789abcdef0123456789abcdef";
        _registry.Attach(Connection(), Runner(300, 301) with { Launch = launch, Machine = "build" });
        _registry.Attach(Connection(),
            Runner(400, 401, RunnerProtocol.CanStop) with
            {
                Launch = launch, Machine = "build", StartedAt = DateTimeOffset.UnixEpoch.AddMinutes(1)
            });

        Assert.Equal(400, _registry.FindRemote("build", launch, null)?.Info.Pid);
        Assert.Equal(300, _registry.FindRemote("build", launch, RunnerProtocol.CanFocus)?.Info.Pid);
        Assert.True(_registry.Shows("build", launch));
        Assert.False(_registry.Shows("lab", launch));
        Assert.Null(_registry.FindRemote("build", "fedcba9876543210fedcba9876543210", null));
    }

    [Fact]
    public void A_server_s_runner_names_the_launch_of_its_session_and_nothing_else_does()
    {
        const string launch = "0123456789abcdef0123456789abcdef";
        Assert.Null(_registry.ServerLaunchOf(102));

        Attach(200, 201);
        _registry.Attach(Connection(), Runner(100, 101) with { ServerLaunch = launch });

        Assert.Equal(launch, _registry.ServerLaunchOf(102));
        Assert.Null(_registry.ServerLaunchOf(201));
    }

    private RpcConnection Attach(int pid, int agentPid, params string[] can)
    {
        var connection = Connection();
        _registry.Attach(connection, Runner(pid, agentPid, can));
        return connection;
    }

    private static RunnerAttach Runner(int pid, int agentPid, params string[] can)
    {
        return new RunnerAttach(RunnerProtocol.Version, pid, agentPid, AgentKind.Claude, "main", "/home/user/site",
            can.Length > 0 ? can : [RunnerProtocol.CanFocus, RunnerProtocol.CanStop], DateTimeOffset.UnixEpoch);
    }

    private static RpcConnection Connection()
    {
        return new RpcConnection(new MemoryStream());
    }
}
