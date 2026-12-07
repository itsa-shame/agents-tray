using System.Text.Encodings.Web;
using System.Text.Json;
using AgentsTray.Domain.Accounts;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Launch;
using AgentsTray.Domain.Sessions;
using AgentsTray.Protocol.Json;
using AgentsTray.Protocol.Models;
using AgentsTray.Protocol.Tests.Json;
using AgentsTray.SwiftGen.Naming;

namespace AgentsTray.SwiftGen.Tests;

/// <summary>
///     Tests/Fixtures: every sample of the protocol tests as the backend writes it, one file per value, named after the
///     Swift type it reads into (<c>SwitchPlan.2.json</c>). A stale or missing file is written again and the test fails,
///     so the change shows in the diff; on CI (the CI variable set) nothing is written.
/// </summary>
public class FixtureTests
{
    private static readonly string Folder = Path.Combine(RepositoryFolder.MacClient, "Tests", "Fixtures");

    private static readonly JsonSerializerOptions Indented = new(ProtocolJson.Options)
    {
        WriteIndented = true,
        NewLine = "\n",
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    [Fact]
    public void The_fixtures_are_the_samples_as_the_protocol_writes_them()
    {
        var expected = Fixtures().ToDictionary(fixture => fixture.File, fixture => fixture.Json, StringComparer.Ordinal);
        var changed = expected.Where(fixture => Read(fixture.Key) != fixture.Value).Select(fixture => fixture.Key).ToList();
        var leftOver = Directory.Exists(Folder)
            ? Directory.EnumerateFiles(Folder, "*.json").Select(Path.GetFileName).OfType<string>()
                .Where(file => !expected.ContainsKey(file)).ToList()
            : [];

        if ((changed.Count > 0 || leftOver.Count > 0) && Environment.GetEnvironmentVariable("CI") is null)
        {
            Directory.CreateDirectory(Folder);
            foreach (var file in changed) File.WriteAllText(Path.Combine(Folder, file), expected[file]);
            foreach (var file in leftOver) File.Delete(Path.Combine(Folder, file));
        }

        Assert.True(changed.Count == 0 && leftOver.Count == 0,
            $"Fixtures written again: {string.Join(", ", changed.Concat(leftOver))}; commit them.");
    }

    private static IEnumerable<(string File, string Json)> Fixtures()
    {
        var welcome = new BackendWelcome(1, new BackendInfo("/home/user/Library/Application Support/AgentsTray", true),
            PublishedState.Of(Samples.Config, Samples.Accounts), "0.8.0+0123456789abcdef");
        var values = new List<(Type Type, object Value)>
        {
            (typeof(BackendWelcome), welcome),
            (typeof(BackendHello), new BackendHello(1, "agents-tray (macOS)", "0.8.0+0123456789abcdef")),
            (typeof(SessionsSnapshot), Samples.Sessions),
            (typeof(Domain.Installations.AgentInstall), Samples.Install),
            (typeof(Domain.Installations.VersionsSnapshot), Samples.Versions),
            (typeof(Domain.Installations.AgentFeed), Samples.Feed),
            (typeof(Domain.Config.Draft.SettingsDraft), Samples.Draft),
            (typeof(AccountsChange), AccountsChange.Fail(AccountError.NameTaken)),
            (typeof(AccountsChange), AccountsChange.Ok(Samples.Accounts)),
            (typeof(LaunchRequest), new LaunchRequest("/home/user/Projects/site", "work",
                "11111111-2222-4333-8444-555555555561", AgentKind.Codex, true, "plan")),
            (typeof(SessionStop), new SessionStop(41_001, 133_000_000_000, Samples.Now,
                "11111111-2222-4333-8444-555555555551")),
            (typeof(SessionsQuery), new SessionsQuery(true, 5, 8)),
            (typeof(SeedItem), new SeedItem("config", "config.toml", false)),
            (typeof(ScriptFailure), new ScriptFailure(AutomationPermission.Denied, "not allowed"))
        };
        values.AddRange(Samples.Plans.Select(plan => (typeof(Domain.Installations.SwitchPlan), (object)plan)));
        values.AddRange(Samples.Outcomes.Select(outcome => (typeof(LaunchOutcome), (object)outcome)));
        values.AddRange(Samples.StopOutcomes.Select(outcome => (typeof(SessionStopOutcome), (object)outcome)));

        return values.GroupBy(value => SwiftNames.TypeName(value.Type))
            .SelectMany(group => group.Select((value, index) =>
                ($"{group.Key}.{index + 1}.json", JsonSerializer.Serialize(value.Value, value.Type, Indented) + "\n")));
    }

    private static string? Read(string file)
    {
        var path = Path.Combine(Folder, file);
        return File.Exists(path) ? File.ReadAllText(path).Replace("\r\n", "\n", StringComparison.Ordinal) : null;
    }
}
