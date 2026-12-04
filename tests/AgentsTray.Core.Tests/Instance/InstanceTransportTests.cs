using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Core.Platform;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Core.Tests.Instance;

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
        Assert.Null(await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger));

        Assert.True(DateTime.UtcNow - started < TimeSpan.FromSeconds(1));
        Assert.Empty(logger.Lines);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task An_app_that_never_answers_is_given_up_on_after_the_timeout(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        using var listener = transport.Listen();
        var accepted = listener.AcceptAsync(CancellationToken.None);
        var logger = new ListLogger<InstanceTransportTests>();

        Assert.Null(await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger));

        var line = Assert.Single(logger.Lines);
        Assert.Equal(LogLevel.Warning, line.Level);
        Assert.Contains("did not answer", line.Text);
        (await accepted).Dispose();
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task An_app_of_an_earlier_version_that_closes_without_a_word_is_left_quietly(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        using var listener = transport.Listen();
        var serve = Task.Run(async () =>
        {
            await using var connection = await listener.AcceptAsync(CancellationToken.None);
            await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxRequestBytes, CancellationToken.None);
        });
        var logger = new ListLogger<InstanceTransportTests>();

        Assert.Null(await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger));
        await serve;
        Assert.Empty(logger.Lines);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task An_answer_that_is_not_usable_is_reported_and_dropped(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        using var listener = transport.Listen();
        var serve = Task.Run(async () =>
        {
            await using var connection = await listener.AcceptAsync(CancellationToken.None);
            await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxRequestBytes, CancellationToken.None);
            await InstanceProtocol.WriteLineAsync(connection, "{\"status\": \"ok\"}", CancellationToken.None);
        });
        var logger = new ListLogger<InstanceTransportTests>();

        Assert.Null(await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger));
        await serve;
        Assert.Contains("not usable (the install)", Assert.Single(logger.Lines).Text);
    }

    [Fact]
    public void A_socket_file_left_by_an_app_that_crashed_is_not_an_app()
    {
        using var dir = new TempDir();
        var transport = new UnixSocketTransport(dir.Path);
        // A crash leaves the file at the socket's path with nobody listening on it. (A socket closed in this process
        // takes its file along, so a plain file stands in for it.)
        dir.Write(UnixSocketTransport.SocketName, "");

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
        var name = NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsTray", "instance"));

        Assert.StartsWith("AgentsTray-", name);
        Assert.Equal(27, name.Length);
        Assert.Equal(name, NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "agentstray", "INSTANCE") +
                                                      Path.DirectorySeparatorChar));
        Assert.NotEqual(name, NamedPipeTransport.NameFor(Path.Combine(Path.GetTempPath(), "AgentsTray", "other")));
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
        Assert.IsType<NamedPipeTransport>(InstanceTransports.For(HostOs.Windows, Path.GetTempPath()));
        Assert.IsType<UnixSocketTransport>(InstanceTransports.For(HostOs.MacOS, Path.GetTempPath()));
        Assert.IsType<UnixSocketTransport>(InstanceTransports.For(HostOs.Linux, Path.GetTempPath()));
    }
}
