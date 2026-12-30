using System.Collections.Concurrent;
using AgentsToolkit.Cli.Runner;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Models;
using AgentsToolkit.Protocol.Rpc;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Cli.Tests.Runner;

/// <summary>The runner's connection to a backend on the real channel: attach, requests, a backend that comes and goes.</summary>
public sealed class RunnerSessionTests : IDisposable
{
    /// <summary>Longer than one retry of the channel (<see cref="RunnerProtocol.RetryEvery" />), with room for a slow machine.</summary>
    private static readonly TimeSpan AttachWait = RunnerProtocol.RetryEvery * 4;

    private readonly TempDir _data = new();
    private readonly ListLogger _logger = new();
    private readonly FakePlatform _platform = new();

    public void Dispose()
    {
        _data.Dispose();
    }

    [Fact]
    public async Task The_runner_attaches_and_serves_the_backend_s_requests()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();

        var connection = await backend.WaitForRunnerAsync(AttachWait);
        var focus = await connection.CallAsync<RunnerFocusResult>(RunnerProtocol.Focus, RpcArgs.Of("pid", 812));
        var stop = await connection.CallAsync<RunnerStopResult>(RunnerProtocol.Stop,
            RpcArgs.Of("pid", 812, "spare", 4242));

        var attach = Assert.Single(backend.Attached);
        Assert.Equal((Environment.ProcessId, 812, AgentKind.Codex, "codex-team"),
            (attach.Pid, attach.AgentPid, attach.Agent, attach.AccountId));
        Assert.Equal(new RunnerFocusResult(true, 77), focus);
        Assert.Equal(new RunnerStopResult(3, 4), stop);
        Assert.Equal(["focus 812", "stop 812 4242"], _platform.Calls);
        await WaitForAttachAsync();
        Assert.Contains(_logger.At(LogLevel.Information), line => line.Contains("attached to the backend (pid 4242)"));
    }

    [Fact]
    public async Task A_stop_that_asks_to_close_the_window_reaches_the_platform()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();

        var connection = await backend.WaitForRunnerAsync(AttachWait);
        await connection.CallAsync<RunnerStopResult>(RunnerProtocol.Stop,
            RpcArgs.Of("pid", 812, "spare", 4242, "closeWindow", true));

        Assert.Equal(["stop 812 4242 close-window"], _platform.Calls);
        Assert.True(_platform.CloseWindowAsked);
    }

    [Fact]
    public async Task A_prompt_reaches_the_platform_and_never_the_log()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();

        var connection = await backend.WaitForRunnerAsync(AttachWait);
        var typed = await connection.CallAsync<RunnerTypeResult>(RunnerProtocol.Type,
            RpcArgs.Of("text", "Fix it\nand test it", "secondUnfolds", true));

        Assert.Equal(new RunnerTypeResult(RunnerTyping.Typed), typed);
        Assert.Equal(["type Fix it\nand test it unfold"], _platform.Calls);
        typed = await connection.CallAsync<RunnerTypeResult>(RunnerProtocol.Type,
            RpcArgs.Of("text", "Fix it", "send", true));
        Assert.Equal(new RunnerTypeResult(RunnerTyping.Sent), typed);
        Assert.Equal("type Fix it send", _platform.Calls[^1]);
        Assert.DoesNotContain(_logger.Lines, line => line.Text.Contains("Fix it", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_runner_attaches_once_a_backend_comes_and_again_after_it_went()
    {
        await using var runner = Runner();
        runner.Start();
        await Task.Delay(300);

        await using (var first = new FakeBackend(_data.Path, _data.Path, null))
        {
            await first.WaitForRunnerAsync(AttachWait);
            // Gone only once the runner read the welcome: closed before, the attach fails quietly and is tried again.
            await WaitForAttachAsync();
        }

        await using var second = new FakeBackend(_data.Path, _data.Path, null);
        await second.WaitForRunnerAsync(AttachWait);

        Assert.Single(second.Attached);
        Assert.Contains(_logger.At(LogLevel.Information), line => line.Contains("went away"));
    }

    [Fact]
    public async Task A_refused_attach_is_told_once_and_the_runner_goes_on()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null, refuseRunners: true);
        var runner = Runner();
        runner.Start();

        var deadline = DateTime.UtcNow + AttachWait;
        while (backend.Attached.IsEmpty && DateTime.UtcNow < deadline) await Task.Delay(50);
        await Task.Delay(200);
        await runner.DisposeAsync();

        Assert.Single(backend.Attached);
        var warning = Assert.Single(_logger.At(LogLevel.Warning));
        Assert.Contains("refused the attach", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_request_the_platform_refuses_reaches_the_backend_as_its_error()
    {
        _platform.Refuse = true;
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();

        var connection = await backend.WaitForRunnerAsync(AttachWait);
        var error = await Assert.ThrowsAsync<BackendException>(() =>
            connection.CallAsync<RunnerFocusResult>(RunnerProtocol.Focus, RpcArgs.Of("pid", 9)));

        Assert.Equal(BackendErrorCode.InvalidArgument, error.Code);
        Assert.Equal("Process 9 is not one of this runner's session.", error.Message);
    }

    [Fact]
    public async Task The_end_of_the_run_reaches_the_backend()
    {
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();
        await backend.WaitForRunnerAsync(AttachWait);
        await WaitForAttachAsync();

        await runner.EndAsync(0, true);

        Assert.Equal([(0, true)], backend.Ended);
        Assert.Empty(_logger.At(LogLevel.Warning));
    }

    [Fact]
    public async Task A_stop_still_being_served_is_answered_before_the_end_of_the_run()
    {
        _platform.StopGate = new SemaphoreSlim(0);
        await using var backend = new FakeBackend(_data.Path, _data.Path, null);
        await using var runner = Runner();
        runner.Start();
        var connection = await backend.WaitForRunnerAsync(AttachWait);
        await WaitForAttachAsync();

        var stopping = connection.CallAsync<RunnerStopResult>(RunnerProtocol.Stop, RpcArgs.Of("pid", 812, "spare", 1));
        while (_platform.Calls.Count == 0) await Task.Delay(10);
        var ending = runner.EndAsync(0, true);
        await Task.Delay(200);
        Assert.False(ending.IsCompleted);
        _platform.StopGate.Release();
        await ending;

        Assert.True(stopping.IsCompletedSuccessfully);
        Assert.Equal(new RunnerStopResult(3, 4), await stopping);
        Assert.Equal([(0, true)], backend.Ended);
    }

    [Fact]
    public async Task Without_a_backend_the_end_of_the_run_waits_for_nothing()
    {
        await using var runner = Runner();
        runner.Start();

        var ending = runner.EndAsync(3, false);

        Assert.True(ending.IsCompletedSuccessfully);
        await ending;
    }

    [Fact]
    public async Task Without_a_backend_the_runner_waits_quietly_and_ends_at_once()
    {
        var runner = Runner();
        runner.Start();
        await Task.Delay(300);

        var ended = runner.DisposeAsync().AsTask();

        Assert.Same(ended, await Task.WhenAny(ended, Task.Delay(TimeSpan.FromSeconds(5))));
        Assert.Empty(_logger.Lines);
    }

    /// <summary>The backend holds the runner before the runner has read the welcome: until the runner says it attached.</summary>
    private async Task WaitForAttachAsync()
    {
        var deadline = DateTime.UtcNow + AttachWait;
        while (!_logger.Lines.Any(line => line.Text.Contains("attached to the backend")) && DateTime.UtcNow < deadline)
            await Task.Delay(20);
    }

    private RunnerSession Runner()
    {
        var attach = new RunnerAttach(RunnerProtocol.Version, Environment.ProcessId, 812, AgentKind.Codex, "codex-team",
            _data.Path, _platform.Can, DateTimeOffset.UtcNow, "tests");
        return new RunnerSession(_data.Combine(BackendProtocol.InstanceFolder), attach, _platform, _logger);
    }

    private sealed class FakePlatform : IRunnerPlatform
    {
        public IReadOnlyList<string> Can => [RunnerProtocol.CanFocus, RunnerProtocol.CanStop];

        public bool Stopped { get; private set; }

        public bool CloseWindowAsked { get; private set; }

        public string? Tty => "/dev/ttys004";

        public bool Refuse { get; set; }

        /// <summary>When set, a stop waits for it before it answers.</summary>
        public SemaphoreSlim? StopGate { get; set; }

        public IReadOnlyList<string> Calls => [.. _calls];

        private readonly ConcurrentQueue<string> _calls = new();

        public void Dispose()
        {
        }

        public RunnerFocusResult Focus(int pid)
        {
            _calls.Enqueue($"focus {pid}");
            if (Refuse)
                throw new BackendException(BackendErrorCode.InvalidArgument,
                    $"Process {pid} is not one of this runner's session.");

            return new RunnerFocusResult(true, 77);
        }

        public RunnerStopResult Stop(int pid, int spare, bool closeWindow)
        {
            _calls.Enqueue(closeWindow ? $"stop {pid} {spare} close-window" : $"stop {pid} {spare}");
            CloseWindowAsked = closeWindow;
            StopGate?.Wait();
            Stopped = true;
            return new RunnerStopResult(3, 4);
        }

        public RunnerTypeResult Type(string text, bool secondUnfolds, bool send)
        {
            _calls.Enqueue($"type {text}{(secondUnfolds ? " unfold" : "")}{(send ? " send" : "")}");
            return new RunnerTypeResult(send ? RunnerTyping.Sent : RunnerTyping.Typed);
        }

        public void CloseWindow()
        {
            _calls.Enqueue("close-window");
        }
    }
}
