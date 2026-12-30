using AgentsToolkit.Core.Services.ServerSetup.Failures;
using AgentsToolkit.Core.Services.ServerSetup.Steps;
using AgentsToolkit.Core.Tests.Services.ServerSetup.Fakes;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Machines;

namespace AgentsToolkit.Core.Tests.Services.ServerSetup;

public sealed class SetUpTests : IDisposable
{
    private readonly SetupFixture _setup = new();

    public void Dispose()
    {
        _setup.Dispose();
    }

    [Fact]
    public async Task A_setup_runs_its_steps_in_order_stores_the_machine_with_its_build_and_ends_the_session()
    {
        var session = await _setup.OpenSessionAsync();
        var ticket = _setup.Remote.Tickets.Last();

        var outcome = await _setup.Service.SetUpAsync("run-1", session, _setup.Request(AgentKind.Codex));

        Assert.Null(outcome.Failure);
        var machine = Assert.Single(_setup.Store.Servers.Items);
        Assert.Equal(machine, outcome.Machine);
        Assert.Equal("build-server", machine.Id);
        Assert.Equal(SetupFixture.Build, machine.KnownBuild);
        Assert.Equal("agents-toolkit", machine.Endpoint!.User);
        Assert.Equal(Path.Combine(Path.GetDirectoryName(_setup.KeyFile)!, "id_ed25519"), machine.Endpoint.IdentityFile);
        Assert.Equal(
            [SetupStep.Prepare, SetupStep.Packages, SetupStep.ServiceUser, SetupStep.Helper, SetupStep.Upload,
                SetupStep.Agent, SetupStep.Record, SetupStep.Verify],
            Steps(StepState.Done));
        Assert.Equal([SetupStep.Linger], Steps(StepState.Unavailable));
        Assert.Contains(_setup.Progress, item => item is { Step: SetupStep.Agent, Agent: AgentKind.Codex, State: StepState.Done });
        Assert.Null(_setup.Remote.Askpass.Answer(ticket.Reference));
    }

    [Fact]
    public async Task The_password_goes_to_root_steps_only_and_the_service_user_s_steps_use_the_key()
    {
        var session = await _setup.OpenSessionAsync();

        await _setup.Service.SetUpAsync("run-1", session, _setup.Request(AgentKind.Claude));

        var calls = _setup.Ssh.Calls.Skip(2).ToList();
        Assert.All(calls.Where(call => call.AsRoot), call => Assert.Equal(SetupFixture.Password, call.Password));
        Assert.All(calls.Where(call => !call.AsRoot), call =>
        {
            Assert.Contains("agents-toolkit@203.0.113.10", call.Spec.Arguments);
            Assert.NotEqual(SetupFixture.Password, call.Password);
        });
        var agent = Assert.Single(calls, call => call.Is(StepScripts.Agent));
        Assert.Contains("command='claude'\nurl='https://example.invalid/install.sh'\nrunner='bash'\n", agent.Script);
        Assert.Single(calls, call => call.IsHelperRun("update") && call.AsRoot);
        var upload = Assert.Single(calls, call => call.Command.Contains("agents-toolkit-upload", StringComparison.Ordinal));
        Assert.Equal([1, 2, 3, 4], upload.Input);
        Assert.Contains("'0.10.0+1111111' 'agents-toolkit-server-0.10.0-linux-x64'", upload.Command);
    }

    [Fact]
    public async Task A_session_lost_in_a_job_step_is_tried_again_with_the_same_token_and_follows_the_job()
    {
        var session = await _setup.OpenSessionAsync();
        var lost = 0;
        _setup.Ssh.Answer = call => call.Is(StepScripts.Packages) && lost++ == 0
            ? FakeSsh.Lost(255, "Connection reset by 203.0.113.10 port 22", "agents-toolkit-step: start", "agents-toolkit-job: started")
            : _setup.Healthy(call);

        var outcome = await _setup.Service.SetUpAsync("run-1", session, _setup.Request());

        Assert.Null(outcome.Failure);
        var packages = _setup.Ssh.Calls.Where(call => call.Is(StepScripts.Packages)).ToList();
        Assert.Equal(2, packages.Count);
        Assert.Equal(packages[0].Script, packages[1].Script);
    }

    [Fact]
    public async Task A_refused_login_in_a_step_is_not_tried_again()
    {
        var session = await _setup.OpenSessionAsync();
        _setup.Ssh.Answer = call => call.Is(StepScripts.Prepare)
            ? FakeSsh.Lost(255, "admin@203.0.113.10: Permission denied (password).")
            : _setup.Healthy(call);

        var outcome = await _setup.Service.SetUpAsync("run-1", session, _setup.Request());

        Assert.Equal(new SetupFailure(SetupFailureReason.AuthenticationFailed,
            "admin@203.0.113.10: Permission denied (password).") { Step = SetupStep.Prepare }, outcome.Failure);
        Assert.Single(_setup.Ssh.Calls, call => call.Is(StepScripts.Prepare));
        Assert.Contains(_setup.Progress, item => item is { Step: SetupStep.Prepare, State: StepState.Failed });
        Assert.Empty(_setup.Store.Servers.Items);
    }

