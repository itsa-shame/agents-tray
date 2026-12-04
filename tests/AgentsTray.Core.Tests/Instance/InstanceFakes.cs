using System.Collections.Concurrent;
using AgentsTray.Core.Instance;
using AgentsTray.Core.Instance.Transports;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch;

namespace AgentsTray.Core.Tests.Instance;

/// <summary>The instance channels a test can run on this OS: the Unix socket everywhere, the named pipe on Windows.</summary>
internal static class Transports
{
    public const string Socket = "socket";
    public const string Pipe = "pipe";

    public static TheoryData<string> Kinds => OperatingSystem.IsWindows() ? new() { Socket, Pipe } : new() { Socket };

    public static IInstanceTransport For(string kind, string directory)
    {
        return kind == Pipe ? new NamedPipeTransport(directory) : new UnixSocketTransport(directory);
    }
}

/// <summary>An app's request handling: keeps what it was told and answers with <paramref name="answer" />.</summary>
internal sealed class FakeRequests(LaunchSettings? answer = null) : IInstanceRequests
{
    public BlockingCollection<InstanceMessage> Messages { get; } = new();

    public ConcurrentQueue<LaunchQuery> Queries { get; } = new();

    public void Deliver(InstanceMessage message)
    {
        Messages.Add(message);
    }

    public LaunchSettings? Answer(LaunchQuery query)
    {
        Queries.Enqueue(query);
        return answer;
    }
}

internal static class SampleLaunch
{
    public static readonly DateTimeOffset Created = new(2026, 11, 20, 9, 30, 0, TimeSpan.FromHours(3));

    public static readonly LaunchQuery CodexQuery = new(AgentKind.Codex, "work", "plan");

    public static string Install => Path.Combine(Path.GetTempPath(), "agents", "codex");

    public static Account CodexWork => new Account("work", "Work", false, null, Created) { Agent = AgentKind.Codex };

    public static LaunchConfig Plan => new("plan", "Plan",
        [new LaunchArgument("--model", "gpt-5"), new LaunchArgument("--search", null)],
        [new EnvVariable("CODEX_LOG", "debug"), new EnvVariable("EMPTY", "")]);

    public static LaunchConfig Review => new("review", "Ревью «быстрое»", [], []);

    public static LaunchSettings CodexSettings =>
        new(new AgentVersionPref(Install, "1.2.3"), CodexWork, [Plan, Review]);
}
