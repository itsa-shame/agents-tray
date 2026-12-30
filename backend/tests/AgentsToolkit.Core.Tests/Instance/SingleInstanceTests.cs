using AgentsToolkit.Core.Instance;
using AgentsToolkit.Core.Instance.Protocol;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;
using AgentsToolkit.Transport;

namespace AgentsToolkit.Core.Tests.Instance;

[Collection(ChannelCollection.Name)]
public class SingleInstanceTests
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    /// <summary>
    ///     Less than the 2 s a client may take to send its request: a listener that served one client at a time would
    ///     let the next in only after the quiet one timed out.
    /// </summary>
    private static readonly TimeSpan NotHeldUp = TimeSpan.FromSeconds(1.5);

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
    public async Task A_request_it_does_not_know_gets_no_answer_and_old_words_still_work(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var requests = new FakeRequests();
        using var app = SingleInstance.TryAcquire(dir.Path, transport, requests);

        Assert.Equal("", await Exchange(transport, "rm -rf /"));
        Assert.Equal("", await Exchange(transport, "launch {\"agent\": \"claude\", \"account\": \"main\"}"));
        Assert.Equal("", await Exchange(transport, " exit "));
        Assert.True(requests.Messages.TryTake(out var exit, Wait));
        Assert.Equal(InstanceMessage.Exit, exit);
        Assert.Empty(requests.Messages);
    }

    [Theory]
    [MemberData(nameof(Transports.Kinds), MemberType = typeof(Transports))]
    public async Task A_client_that_never_sends_its_request_holds_up_nobody(string kind)
    {
        using var dir = new TempDir();
        var transport = Transports.For(kind, dir.Path);
        var requests = new FakeRequests();
        using var app = SingleInstance.TryAcquire(dir.Path, transport, requests);
        await using var quiet = transport.Connect();
        Assert.NotNull(quiet);

        Assert.True(SignalsWithin(new InstanceClient(transport), InstanceMessage.Show, NotHeldUp));

        Assert.True(requests.Messages.TryTake(out var show, Wait));
        Assert.Equal(InstanceMessage.Show, show);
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
        Assert.Null(InstanceProtocol.Decode("launch {\"agent\": \"claude\", \"account\": \"main\", \"config\": null}"));
        Assert.Equal("exit", InstanceProtocol.Encode(InstanceMessage.Exit));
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

    /// <summary>
    ///     Signals until it gets through or the time is up. The listener makes its next free pipe instance after a
    ///     connection is taken, on the thread pool; on a busy two-core runner that came later than one connect's 500 ms.
    /// </summary>
    private static bool SignalsWithin(InstanceClient client, InstanceMessage message, TimeSpan limit)
    {
        var deadline = DateTime.UtcNow + limit;
        while (true)
        {
            if (client.Signal(message)) return true;
            if (DateTime.UtcNow >= deadline) return false;
        }
    }

    /// <summary>Sends a raw request line and reads what comes back until the app closes the connection.</summary>
    private static async Task<string?> Exchange(ILocalTransport transport, string request)
    {
        await using var connection = transport.Connect();
        Assert.NotNull(connection);
        using var timeout = new CancellationTokenSource(Wait);
        await InstanceProtocol.WriteLineAsync(connection, request, timeout.Token);
        return await InstanceProtocol.ReadLineAsync(connection, InstanceProtocol.MaxRequestBytes, timeout.Token);
    }
}
