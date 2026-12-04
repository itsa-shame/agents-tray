using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Protocol;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Tests.Instance;

public class SingleInstanceTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public void The_second_start_is_refused_and_can_signal_the_first(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var requests = new FakeRequests();
        var client = new InstanceClient(transport);

        using (var first = SingleInstance.TryAcquire(dir.Path, transport, requests))
        {
            Assert.NotNull(first);
            Assert.Null(SingleInstance.TryAcquire(dir.Path, transport, new FakeRequests()));

            Assert.True(client.Signal(InstanceMessage.Show));
            Assert.True(requests.Messages.TryTake(out var show, Wait));
            Assert.Equal(InstanceMessage.Show, show);

            Assert.True(client.Signal(InstanceMessage.Exit));
            Assert.True(requests.Messages.TryTake(out var exit, Wait));
            Assert.Equal(InstanceMessage.Exit, exit);
        }

        // Released: nobody answers, and a new instance may start.
        Assert.False(client.Signal(InstanceMessage.Show));
        using var again = SingleInstance.TryAcquire(dir.Path, transport, new FakeRequests());
        Assert.NotNull(again);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task The_app_answers_a_launch_with_its_settings(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var requests = new FakeRequests(SampleLaunch.CodexSettings);
        var logger = new ListLogger<SingleInstanceTests>();
        using var app = SingleInstance.TryAcquire(dir.Path, transport, requests);

        var settings = await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger);

        Assert.Equal(SampleLaunch.CodexSettings, settings);
        Assert.Equal([SampleLaunch.CodexQuery], requests.Queries);
        Assert.Empty(logger.Lines);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task Several_clients_at_once_are_all_answered(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        using var app = SingleInstance.TryAcquire(dir.Path, transport, new FakeRequests(SampleLaunch.CodexSettings));
        var client = new InstanceClient(transport);
        var logger = new ListLogger<SingleInstanceTests>();

        var answers = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => Task.Run(() => client.AskAsync(SampleLaunch.CodexQuery, logger))));

        Assert.All(answers, answer => Assert.Equal(SampleLaunch.CodexSettings, answer));
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task An_app_that_is_still_starting_sends_the_client_to_the_database_quietly(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var logger = new ListLogger<SingleInstanceTests>();
        using var app = SingleInstance.TryAcquire(dir.Path, transport, new FakeRequests());

        Assert.Null(await new InstanceClient(transport).AskAsync(SampleLaunch.CodexQuery, logger));
        Assert.Empty(logger.Lines);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task A_request_it_does_not_know_gets_no_answer_and_old_words_still_work(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var requests = new FakeRequests(SampleLaunch.CodexSettings);
        using var app = SingleInstance.TryAcquire(dir.Path, transport, requests);

        Assert.Equal("", await Exchange(transport, "rm -rf /"));
        Assert.Equal("", await Exchange(transport, "launch {\"agent\": \"cursor\", \"account\": \"main\"}"));
        Assert.Equal("", await Exchange(transport, " exit "));
        Assert.True(requests.Messages.TryTake(out var exit, Wait));
        Assert.Equal(InstanceMessage.Exit, exit);
        Assert.Empty(requests.Queries);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task A_client_that_never_sends_its_request_holds_up_nobody(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        using var app = SingleInstance.TryAcquire(dir.Path, transport, new FakeRequests(SampleLaunch.CodexSettings));
        await using var quiet = transport.Connect();
        Assert.NotNull(quiet);

        var settings = await new InstanceClient(transport)
            .AskAsync(SampleLaunch.CodexQuery, new ListLogger<SingleInstanceTests>());

        Assert.Equal(SampleLaunch.CodexSettings, settings);
    }

    [Fact]
    public void Only_known_words_are_requests()
    {
        Assert.Equal(new MessageRequest(InstanceMessage.Show), InstanceProtocol.Decode("show"));
        Assert.Equal(new MessageRequest(InstanceMessage.Exit), InstanceProtocol.Decode(" exit \r"));
        Assert.Null(InstanceProtocol.Decode("show me"));
        Assert.Null(InstanceProtocol.Decode("rm -rf"));
        Assert.Null(InstanceProtocol.Decode("launch"));
        Assert.Null(InstanceProtocol.Decode("launch [1, 2]"));
        Assert.Equal(new LaunchSettingsRequest(new LaunchQuery(AgentKind.Claude, "main", null)),
            InstanceProtocol.Decode("launch {\"agent\": \"claude\", \"account\": \"main\", \"config\": null}"));
        Assert.Equal("exit", InstanceProtocol.Encode(InstanceMessage.Exit));
        Assert.Equal("launch {\"agent\":\"codex\",\"account\":\"work\",\"config\":\"plan\"}",
            InstanceProtocol.Encode(SampleLaunch.CodexQuery));
    }

    [Fact]
    public async Task A_line_is_read_across_chunks_up_to_its_limit()
    {
        var text = new string('a', 10_000);

        Assert.Equal(text, await ReadLine(text + "\nnext", 20_000));
        Assert.Equal("no newline", await ReadLine("no newline", 100));
        Assert.Equal("", await ReadLine("", 100));
        Assert.Null(await ReadLine(text + "\n", 9_999));
    }

    private static async Task<string?> ReadLine(string content, int maxBytes)
    {
        using var stream = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(content));
        return await InstanceProtocol.ReadLineAsync(stream, maxBytes, CancellationToken.None);
    }

    /// <summary>Sends a raw request line and reads what comes back until the app closes the connection.</summary>
    private static async Task<string?> Exchange(IInstanceTransport transport, string request)
    {
        await using var connection = transport.Connect();
        Assert.NotNull(connection);
        using var timeout = new CancellationTokenSource(Wait);
        await InstanceProtocol.WriteLineAsync(connection, request, timeout.Token);
        return await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxAnswerBytes, timeout.Token);
    }
}
