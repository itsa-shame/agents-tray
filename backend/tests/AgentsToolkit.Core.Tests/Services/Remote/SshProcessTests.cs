using System.Diagnostics;
using System.Text;
using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;
using AgentsToolkit.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Remote;

/// <summary>
///     The channel's child process ends however it behaves; programs of the OS stand in for ssh. Real processes on a
///     busy machine (right after a build, the other tests running) can take seconds to start or to report their exit,
///     so the waits are generous and nothing asserts a tight upper bound: the stand-ins for a hanging ssh run for a
///     minute, so ending well before that proves the kill.
/// </summary>
public sealed class SshProcessTests
{
    /// <summary>A stand-in for an ssh that never ends: it runs for a minute whatever its input does.</summary>
    private static ProcessStartSpec Hanging => OperatingSystem.IsWindows()
        ? ProcessStartSpec.Of("ping.exe", "-n", "60", "127.0.0.1")
        : ProcessStartSpec.Of("sleep", "60");

    private static readonly TimeSpan KillAfter = TimeSpan.FromSeconds(1);

    /// <summary>Time for a real process to start, end and be reported; under the stand-ins' minute.</summary>
    private static readonly TimeSpan Generous = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     How much earlier than asked a timer may fire as a stopwatch measures it: .NET's timers count in the system
    ///     tick (15.6 ms on Windows).
    /// </summary>
    private static readonly TimeSpan TimerSlack = TimeSpan.FromMilliseconds(50);

    [Fact]
    public async Task A_child_that_exits_when_its_input_closes_is_not_killed()
    {
        var spec = OperatingSystem.IsWindows() ? ProcessStartSpec.Of("cmd.exe", "/c", "more") : ProcessStartSpec.Of("cat");
        // A kill timeout no start-up on a busy machine reaches: exit code 0 then shows the child ended on its own.
        var process = SshProcess.Start(spec, Generous, "test", NullLogger.Instance);

        await process.DisposeAsync();

        Assert.Equal(0, await process.Exited.WaitAsync(Generous));
    }

    [Fact]
    public async Task A_child_that_ignores_its_closed_input_is_killed_after_the_timeout()
    {
        var process = SshProcess.Start(Hanging, KillAfter, "test", NullLogger.Instance);
        // Watched through a handle of the test's own, opened while the child runs: disposing the SshProcess disposes its
        // Process, which stops listening for an exit that a busy machine reports later than the second kill wait.
        using var child = Process.GetProcessById(process.Id);
        child.EnableRaisingEvents = true;

        var watch = Stopwatch.StartNew();
        await process.DisposeAsync();
        await child.WaitForExitAsync().WaitAsync(Generous);

        // Ended within Generous: the stand-in alone runs for a minute, so it was killed.
        Assert.True(watch.Elapsed >= KillAfter - TimerSlack, $"killed after {watch.Elapsed}");
    }

    [Fact]
    public async Task Exited_has_ended_when_dispose_returns_even_if_the_kill_is_reported_late()
    {
        // No kill wait at all: the process is disposed right after the kill, before its end can be reported.
        var process = SshProcess.Start(Hanging, TimeSpan.Zero, "test", NullLogger.Instance);
        using var child = Process.GetProcessById(process.Id);
        child.EnableRaisingEvents = true;

        await process.DisposeAsync();

        Assert.True(process.Exited.IsCompleted);
        await child.WaitForExitAsync().WaitAsync(Generous);
    }

    [Fact]
    public async Task Stderr_is_kept_for_the_reason_why_it_ended()
    {
        var spec = OperatingSystem.IsWindows()
            ? ProcessStartSpec.Of("cmd.exe", "/c", "echo Permission denied (publickey).>&2& exit 255")
            : ProcessStartSpec.Of("sh", "-c", "echo 'Permission denied (publickey).' >&2; exit 255");
        var process = SshProcess.Start(spec, KillAfter, "test", NullLogger.Instance);

        var code = await process.Exited.WaitAsync(Generous);
        await process.DisposeAsync();

        Assert.Equal(255, code);
        Assert.Equal(SshFailureKind.AuthenticationFailed, process.Failure(code).Kind);
        Assert.Contains("Permission denied (publickey).", process.Errors);
    }

    [Fact]
    public async Task A_command_runs_to_its_end_with_its_output_errors_and_code()
    {
        var spec = OperatingSystem.IsWindows()
            ? ProcessStartSpec.Of("cmd.exe", "/c", "echo tester& echo warning>&2& exit 3")
            : ProcessStartSpec.Of("sh", "-c", "echo tester; echo warning >&2; exit 3");

        var result = await SshProcess.RunAsync(spec, Generous, "test", NullLogger.Instance);

        Assert.Equal(3, result.ExitCode);
        Assert.Equal("tester", result.Output.Trim());
        Assert.Equal("warning", result.Error.Trim());
    }

    [Fact]
    public async Task A_command_that_does_not_finish_is_killed_after_its_timeout()
    {
        var watch = Stopwatch.StartNew();
        var result = await SshProcess.RunAsync(Hanging, KillAfter, "test", NullLogger.Instance);

        Assert.False(result.Succeeded);
        Assert.Contains("did not finish", result.Error);
        Assert.True(watch.Elapsed < Generous, $"took {watch.Elapsed}");
    }

    [Fact]
    public void A_program_that_cannot_start_is_ssh_missing()
    {
        var missing = Assert.Throws<SshException>(() =>
            SshProcess.Start(ProcessStartSpec.Of("no-such-ssh-program-here"), KillAfter, "test", NullLogger.Instance));

        Assert.Equal(SshFailureKind.SshMissing, missing.Failure.Kind);
    }

    [Fact]
    public async Task The_stream_carries_bytes_both_ways()
    {
        if (OperatingSystem.IsWindows()) return; // cat stands in for the relay

        var process = SshProcess.Start(ProcessStartSpec.Of("cat"), KillAfter, "test", NullLogger.Instance);
        await using var stream = process.AsStream();

        await stream.WriteAsync("{\"jsonrpc\":\"2.0\"}\n"u8.ToArray());
        await stream.FlushAsync();
        var buffer = new byte[64];
        var read = await stream.ReadAsync(buffer).AsTask().WaitAsync(Generous);

        Assert.Equal("{\"jsonrpc\":\"2.0\"}\n", Encoding.UTF8.GetString(buffer, 0, read));
    }
}
