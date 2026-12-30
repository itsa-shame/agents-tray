using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshExitLogTests
{
    /// <summary>The log of Windows' ssh after a command that ended with 3, as ssh -E wrote it, the crash's line last.</summary>
    private static readonly string[] CrashedLog =
    [
        "OpenSSH_for_Windows_9.5p2, LibreSSL 3.8.2",
        @"debug1: Reading configuration data C:\Users\user\AppData\Local\AgentsToolkit\ssh\config",
        "Authenticated to 203.0.113.10 ([203.0.113.10]:22) using \"publickey\".",
        "debug1: client_input_channel_req: channel 0 rtype exit-status reply 0",
        "Connection to 203.0.113.10 closed.",
        "Transferred: sent 2240, received 2752 bytes, in 0.1 seconds",
        "Bytes per second: sent 29090.9, received 35740.3",
        "debug1: Exit status 3",
        "close - IO is still pending on closed socket. read:1, write:0, io:0000011AFD1BA910"
    ];

    [Theory]
    [InlineData(-1073740940)] // 0xC0000374, a heap corruption
    [InlineData(-1073741819)] // 0xC0000005, an access violation
    public void A_crashed_ssh_ends_with_the_server_s_code_from_its_log(int crash)
    {
        Assert.Equal(3, SshExitLog.ExitCode(crash, CrashedLog));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(255)]
    public void A_code_of_ssh_s_own_is_kept(int code)
    {
        Assert.Equal(code, SshExitLog.ExitCode(code, CrashedLog));
    }

    [Fact]
    public void A_crash_before_the_session_ended_keeps_the_crash_s_code()
    {
        Assert.Equal(-1073740940, SshExitLog.ExitCode(-1073740940, ["debug1: Connecting to 203.0.113.10 port 22."]));
    }

    [Fact]
    public void The_messages_are_what_ssh_prints_at_its_default_level()
    {
        string[] failed = ["debug1: Connecting to 203.0.113.10 port 22.", "ssh: connect to host 203.0.113.10 port 22: Connection refused"];

        Assert.Equal(["Connection to 203.0.113.10 closed."], SshExitLog.Messages(CrashedLog));
        Assert.Equal(["ssh: connect to host 203.0.113.10 port 22: Connection refused"], SshExitLog.Messages(failed));
    }

    [Fact]
    public void The_options_put_the_log_into_the_file_at_the_level_that_records_the_exit_status()
    {
        Assert.Equal(["-E", "C:\\Temp\\ssh.log", "-o", "LogLevel=DEBUG1"], SshExitLog.Options("C:\\Temp\\ssh.log"));
    }

    [Fact]
    public void A_missing_log_reads_as_no_lines()
    {
        Assert.Empty(SshExitLog.Read(Path.Combine(Path.GetTempPath(), $"agents-toolkit-tests-{Guid.NewGuid():N}.log")));
    }
}
