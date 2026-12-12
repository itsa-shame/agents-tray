using AgentsTray.Backend.Machines;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Machines;
using AgentsTray.Protocol;
using AgentsTray.Protocol.Models;

namespace AgentsTray.Backend.Tests.Machines;

/// <summary>What the local side accepts of a server's welcome, and how a failed connection says why.</summary>
public sealed class ServerConnectionTests
{
    [Fact]
    public void A_server_backend_of_this_protocol_and_build_is_one_to_talk_to()
    {
        Assert.Null(SshRelayConnector.Mismatch(Welcome(BackendProtocol.Version, BackendBuild.Current)));
    }

    [Fact]
    public void Another_protocol_or_build_needs_the_server_part_updated()
    {
        var protocol = SshRelayConnector.Mismatch(Welcome(BackendProtocol.Version - 1, BackendBuild.Current));
        var build = SshRelayConnector.Mismatch(Welcome(BackendProtocol.Version, "0.0.1+0000000"));

        Assert.Equal(ServerProblem.OtherProtocol, protocol?.Problem);
        Assert.Equal(ServerProblem.OtherBuild, build?.Problem);
        Assert.Contains("needs an update", build!.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_failed_connection_is_machine_unavailable_with_its_problem_inside()
    {
        var failure = new ServerConnectException(ServerProblem.HostKeyUnknown, "Host key verification failed.")
            .AsBackendException();

        Assert.Equal(BackendErrorCode.MachineUnavailable, failure.Code);
        Assert.Equal("Host key verification failed.", failure.Message);
        Assert.Equal(ServerProblem.HostKeyUnknown, ServerConnectException.Of(failure));
        Assert.Null(ServerConnectException.Of(new BackendException(BackendErrorCode.Failed, "other")));
    }

    private static BackendWelcome Welcome(int protocol, string build)
    {
        return new BackendWelcome(protocol, new BackendInfo("/home/agents-tray/.local/share/AgentsTray", true),
            PublishedState.Of(AppConfig.Defaults("/home/agents-tray"), AccountsState.Initial(DateTimeOffset.UnixEpoch)),
            build);
    }
}
