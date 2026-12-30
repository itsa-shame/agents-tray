using AgentsToolkit.Core.Paths;
using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class SessionScannerTests
{
    private static string SessionJson(int pid, string id, string cwd, long startedAt, string status = "idle")
    {
        return
            $$"""{"pid":{{pid}},"sessionId":"{{id}}","cwd":"{{cwd.Replace("\\", "\\\\")}}","startedAt":{{startedAt}},"name":"n{{pid}}","nameSource":"derived","status":"{{status}}"}""";
    }

    private static (SessionScanner Scanner, TempDir Claude, TempDir App) Setup(params int[] alive)
    {
        var claude = new TempDir();
        var app = new TempDir();
        var appPaths = new AppPaths(app.Path);
        var scanner = new SessionScanner(
            () => [new ClaudeHome(AccountsState.MainId, new ClaudePaths(claude.Path))],
            new StatusStore(appPaths.StatusDir),
            new LaunchMarkerStore(appPaths.LaunchDir),
            new FakeProbe(alive),
            new TranscriptCache());
        return (scanner, claude, app);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Lists_live_sessions_newest_first_with_transcript_facts()
    {
        var (scanner, claude, app) = Setup([100, 200]);
        using (claude)
        using (app)
        {
            claude.Write(@"sessions\100.json", SessionJson(100, "aaa", @"D:\Projects\site", 1_000, "busy"));
            claude.Write(@"sessions\200.json", SessionJson(200, "bbb", @"C:\Users\user", 2_000));
            claude.Write(@"sessions\300.json", SessionJson(300, "ccc", @"C:\Users\user", 3_000));
            claude.Write(@"sessions\100.abc.key", "not a session");
            claude.Write(@"projects\D--Projects-site\aaa.jsonl",
                """{"type":"ai-title","aiTitle":"Site work"}""" + "\n");

            var result = scanner.Scan();

            Assert.Equal(["bbb", "aaa"], result.Sessions.Select(s => s.SessionId));
            Assert.Equal("Site work", result.Sessions[1].Title);
            Assert.True(result.Sessions[1].Working);
            Assert.Null(result.Error);
        }
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Finds_transcripts_outside_the_expected_project_folder()
    {
        var (scanner, claude, app) = Setup([100]);
        using (claude)
        using (app)
        {
            claude.Write(@"sessions\100.json", SessionJson(100, "aaa", @"D:\Projects\site", 1_000));
            claude.Write(@"projects\D--Projects\aaa.jsonl", """{"type":"ai-title","aiTitle":"Moved"}""" + "\n");

            Assert.Equal("Moved", Assert.Single(scanner.Scan().Sessions).Title);
        }
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Joins_status_records_and_launch_markers()
    {
        var (scanner, claude, app) = Setup([100]);
        using (claude)
        using (app)
        {
            var appPaths = new AppPaths(app.Path);
            claude.Write(@"sessions\100.json", SessionJson(100, "aaa", @"D:\Projects\site", 1_000));
            new StatusStore(appPaths.StatusDir).Write(
                new StatusRecord("aaa", "main", "claude-opus-5-5", 50, 1_000_000, 500_000,
                    new RateWindow(10, DateTimeOffset.UnixEpoch.AddDays(1)), null, DateTimeOffset.UnixEpoch, null));
            new LaunchMarkerStore(appPaths.LaunchDir).Write(new LaunchMarker(100, "work", DateTimeOffset.UnixEpoch));

            var result = scanner.Scan();

            var session = Assert.Single(result.Sessions);
            Assert.Equal(50, session.ContextPercent);
            Assert.Equal("work", session.AccountId);
            Assert.Single(result.StatusRecords);
        }
    }

    [Fact]
    public void A_missing_sessions_folder_is_simply_empty()
    {
        var (scanner, claude, app) = Setup();
        using (claude)
        using (app)
        {
            var result = scanner.Scan();
            Assert.Empty(result.Sessions);
            Assert.Null(result.Error);
        }
    }

    private sealed class FakeProbe(params int[] alive) : IProcessProbe
    {
        public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
        {
            return alive.Contains(pid);
        }
    }
}