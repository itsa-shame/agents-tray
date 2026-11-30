using AgentsTray.Core.Accounts;
using AgentsTray.Core.Agents;
using AgentsTray.Core.Config;
using AgentsTray.Core.Paths;
using AgentsTray.Core.Platform;
using AgentsTray.Core.Presentation;
using AgentsTray.Core.Sessions;
using AgentsTray.Core.Sessions.Antigravity;
using AgentsTray.Core.Sessions.Processes;
using AgentsTray.Core.Tests.Sessions;
using AgentsTray.Core.Text;
using AgentsTray.Core.Usage;
using Microsoft.Extensions.Logging.Abstractions;

namespace AgentsTray.Core.Tests.Presentation;

public class CardDataTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Fact]
    public void Loads_sessions_usage_and_plan_and_lists_recent_ones_only_when_detailed()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        var cwd = claude.Path;
        claude.Write(Path.Combine("sessions", "100.json"),
            $$"""{"pid":100,"sessionId":"live","cwd":"{{cwd.Replace("\\", "\\\\")}}","startedAt":1000,"status":"busy"}""");
        claude.Write(Path.Combine("projects", "p", "old.jsonl"),
            """{"type":"ai-title","aiTitle":"Old work"}""" + "\n" +
            $$"""{"cwd":"{{cwd.Replace("\\", "\\\\")}}","timestamp":"2026-11-01T10:00:00Z"}""" + "\n");
        claude.Write(".credentials.json", """{"claudeAiOauth":{"subscriptionType":"pro"}}""");
        claude.Write("history.jsonl", $$"""{"project":"{{cwd.Replace("\\", "\\\\")}}"}""" + "\n");
        var appPaths = new AppPaths(app.Path);
        new StatusStore(appPaths.StatusDir).Write(new StatusRecord("live", "main", null, 10, null, null,
            new RateWindow(20, Now.AddHours(1)), null, Now, null));
        var loader = new CardDataLoader(new ClaudePaths(claude.Path), appPaths, new FakeProbe(100),
            NullLogger<CardDataLoader>.Instance, () => Now);

        var brief = loader.Load(false);
        var full = loader.Load(true);

        Assert.Equal("live", Assert.Single(brief.Scan.Sessions).SessionId);
        Assert.Equal("Pro", brief.MainPlan);
        Assert.Equal(20, brief.Usage["main"].FiveHour!.Percent);
        Assert.Empty(brief.Recent);
        Assert.False(brief.Detailed);
        Assert.Equal("Old work", Assert.Single(full.Recent).Title);
        Assert.Equal([cwd], full.RecentFolders);
        Assert.Equal(Now, full.Now);
    }

    [Fact]
    public void Loads_codex_and_antigravity_next_to_claude_when_they_are_installed()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        using var codexHome = new TempDir();
        using var gemini = new TempDir();
        var now = DateTimeOffset.UtcNow;
        var cwd = codexHome.Path;
        var day = Path.Combine("sessions", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"),
            DateTime.Now.ToString("dd"));
        codexHome.Write(Path.Combine(day, $"rollout-2026-11-17T09-12-03-{CodexRolloutTests.ThreadId}.jsonl"),
            string.Join("\n",
                CodexRolloutTests.Meta(cwd, time: now.AddMinutes(-10).ToString("O")),
                CodexRolloutTests.UserMessage("Port the importer"),
                CodexRolloutTests.TaskStarted,
                CodexRolloutTests.TaskComplete,
                CodexRolloutTests.TokenCount()) + "\n");
        var appPaths = new AppPaths(app.Path);
        new AgyStatusStore(appPaths.AntigravityDir).Write(
            AgyStatusParser.Parse(AntigravityTests.Payload(gemini.Path, "working"), now, 300, null,
                now.AddMinutes(-5))!);
        var processes = new CodexSessionScannerTests.FakeLister("codex",
            new AgentProcess(200, now.AddMinutes(-11).LocalDateTime, cwd, []));
        var installed = new List<AgentKind>();
        var others = new OtherAgentSources(new CodexPaths(codexHome.Path),
            new AntigravityPaths(gemini.Combine(".gemini")), processes, HostOs.Linux,
            kind => installed.Contains(kind));
        var loader = new CardDataLoader(new ClaudePaths(claude.Path), appPaths, new FakeProbe(300),
            NullLogger<CardDataLoader>.Instance, () => now, others);

        installed.Add(AgentKind.Claude);
        installed.Add(AgentKind.Codex);
        installed.Add(AgentKind.Antigravity);
        var full = loader.Load(true);

        Assert.Equal(AgentKinds.All, full.Agents);
        Assert.Equal([AgentKind.Antigravity, AgentKind.Codex], full.Scan.Sessions.Select(s => s.Agent));
        Assert.Equal(SessionStatus.Idle, full.Scan.Sessions.Single(s => s.Agent == AgentKind.Codex).Status);
        Assert.True(full.Usage["codex"].FiveHour!.IsReset);
        Assert.Equal("Plus", full.Usage["codex"].Plan);
        Assert.Equal(["Gemini", "Gemini"], full.Usage["antigravity"].Windows.Select(w => w.Group));
        Assert.Empty(full.Recent);
        Assert.Equal(AgentKinds.All, full.SignedIn);
    }

    [Fact]
    public void Antigravity_limits_are_kept_per_subscription_folder()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        using var gemini = new TempDir();
        var now = DateTimeOffset.UtcNow;
        var appPaths = new AppPaths(app.Path);
        var main = new AntigravityPaths(gemini.Combine(".gemini"));
        var second = new AntigravityPaths(appPaths.FolderFor(AgentKind.Antigravity, "second"));
        var store = new AgyStatusStore(appPaths.AntigravityDir);
        store.Write(AgyStatusParser.Parse(AntigravityTests.Payload(gemini.Path), now.AddMinutes(-3), 300, null, null)!);
        store.Write(AgyStatusParser.Parse(AntigravityTests
                .Payload(gemini.Path, conversation: "dddddddd-abcd-ef01-2345-6789abcdef01")
                .Replace("\"remaining_fraction\": 0.5", "\"remaining_fraction\": 0.1"), now.AddMinutes(-1), 400, null,
            null,
            second.GeminiDir)!);
        var others = new OtherAgentSources(new CodexPaths(gemini.Combine(".codex")), main,
            new CodexSessionScannerTests.FakeLister("agy"),
            HostOs.Linux, _ => true)
        {
            AntigravityHomes = () => [new AntigravityHome("antigravity", main), new AntigravityHome("second", second)]
        };
        var loader = new CardDataLoader(new ClaudePaths(claude.Path), appPaths, new FakeProbe(),
            NullLogger<CardDataLoader>.Instance, () => now, others);

        var snapshot = loader.Load(true);

        Assert.Equal(50,
            snapshot.Usage["antigravity"].Windows.Single(w => w.Window == LimitWindow.FiveHour).State.Percent, 6);
        Assert.Equal(90, snapshot.Usage["second"].Windows.Single(w => w.Window == LimitWindow.FiveHour).State.Percent,
            6);
        Assert.Equal("second",
            snapshot.Recent.Single(r => r.SessionId == "dddddddd-abcd-ef01-2345-6789abcdef01").AccountId);
    }

    [Fact]
    public void An_installed_agent_counts_as_signed_in_only_with_a_login_on_disk_or_limit_data()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        using var codexHome = new TempDir();
        using var gemini = new TempDir();
        var others = new OtherAgentSources(new CodexPaths(codexHome.Path),
            new AntigravityPaths(gemini.Combine(".gemini")),
            new CodexSessionScannerTests.FakeLister("codex"), HostOs.Linux, _ => true);
        var loader = new CardDataLoader(new ClaudePaths(claude.Path), new AppPaths(app.Path), new FakeProbe(),
            NullLogger<CardDataLoader>.Instance,
            () => Now, others);

        var before = loader.Load(false);
        codexHome.Write("auth.json", "{}");
        var after = loader.Load(false);

        Assert.Equal(AgentKinds.All, before.Agents);
        Assert.Equal([AgentKind.Claude], before.SignedIn);
        Assert.Equal([AgentKind.Claude, AgentKind.Codex], after.SignedIn);
        Assert.Equal(AgentKinds.All, new DemoData(HostOs.Windows, Now).Load(false).SignedIn);
    }

    [Fact]
    public void Housekeeping_drops_old_records_and_markers_of_finished_processes()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        var appPaths = new AppPaths(app.Path);
        var status = new StatusStore(appPaths.StatusDir);
        status.Write(new StatusRecord("old", "main", null, null, null, null, null, null, Now.AddDays(-30), null));
        status.Write(new StatusRecord("new", "main", null, null, null, null, null, null, Now, null));
        var markers = new LaunchMarkerStore(appPaths.LaunchDir);
        markers.Write(new LaunchMarker(100, "main", Now));
        markers.Write(new LaunchMarker(200, "main", Now));
        var logger = new ListLogger<CardDataLoader>();

        new CardDataLoader(new ClaudePaths(claude.Path), appPaths, new FakeProbe(100), logger, () => Now)
            .Housekeeping();

        Assert.Equal(["new"], status.ReadAll().Select(r => r.SessionId));
        Assert.NotNull(markers.Read(100));
        Assert.Null(markers.Read(200));
        Assert.Contains(logger.Lines,
            line => line.Text.Contains("removed 1 status records and 1 launch markers", StringComparison.Ordinal));
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Demo_data_is_neutral_and_never_saved()
    {
        var demo = new DemoData(HostOs.MacOS, Now);
        var state = demo.State(Language.En);
        var snapshot = demo.Load(true);

        Assert.Equal("/Users/user/Projects/site", state.Config.DefaultFolder);
        Assert.StartsWith("/Users/user", state.Paths.DataDir, StringComparison.Ordinal);
        Assert.Equal(@"C:\Users\user\AppData\Local\AgentsTray",
            new DemoData(HostOs.Windows, Now).State(Language.En).Paths.DataDir);
        Assert.Equal(4, snapshot.Scan.Sessions.Count);
        Assert.Equal(3, snapshot.Recent.Count);
        Assert.Equal(AgentKinds.All, snapshot.Agents);
        Assert.Equal(AgentKinds.All, snapshot.Scan.Sessions.Select(s => s.Agent).Distinct().Order());
        Assert.Contains("codex", snapshot.Usage.Keys);
        Assert.Equal(4, snapshot.Usage["antigravity"].Windows.Count);
        Assert.All(snapshot.Scan.Sessions, s => Assert.StartsWith("/Users/user/Projects/", s.Cwd));
        Assert.Equal(@"D:\Projects\site", new DemoData(HostOs.Windows, Now).Folder("site"));
        Assert.Equal("/home/user", new DemoData(HostOs.Linux, Now).Home);
        Assert.Empty(demo.Load(false).Recent);
        demo.Housekeeping();

        state.UpdateAccounts(AccountsState.Initial(Now));
        Assert.False(File.Exists(state.Paths.AccountsFile));
    }

    [Fact]
    public void History_lists_every_finished_session_not_just_the_recent_few()
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        var cwd = claude.Path.Replace("\\", "\\\\");
        for (var i = 0; i < CardDataLoader.RecentSessionCount + 3; i++)
            claude.Write(Path.Combine("projects", "p", $"s{i}.jsonl"),
                $$"""{"type":"ai-title","aiTitle":"Work {{i}}"}""" + "\n" +
                $$"""{"cwd":"{{cwd}}","timestamp":"2026-11-01T10:00:00Z"}""" + "\n");

        var loader = new CardDataLoader(new ClaudePaths(claude.Path), new AppPaths(app.Path), new FakeProbe(),
            NullLogger<CardDataLoader>.Instance, () => Now);

        var history = loader.History(new HashSet<string> { "s0" });

        Assert.Equal(CardDataLoader.RecentSessionCount + 2, history.Count);
        Assert.DoesNotContain(history, session => session.SessionId == "s0");
    }

    [Fact]
    public void Demo_history_spreads_over_folders_and_agents()
    {
        var demo = new DemoData(HostOs.Windows, Now);

        var history = demo.History(new HashSet<string>());

        Assert.True(history.Count > CardDataLoader.RecentSessionCount);
        Assert.True(history.Select(s => s.Cwd).Distinct().Count() >= 3);
        Assert.Equal(AgentKinds.All, history.Select(s => s.Agent).Distinct().Order());
        Assert.All(history, s => Assert.StartsWith(@"D:\Projects\", s.Cwd));
    }

    [Theory]
    [InlineData(new AgentKind[0], false)]
    [InlineData(new[] { AgentKind.Codex }, true)]
    public void Only_agents_whose_executable_is_found_count_as_installed_claude_too(AgentKind[] found, bool anyAgent)
    {
        using var claude = new TempDir();
        using var app = new TempDir();
        using var codexHome = new TempDir();
        using var gemini = new TempDir();
        var others = new OtherAgentSources(new CodexPaths(codexHome.Path),
            new AntigravityPaths(gemini.Combine(".gemini")),
            new CodexSessionScannerTests.FakeLister("codex"), HostOs.Linux, found.Contains);
        var loader = new CardDataLoader(new ClaudePaths(claude.Path), new AppPaths(app.Path), new FakeProbe(),
            NullLogger<CardDataLoader>.Instance,
            () => Now, others);

        var brief = loader.Load(false);

        Assert.Equal(found, brief.Agents);
        Assert.Equal(anyAgent, brief.AnyAgent);
        Assert.Equal(anyAgent, loader.Load(true).AnyAgent);
    }

    [Fact]
    public void App_state_saves_before_it_publishes()
    {
        using var dir = new TempDir();
        var paths = new AppPaths(dir.Path);
        var state = new AppState(paths, AppConfig.Defaults(dir.Path), AccountsState.Initial(Now));
        var changes = 0;
        state.Changed += (_, _) => changes++;

        state.UpdateConfig(state.Config with { Language = Language.Ru });
        state.UpdateAccounts(AccountsState.Initial(Now) with { DefaultAccountId = "main" });

        Assert.Equal(2, changes);
        Assert.Equal(Language.Ru, new AppConfigStore(paths.ConfigFile).Load(AppConfig.Defaults(dir.Path)).Language);
        Assert.True(File.Exists(paths.AccountsFile));
        Assert.Equal("Агенты", state.Texts.AppTitle);
    }

    private sealed class FakeProbe(params int[] alive) : IProcessProbe
    {
        public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
        {
            return alive.Contains(pid);
        }
    }
}