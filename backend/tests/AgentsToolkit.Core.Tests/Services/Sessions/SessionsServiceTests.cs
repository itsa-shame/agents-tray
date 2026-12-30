using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Agents.Models;
using AgentsToolkit.Core.Services.Sessions;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

/// <summary>
///     The sessions and history services over each agent's part, on a scratch home: Claude in .claude, Codex in .codex
///     (also where a codex process without CODEX_HOME runs), Antigravity in .gemini.
/// </summary>
public class SessionsServiceTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    private static (SessionsService Sessions, HistoryService History) Make(TempDir home, TempDir app,
        IProcessLister processes, IProcessProbe probe, Func<AgentKind, bool> installed, Func<DateTimeOffset> clock,
        Func<AgentKind, IReadOnlyList<SubscriptionFolder>>? folders = null)
    {
        var agents = AgentsService.For(new AgentMachine(HostOs.Linux, new LocatorFolders(home.Path, null, null), null),
            new ClaudePaths(home.Combine(".claude")), new CodexPaths(home.Combine(".codex")),
            AntigravityPaths.For(home.Path));
        var sources = new SessionSources(new AppPaths(app.Path), processes, probe, HostOs.Linux, new TranscriptCache(),
            folders ?? (_ => []));
        var sessions = new SessionsService(agents, sources, installed, NullLogger<SessionsService>.Instance, clock);
        return (sessions, new HistoryService(sessions, NullLogger<HistoryService>.Instance));
    }

    [Fact]
    public void Reads_claude_sessions_usage_and_plan_then_its_recent_sessions_and_folders()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var cwd = home.Path;
        var json = cwd.Replace("\\", "\\\\");
        home.Write(Path.Combine(".claude", "sessions", "100.json"),
            $$"""{"pid":100,"sessionId":"live","cwd":"{{json}}","startedAt":1000,"status":"busy"}""");
        home.Write(Path.Combine(".claude", "projects", "p", "old.jsonl"),
            """{"type":"ai-title","aiTitle":"Old work"}""" + "\n" +
            $$"""{"cwd":"{{json}}","timestamp":"2026-11-01T10:00:00Z"}""" + "\n");
        home.Write(Path.Combine(".claude", ".credentials.json"), """{"claudeAiOauth":{"subscriptionType":"pro"}}""");
        home.Write(Path.Combine(".claude", "history.jsonl"), $$"""{"project":"{{json}}"}""" + "\n");
        new StatusStore(new AppPaths(app.Path).StatusDir).Write(new StatusRecord("live", "main", null, 10, null, null,
            new RateWindow(20, Now.AddHours(1)), null, Now, null));
        var (sessions, history) = Make(home, app, new CodexSessionScannerTests.FakeLister("codex"), new FakeProbe(100),
            agent => agent == AgentKind.Claude, () => Now);

        var scan = sessions.Scan();
        var recent = history.Recent(scan, 5);

        Assert.Equal("live", Assert.Single(scan.Scan.Sessions).SessionId);
        Assert.Equal("Pro", scan.MainPlan);
        Assert.Equal(20, scan.Usage["main"].FiveHour!.Percent);
        Assert.Equal(Now, scan.Now);
        Assert.Equal("Old work", Assert.Single(recent).Title);
        Assert.Equal([cwd], history.RecentFolders(scan, recent, 8));
    }

    [Fact]
    public void Reads_codex_and_antigravity_next_to_claude_when_they_are_installed()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var now = DateTimeOffset.UtcNow;
        var cwd = home.Combine(".codex");
        var day = Path.Combine(".codex", "sessions", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"),
            DateTime.Now.ToString("dd"));
        home.Write(Path.Combine(day, $"rollout-2026-11-17T09-12-03-{CodexRolloutTests.ThreadId}.jsonl"),
            string.Join("\n",
                CodexRolloutTests.Meta(cwd, time: now.AddMinutes(-10).ToString("O")),
                CodexRolloutTests.UserMessage("Port the importer"),
                CodexRolloutTests.TaskStarted,
                CodexRolloutTests.TaskComplete,
                CodexRolloutTests.TokenCount()) + "\n");
        new AgyStatusStore(new AppPaths(app.Path).AntigravityDir).Write(
            AgyStatusParser.Parse(AntigravityTests.Payload(home.Path, "working"), now, 300, null,
                now.AddMinutes(-5))!);
        var processes = new CodexSessionScannerTests.FakeLister("codex",
            new AgentProcess(200, now.AddMinutes(-11).LocalDateTime, cwd, []));
        var installed = new List<AgentKind>();
        var (sessions, history) = Make(home, app, processes, new FakeProbe(300), installed.Contains, () => now);

        installed.AddRange(AgentKinds.All);
        var scan = sessions.Scan();

        Assert.Equal(AgentKinds.All, scan.Installed);
        Assert.Equal([AgentKind.Antigravity, AgentKind.Codex], scan.Scan.Sessions.Select(s => s.Agent));
        Assert.Equal(SessionStatus.Idle, scan.Scan.Sessions.Single(s => s.Agent == AgentKind.Codex).Status);
        Assert.True(scan.Usage["codex"].FiveHour!.IsReset);
        Assert.Equal("Plus", scan.Usage["codex"].Plan);
        Assert.Equal(["Gemini", "Gemini"], scan.Usage["antigravity"].Windows.Select(w => w.Group));
        Assert.Empty(history.Recent(scan, 5));
        Assert.Equal(AgentKinds.All, scan.SignedIn);
    }

    [Fact]
    public void Antigravity_limits_are_kept_per_subscription_folder()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var now = DateTimeOffset.UtcNow;
        var appPaths = new AppPaths(app.Path);
        var main = AntigravityPaths.For(home.Path);
        var second = appPaths.FolderFor(AgentKind.Antigravity, "second");
        var store = new AgyStatusStore(appPaths.AntigravityDir);
        store.Write(AgyStatusParser.Parse(AntigravityTests.Payload(home.Path), now.AddMinutes(-3), 300, null, null)!);
        store.Write(AgyStatusParser.Parse(AntigravityTests
            .Payload(home.Path, conversation: "dddddddd-abcd-ef01-2345-6789abcdef01")
            .Replace("\"remaining_fraction\": 0.5", "\"remaining_fraction\": 0.1"), now.AddMinutes(-1), 400, null, null,
            second)!);
        var (sessions, history) = Make(home, app, new CodexSessionScannerTests.FakeLister("agy"), new FakeProbe(),
            _ => true, () => now,
            agent => agent == AgentKind.Antigravity
                ? [new SubscriptionFolder("antigravity", main.GeminiDir), new SubscriptionFolder("second", second)]
                : []);

        var scan = sessions.Scan();

        Assert.Equal(50,
            scan.Usage["antigravity"].Windows.Single(w => w.Window == LimitWindow.FiveHour).State.Percent, 6);
        Assert.Equal(90, scan.Usage["second"].Windows.Single(w => w.Window == LimitWindow.FiveHour).State.Percent, 6);
        Assert.Equal("second",
            history.Recent(scan, 5).Single(r => r.SessionId == "dddddddd-abcd-ef01-2345-6789abcdef01").AccountId);
    }

    [Fact]
    public void An_installed_agent_counts_as_signed_in_only_with_a_login_on_disk_or_limit_data()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var (sessions, _) = Make(home, app, new CodexSessionScannerTests.FakeLister("codex"), new FakeProbe(),
            _ => true, () => Now);

        var before = sessions.Scan();
        home.Write(Path.Combine(".codex", "auth.json"), "{}");
        var after = sessions.Scan();

        Assert.Equal(AgentKinds.All, before.Installed);
        Assert.Equal([AgentKind.Claude], before.SignedIn);
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], after.SignedIn);
    }

    [Theory]
    [InlineData(new AgentKind[0])]
    [InlineData(new[] { AgentKind.Codex })]
    public void Only_agents_whose_executable_is_found_count_as_installed_claude_too(AgentKind[] found)
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var (sessions, _) = Make(home, app, new CodexSessionScannerTests.FakeLister("codex"), new FakeProbe(),
            found.Contains, () => Now);

        Assert.Equal(found, sessions.Scan().Installed);
        Assert.Equal(found, sessions.Installed());
        Assert.Equal([AgentKind.Claude, .. found], sessions.AgentsToRead());
    }

    [Fact]
    public void Housekeeping_drops_old_records_and_markers_of_finished_processes()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var appPaths = new AppPaths(app.Path);
        var status = new StatusStore(appPaths.StatusDir);
        status.Write(new StatusRecord("old", "main", null, null, null, null, null, null, Now.AddDays(-30), null));
        status.Write(new StatusRecord("new", "main", null, null, null, null, null, null, Now, null));
        var markers = new LaunchMarkerStore(appPaths.LaunchDir);
        markers.Write(new LaunchMarker(100, "main", Now));
        markers.Write(new LaunchMarker(200, "main", Now));
        var (sessions, _) = Make(home, app, new CodexSessionScannerTests.FakeLister("codex"), new FakeProbe(100),
            _ => false, () => Now);

        sessions.Housekeeping();

        Assert.Equal(["new"], status.ReadAll().Select(r => r.SessionId));
        Assert.NotNull(markers.Read(100));
        Assert.Null(markers.Read(200));
    }

    [Fact]
    public void History_lists_every_finished_session_not_just_the_recent_few()
    {
        using var home = new TempDir();
        using var app = new TempDir();
        var cwd = home.Path.Replace("\\", "\\\\");
        for (var i = 0; i < 8; i++)
            home.Write(Path.Combine(".claude", "projects", "p", $"s{i}.jsonl"),
                $$"""{"type":"ai-title","aiTitle":"Work {{i}}"}""" + "\n" +
                $$"""{"cwd":"{{cwd}}","timestamp":"2026-11-01T10:00:00Z"}""" + "\n");
        var (_, history) = Make(home, app, new CodexSessionScannerTests.FakeLister("codex"), new FakeProbe(),
            _ => false, () => Now);

        var all = history.History(new HashSet<string> { "s0" }, 500);

        Assert.Equal(7, all.Count);
        Assert.DoesNotContain(all, session => session.SessionId == "s0");
    }

    private sealed class FakeProbe(params int[] alive) : IProcessProbe
    {
        public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
        {
            return alive.Contains(pid);
        }
    }
}