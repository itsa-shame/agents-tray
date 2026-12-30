using AgentsToolkit.Core.Instance;
using AgentsToolkit.Core.Instance.Protocol;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Transport;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Tests.Instance;

[Collection(ChannelCollection.Name)]
public class InstanceTransportTests
{
    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task Without_an_app_a_client_gives_up_at_once_and_quietly(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var logger = new ListLogger<InstanceTransportTests>();
        var started = DateTime.UtcNow;

        Assert.Null(transport.Connect());
        Assert.False(new InstanceClient(transport).Signal(InstanceMessage.Show));

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(1));
        Assert.Empty(logger.Lines);
    }

    [Fact]
    public void A_socket_file_left_by_an_app_that_crashed_is_not_an_app()
    {
        using var dir = new TempDir();
        var transport = new UnixSocketTransport(dir.Path);
        // A crash leaves the file at the socket's path with nobody listening on it. (A socket closed in this process
        // takes its file along, so a plain file stands in for it.)
        dir.Write(UnixSocketTransport.DefaultSocketName, "");

        Assert.Null(transport.Connect());
        using var again = transport.Listen();
        Assert.NotNull(transport.Connect());
    }

    [Fact]
    public void Only_the_owner_reaches_the_socket()
    {
        if (OperatingSystem.IsWindows()) return;

        using var dir = new TempDir();
        var folder = dir.Combine("instance");
        var transport = new UnixSocketTransport(folder);

        using var listener = transport.Listen();

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute,
            File.GetUnixFileMode(folder));
        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(transport.Address));
    }

    [Fact]
    public void Each_folder_has_a_pipe_of_its_own_whatever_its_spelling()
    {
        var name = NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsToolkit", "instance"));

        Assert.StartsWith("AgentsToolkit-", name);
        Assert.Equal(30, name.Length);
        Assert.Equal(name, NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "agentstoolkit", "INSTANCE") +
                                                      Path.DirectorySeparatorChar));
        Assert.NotEqual(name, NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsToolkit", "other")));
    }

    [Fact]
    public void An_older_version_s_data_folder_keeps_its_pipes_names()
    {
        Assert.StartsWith("AgentsTray-", NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsTray", "backend")));
        Assert.StartsWith("AgentsToolkit-", NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsTray", "x", "backend")));
    }

    [Fact]
    public void A_pipe_that_is_taken_is_not_joined()
    {
        if (!OperatingSystem.IsWindows()) return;

        using var dir = new TempDir();
        using var first = new NamedPipeTransport(dir.Path).Listen();

        Assert.Throws<IOException>(() => new NamedPipeTransport(dir.Path).Listen());
    }

    [Fact]
    public void Windows_uses_a_named_pipe_and_the_others_a_socket()
    {
        Assert.IsType<NamedPipeTransport>(LocalTransports.For(true, Path.GetTempPath()));
        Assert.IsType<UnixSocketTransport>(LocalTransports.For(false, Path.GetTempPath()));
        Assert.IsType<UnixSocketTransport>(LocalTransports.For(false, Path.GetTempPath()));
    }
}
