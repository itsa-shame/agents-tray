using System.Diagnostics;
using System.Text;
using AgentsTray.Core.Services.Remote.Models;
using AgentsTray.Core.Services.Remote.Ssh;
using AgentsTray.Domain.Processes;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Services.Remote;

/// <summary>The channel's child process ends however it behaves; programs of the OS stand in for ssh.</summary>
public sealed class SshProcessTests
{
    private static readonly TimeSpan KillAfter = TimeSpan.FromSeconds(1);

    [Fact]
    public async Task A_child_that_exits_when_its_input_closes_is_not_killed()
    {
        var spec = OperatingSystem.IsWindows() ? ProcessStartSpec.Of("cmd.exe", "/c", "more") : ProcessStartSpec.Of("cat");
        var process = SshProcess.Start(spec, KillAfter, "test", NullLogger.Instance);

        var watch = Stopwatch.StartNew();
        await process.DisposeAsync();

        Assert.Equal(0, await process.Exited);
        Assert.True(watch.Elapsed < KillAfter, $"took {watch.Elapsed}");
    }

    [Fact]
    public async Task A_child_that_ignores_its_closed_input_is_killed_after_the_timeout()
    {
        var spec = OperatingSystem.IsWindows()
            ? ProcessStartSpec.Of("ping.exe", "-n", "60", "127.0.0.1")
            : ProcessStartSpec.Of("sleep", "60");
        var process = SshProcess.Start(spec, KillAfter, "test", NullLogger.Instance);

        var watch = Stopwatch.StartNew();
        await process.DisposeAsync();

        Assert.True(process.Exited.IsCompleted);
        Assert.True(watch.Elapsed >= KillAfter && watch.Elapsed < KillAfter * 5, $"took {watch.Elapsed}");
    }

    [Fact]
    public async Task Stderr_is_kept_for_the_reason_why_it_ended()
    {
        var spec = OperatingSystem.IsWindows()
            ? ProcessStartSpec.Of("cmd.exe", "/c", "echo Permission denied (publickey).>&2& exit 255")
            : ProcessStartSpec.Of("sh", "-c", "echo 'Permission denied (publickey).' >&2; exit 255");
        var process = SshProcess.Start(spec, KillAfter, "test", NullLogger.Instance);

        var code = await process.Exited.WaitAsync(TimeSpan.FromSeconds(10));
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

        var result = await SshProcess.RunAsync(spec, TimeSpan.FromSeconds(10), "test", NullLogger.Instance);

        Assert.Equal(3, result.ExitCode);
        Assert.Equal("tester", result.Output.Trim());
        Assert.Equal("warning", result.Error.Trim());
    }

    [Fact]
    public async Task A_command_that_does_not_finish_is_killed_after_its_timeout()
    {
        var spec = OperatingSystem.IsWindows()
            ? ProcessStartSpec.Of("ping.exe", "-n", "60", "127.0.0.1")
            : ProcessStartSpec.Of("sleep", "60");

        var watch = Stopwatch.StartNew();
        var result = await SshProcess.RunAsync(spec, KillAfter, "test", NullLogger.Instance);

        Assert.False(result.Succeeded);
        Assert.Contains("did not finish", result.Error);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(15), $"took {watch.Elapsed}");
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
        var read = await stream.ReadAsync(buffer).AsTask().WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal("{\"jsonrpc\":\"2.0\"}\n", Encoding.UTF8.GetString(buffer, 0, read));
    }
}
