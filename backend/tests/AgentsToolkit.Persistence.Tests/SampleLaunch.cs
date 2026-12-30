using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Launch;

namespace AgentsToolkit.Persistence.Tests;

/// <summary>A Codex launch on a subscription of its own, with a configuration: what the launch settings tests store.</summary>
internal static class SampleLaunch
{
    public static readonly DateTimeOffset Created = new(2026, 11, 20, 9, 30, 0, TimeSpan.FromHours(3));

    public static readonly LaunchQuery CodexQuery = new(AgentKind.Codex, "work", "plan");

    public static string Install => Path.Combine(Path.GetTempPath(), "agents", "codex");

    public static Account CodexWork => new Account("work", "Work", false, Created) { Agent = AgentKind.Codex };

    public static LaunchConfig Plan => new("plan", "Plan",
        [new LaunchArgument("--model", "gpt-5"), new LaunchArgument("--search", null)],
        [new EnvVariable("CODEX_LOG", "debug"), new EnvVariable("EMPTY", "")]);

    public static LaunchConfig Review => new("review", "Ревью «быстрое»", [], []);
}
