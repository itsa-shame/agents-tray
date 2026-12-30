using AgentsToolkit.Core.Services.Remote.Models;
using AgentsToolkit.Core.Services.Remote.Ssh;

namespace AgentsToolkit.Core.Tests.Services.Remote;

public sealed class SshFailuresTests
{
    [Theory]
    [InlineData(255,
        "No ED25519 host key is known for [203.0.113.10]:2222 and you have requested strict checking.\r\nHost key verification failed.",
        SshFailureKind.HostKeyUnknown)]
    [InlineData(255,
        "@@@@@@@@@@@@\nWARNING: REMOTE HOST IDENTIFICATION HAS CHANGED!\n@@@@@@@@@@@@\nHost key verification failed.",
        SshFailureKind.HostKeyChanged)]
    [InlineData(255, "agents-toolkit@203.0.113.10: Permission denied (publickey).", SshFailureKind.AuthenticationFailed)]
    [InlineData(255, "Received disconnect from 203.0.113.10 port 22:2: Too many authentication failures",
        SshFailureKind.AuthenticationFailed)]
    [InlineData(255, "ssh: Could not resolve hostname server.example: No such host is known.", SshFailureKind.Unreachable)]
    [InlineData(255, "ssh: connect to host 203.0.113.10 port 22: Connection refused", SshFailureKind.Unreachable)]
    [InlineData(255, "ssh: connect to host 203.0.113.10 port 22: Connection timed out", SshFailureKind.Unreachable)]
    [InlineData(127, "bash: line 1: .local/lib/agents-toolkit/current/agents-toolkit-cli: No such file or directory",
        SshFailureKind.RemoteCommandMissing)]
    [InlineData(-1073740940,
        "bash: line 1: .local/lib/agents-toolkit/current/agents-toolkit-cli: No such file or directory\nclose - IO is still pending on closed socket.",
        SshFailureKind.RemoteCommandMissing)] // the Windows client crashed at exit and lost the 127
    [InlineData(1, "agents-toolkit-cli relay: No backend listens on /home/agents-toolkit/.local/share/AgentsToolkit/backend/backend.sock.",
        SshFailureKind.Failed)]
    public void Ssh_s_messages_tell_why_it_did_not_get_through(int exitCode, string errors, SshFailureKind expected)
    {
        Assert.Equal(expected, SshFailures.Classify(exitCode, errors).Kind);
    }

    [Fact]
    public void The_detail_is_ssh_s_last_lines_or_its_exit_code()
    {
        Assert.Equal("second third fourth", SshFailures.Classify(255, "first\nsecond\n\nthird\r\nfourth\n").Detail);
        Assert.Equal("ssh ended with 255.", SshFailures.Classify(255, "").Detail);
    }
}
