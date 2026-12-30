using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class RemoteExitTests
{
    [Fact]
    public void The_reported_code_wins_over_a_crashed_client_s_and_its_line_leaves_the_output()
    {
        var result = RemoteExit.Read(new CommandResult(-1073740940, "tester\nagents-toolkit-exit:0\n",
            "close - IO is still pending on closed socket."));

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("tester\n", result.Output);
        Assert.Equal("close - IO is still pending on closed socket.", result.Error);
    }

    [Theory]
    [InlineData("agents-toolkit-exit:3\r\n", 3, "")]
    [InlineData("a\r\nb\r\nagents-toolkit-exit:127", 127, "a\nb\n")]
    public void Any_line_ending_and_an_empty_output_read_the_same(string output, int code, string rest)
    {
        var result = RemoteExit.Read(new CommandResult(0, output, ""));

        Assert.Equal(code, result.ExitCode);
        Assert.Equal(rest, result.Output);
    }

    [Theory]
    [InlineData("tester\n")]
    [InlineData("agents-toolkit-exit:x\n")]
    [InlineData("agents-toolkit-exit:0\ntrailing\n")]
    public void Without_the_last_line_the_result_stays_as_ssh_ended(string output)
    {
        var raw = new CommandResult(255, output, "Permission denied");

        Assert.Equal(raw, RemoteExit.Read(raw));
    }
}