    [Fact]
    public async Task The_password_is_scrubbed_from_the_progress_and_the_failure()
    {
        var session = await _setup.OpenSessionAsync();
        _setup.Ssh.Answer = call => call.Is(StepScripts.Packages)
            ? FakeSsh.Exit(1, $"sh: 1: {SetupFixture.Password}: not found", "agents-toolkit-step: start",
                $"echoed {SetupFixture.Password}")
            : _setup.Healthy(call);

        var outcome = await _setup.Service.SetUpAsync("run-1", session, _setup.Request());

        Assert.Equal(SetupFailureReason.StepFailed, outcome.Failure?.Reason);
        Assert.DoesNotContain(SetupFixture.Password, outcome.Failure!.Detail);
        Assert.Contains(SecretScrubber.Mask, outcome.Failure.Detail);
        Assert.Contains(_setup.Progress, item => item.Output == "echoed " + SecretScrubber.Mask);
        Assert.DoesNotContain(_setup.Progress, item => (item.Output ?? "").Contains(SetupFixture.Password));
    }

    [Fact]
    public async Task A_cancelled_setup_kills_the_step_s_ssh_and_ends_the_session()
    {
        var session = await _setup.OpenSessionAsync();
        var ticket = _setup.Remote.Tickets.Last();
        var started = new TaskCompletionSource();
        _setup.Ssh.AnswerAsync = async (call, cancel) =>
        {
            if (!call.Is(StepScripts.Packages)) return _setup.Healthy(call);

            started.TrySetResult();
            await Task.Delay(Timeout.Infinite, cancel).ContinueWith(_ => { }, TaskScheduler.Default);
            return new Core.Services.Remote.Ssh.SshRun(-1, false, [], "", false, true);
        };

        var running = _setup.Service.SetUpAsync("run-1", session, _setup.Request());
        await started.Task;
        Assert.True(_setup.Service.Cancel("run-1"));
        var outcome = await running;

        Assert.Equal(SetupFailureReason.Cancelled, outcome.Failure?.Reason);
        Assert.Equal(SetupStep.Packages, outcome.Failure?.Step);
        Assert.Null(_setup.Remote.Askpass.Answer(ticket.Reference));
        Assert.False(_setup.Service.Cancel("run-1"));
    }

    [Fact]
    public async Task A_second_run_on_the_same_session_is_busy_and_a_run_id_in_use_is_refused()
    {
        var session = await _setup.OpenSessionAsync();
        var gate = new TaskCompletionSource();
        _setup.Ssh.AnswerAsync = async (call, _) =>
        {
            if (call.Is(StepScripts.Prepare)) await gate.Task;
            return _setup.Healthy(call);
        };

        // A run is registered before SetUpAsync returns, and the first one then waits at the gate: no pause needed.
        var first = _setup.Service.SetUpAsync("run-1", session, _setup.Request());
        await Assert.ThrowsAsync<ArgumentException>(() => _setup.Service.SetUpAsync("run-1", session, _setup.Request()));
        var second = await _setup.Service.SetUpAsync("run-2", session, _setup.Request());
        gate.SetResult();

        Assert.Equal(SetupFailureReason.Busy, second.Failure?.Reason);
        Assert.Null((await first).Failure);
    }

    [Fact]
    public async Task A_failed_check_stores_nothing()
    {
        var session = await _setup.OpenSessionAsync();
        _setup.VerifyFailure = SetupFailedException.Of(SetupFailureReason.BuildMismatch, SetupStep.Verify, "0.9.0+old");

        var outcome = await _setup.Service.SetUpAsync("run-1", session, _setup.Request());

        Assert.Equal(SetupFailureReason.BuildMismatch, outcome.Failure?.Reason);
        Assert.Empty(_setup.Store.Servers.Items);
        Assert.Equal("build-server", Assert.Single(_setup.Verified).Id);
    }

    [Fact]
    public async Task A_setup_of_a_stored_server_keeps_its_id()
    {
        var session = await _setup.OpenSessionAsync();
        await _setup.Service.SetUpAsync("run-1", session, _setup.Request());
        var again = await _setup.OpenSessionAsync();

        var outcome = await _setup.Service.SetUpAsync("run-2", again, new SetupRequest("Renamed", _setup.KeyFile, []));

        Assert.Equal("build-server", outcome.Machine?.Id);
        Assert.Equal("Renamed", Assert.Single(_setup.Store.Servers.Items).Name);
    }

    [Theory]
    [InlineData("", "id_ed25519.pub")]
    [InlineData("A name that is far too long for any tile to show it", "id_ed25519.pub")]
    [InlineData("Server", "missing.pub")]
    public async Task A_request_that_does_not_read_is_refused_before_anything_runs(string name, string key)
    {
        var session = await _setup.OpenSessionAsync();
        var calls = _setup.Ssh.Calls.Count;

        await Assert.ThrowsAsync<ArgumentException>(() => _setup.Service.SetUpAsync("run-1", session,
            new SetupRequest(name, Path.Combine(Path.GetDirectoryName(_setup.KeyFile)!, key), [])));
        Assert.Equal(calls, _setup.Ssh.Calls.Count);
    }

    private IReadOnlyList<SetupStep> Steps(StepState state)
    {
        lock (_setup.Progress)
        {
            return _setup.Progress.Where(item => item.State == state).Select(item => item.Step).Distinct().ToList();
        }
    }
}
