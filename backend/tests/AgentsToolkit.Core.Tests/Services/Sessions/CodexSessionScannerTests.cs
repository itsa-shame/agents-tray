using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Agents.Codex;
using AgentsToolkit.Core.Services.Sessions.Codex;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Accounts;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

using static AgentsToolkit.Core.Tests.Services.Sessions.CodexRolloutTests;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class CodexSessionScannerTests
{
    private const string Second = "019a8f3c-1d2e-7a10-9b3c-0123456789ad";
    private static readonly DateTime Start = new(2026, 11, 17, 9, 0, 0, DateTimeKind.Utc);

    private static CodexSessionScanner.RolloutThread Thread(string id, string cwd, DateTime started, DateTime written)
    {
        return new CodexSessionScanner.RolloutThread(new CodexRolloutFile($@"D:\codex\{id}.jsonl", id, written, 100),
            new CodexSessionMeta(id, cwd, new DateTimeOffset(started), true));
    }

    [Fact]
    public void A_new_thread_belongs_to_the_newest_process_of_its_folder_that_started_before_it()
    {
        var older = new AgentProcess(10, Start, @"D:\Projects\site", []);
        var newer = new AgentProcess(11, Start.AddMinutes(30), @"D:\Projects\site", []);
        var elsewhere = new AgentProcess(12, Start.AddMinutes(40), @"D:\Projects\docs", []);
        var first = Thread(ThreadId, @"D:\Projects\site", Start.AddMinutes(1), Start.AddMinutes(50));
        var second = Thread(Second, @"D:\Projects\site", Start.AddMinutes(31), Start.AddMinutes(45));

        var pairs = CodexSessionScanner.Match([older, newer, elsewhere], [first, second]);

        Assert.Equal(ThreadId, pairs.Single(p => p.Process.Pid == 10).Thread!.File.ThreadId);
        Assert.Equal(Second, pairs.Single(p => p.Process.Pid == 11).Thread!.File.ThreadId);
        Assert.Null(pairs.Single(p => p.Process.Pid == 12).Thread);
    }

    [Fact]
    public void A_resumed_id_wins_and_a_session_resumed_from_the_picker_takes_the_thread_written_since_it_started()
    {
        var byId = new AgentProcess(20, Start.AddHours(2), @"D:\Projects\site", ["resume", ThreadId]);
        var picker = new AgentProcess(21, Start.AddHours(3), @"D:\Projects\docs", ["resume"]);
        var resumed = Thread(ThreadId, @"D:\Projects\site", Start.AddDays(-3), Start.AddHours(2).AddMinutes(5));
        var oldDocs = Thread(Second, @"D:\Projects\docs", Start.AddDays(-2), Start.AddHours(3).AddMinutes(1));

        var pairs = CodexSessionScanner.Match([byId, picker], [resumed, oldDocs]);

        Assert.Equal(ThreadId, pairs.Single(p => p.Process.Pid == 20).Thread!.File.ThreadId);
        Assert.Equal(Second, pairs.Single(p => p.Process.Pid == 21).Thread!.File.ThreadId);
    }

    [Fact]
    public void Folders_compare_without_trailing_separators_and_an_unknown_process_folder_matches_any()
    {
        Assert.True(CodexSessionScanner.SameFolder(@"D:\Projects\site\", @"D:\Projects\site"));
        Assert.True(CodexSessionScanner.SameFolder(null, @"D:\Projects\site"));
        Assert.False(CodexSessionScanner.SameFolder(@"D:\Projects\docs", @"D:\Projects\site"));
    }

    [Fact]
    public void Scan_lists_live_codex_processes_with_title_context_status_and_the_newest_limits()
    {
        using var home = new TempDir();
        var cwd = home.Combine("site");
        var day = Path.Combine("sessions", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"),
            DateTime.Now.ToString("dd"));
        var started = DateTime.UtcNow.AddMinutes(-10);
        home.Write(Path.Combine(day, $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl"),
            string.Join("\n", Meta(cwd, time: started.AddSeconds(2).ToString("O")), TurnContext,
                UserMessage("Port the importer"), TaskStarted, TokenCount()) + "\n");
        home.Write("session_index.jsonl", $$"""{"id":"{{ThreadId}}","thread_name":"Importer port"}""" + "\n");
        var processes = new FakeLister("codex",
            new AgentProcess(4242, started.ToLocalTime(), cwd, []),
            new AgentProcess(4343, started.ToLocalTime(), cwd, ["app-server"]),
            new AgentProcess(4444, DateTime.Now, home.Combine("docs"), []));
        var scanner = new CodexSessionScanner(new CodexPaths(home.Path), processes, HostOs.Linux);

        var scan = scanner.Scan(DateTimeOffset.UtcNow);

        Assert.Equal(2, scan.Sessions.Count);
        var live = scan.Sessions.Single(s => s.Pid == 4242);
        Assert.Equal(AgentKind.Codex, live.Agent);
        Assert.Equal(ThreadId, live.SessionId);
        Assert.Equal("Importer port", live.Title);
        Assert.Equal(SessionStatus.Busy, live.Status);
        Assert.Equal(cwd, live.Cwd);
        Assert.Equal("codex", live.AccountId);
        Assert.Equal(8, live.ContextPercent);
        Assert.Equal(258_400, live.WindowTokens);
        var fresh = scan.Sessions.Single(s => s.Pid == 4444);
        Assert.Equal("codex-4444", fresh.SessionId);
        Assert.Equal("docs", fresh.Title);
        Assert.Equal(SessionStatus.Idle, fresh.Status);
        Assert.Equal(12, scan.RateLimits["codex"].FiveHour!.UsedPercent);
    }

    [Fact]
    public void A_session_that_asked_the_user_waits_until_the_answer()
    {
        using var home = new TempDir();
        var cwd = home.Combine("site");
        var started = DateTime.UtcNow.AddMinutes(-10);
        var rollout = Path.Combine("sessions", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"),
            DateTime.Now.ToString("dd"), $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl");
        string[] asked =
        [
            Meta(cwd, time: started.AddSeconds(2).ToString("O")), TurnContext, UserMessage("Port the importer"),
            TaskStarted, Question
        ];
        home.Write(rollout, string.Join("\n", asked) + "\n");
        var processes = new FakeLister("codex", new AgentProcess(4242, started.ToLocalTime(), cwd, []));
        var scanner = new CodexSessionScanner(new CodexPaths(home.Path), processes, HostOs.Linux);

        Assert.Equal(SessionStatus.Waiting, scanner.Scan(DateTimeOffset.UtcNow).Sessions.Single().Status);

        home.Write(rollout, string.Join("\n", [.. asked, Answer]) + "\n");

        Assert.Equal(SessionStatus.Busy, scanner.Scan(DateTimeOffset.UtcNow).Sessions.Single().Status);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Recent_lists_finished_user_threads_with_a_title_and_skips_live_and_empty_ones()
    {
        using var home = new TempDir();
        var day = Path.Combine("sessions", "2026", "11", "17");
        const string empty = "019a8f3c-1d2e-7a10-9b3c-0123456789ae";
        home.Write(Path.Combine(day, $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl"),
            string.Join("\n", Meta(@"D:\Projects\site"), UserMessage("Port the importer"), TaskStarted, TaskComplete) +
            "\n");
        home.Write(Path.Combine(day, $"rollout-2026-11-17T10-12-03-{Second}.jsonl"),
            string.Join("\n", Meta(@"D:\Projects\docs", Second), UserMessage("Write docs")) + "\n");
        home.Write(Path.Combine(day, $"rollout-2026-11-17T11-12-03-{empty}.jsonl"),
            Meta(@"D:\Projects\x", empty) + "\n");
        var scanner = new CodexSessionScanner(new CodexPaths(home.Path), new FakeLister("codex"), HostOs.Windows);

        var recent = scanner.Recent(new HashSet<string> { Second }, 5);

        var only = Assert.Single(recent);
        Assert.Equal(ThreadId, only.SessionId);
        Assert.Equal("Port the importer", only.Title);
        Assert.Equal(@"D:\Projects\site", only.Cwd);
        Assert.Equal(AgentKind.Codex, only.Agent);
        Assert.Equal(DateTimeOffset.Parse("2026-11-17T09:13:20.000Z"), only.LastActivity);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void History_reaches_past_the_recent_day_folders_and_carries_the_first_prompt()
    {
        using var home = new TempDir();
        var start = new DateTime(2026, 9, 1);
        for (var i = 0; i < 31; i++)
        {
            var date = start.AddDays(i);
            var id = $"019a8f3c-1d2e-7a10-9b3c-{i:D12}";
            home.Write(
                Path.Combine("sessions", date.ToString("yyyy"), date.ToString("MM"), date.ToString("dd"),
                    $"rollout-{date:yyyy-MM-dd}T09-12-03-{id}.jsonl"),
                string.Join("\n", Meta(@"D:\Projects\site", id), UserMessage($"Prompt {i}\\nwith details")) + "\n");
        }

        var scanner = new CodexSessionScanner(new CodexPaths(home.Path), new FakeLister("codex"), HostOs.Windows);

        var recent = scanner.Recent(new HashSet<string>(), 100);
        var history = scanner.History(new HashSet<string>(), 100);

        Assert.Equal(30, recent.Count);
        Assert.Equal(31, history.Count);
        Assert.Contains(history, session => session.Title == "Prompt 0");
        Assert.Equal("Prompt 0\nwith details", history.Single(session => session.Title == "Prompt 0").PromptText);
    }

    [Fact]
    public void Codex_paths_follow_codex_home()
    {
        using var dir = new TempDir();
        var home = dir.Combine("home");
        var codexHome = dir.Combine("codex-home");

        Assert.Equal(Path.Combine(codexHome, "sessions"), CodexPaths.Resolve(codexHome, home).SessionsDir);
        Assert.Equal(Path.Combine(home, ".codex"), CodexPaths.Resolve("relative", home).Home);
        Assert.Equal(Path.Combine(home, ".codex", "session_index.jsonl"),
            CodexPaths.Resolve(null, home).SessionIndexFile);
        Assert.Equal(Path.Combine(home, ".gemini", "antigravity-cli", "settings.json"),
            AntigravityPaths.For(home).SettingsFile);
        Assert.Equal(Path.Combine(home, ".gemini", "antigravity-cli", "cache", "last_conversations.json"),
            AntigravityPaths.For(home).LastConversationsFile);
    }

    [Fact]
    public void Scan_pairs_processes_and_threads_within_the_codex_folder_of_each_account()
    {
        using var dir = new TempDir();
        var main = new CodexPaths(dir.Combine("main"));
        var work = new CodexPaths(dir.Combine("data", "codex", "work"));
        var cwd = dir.Combine("site");
        var now = DateTime.UtcNow;
        var day = Path.Combine("sessions", DateTime.Now.ToString("yyyy"), DateTime.Now.ToString("MM"),
            DateTime.Now.ToString("dd"));
        // The main account's thread starts after the work account's process: by folder and time alone it would be the work one's.
        dir.Write(Path.Combine("main", day, $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl"),
            string.Join("\n", Meta(cwd, time: now.AddMinutes(-4).ToString("O")), UserMessage("Main task"),
                TokenCount(primary: 12)) + "\n");
        dir.Write(Path.Combine("data", "codex", "work", day, $"rollout-2026-11-17T09-13-03-{Second}.jsonl"),
            string.Join("\n", Meta(cwd, Second, now.AddMinutes(-3).ToString("O")), UserMessage("Work task"),
                TokenCount(primary: 77)) + "\n");
        var processes = new FakeLister("codex",
            new AgentProcess(1, now.AddMinutes(-10).ToLocalTime(), cwd, [])
                { Variables = new Dictionary<string, string>() },
            new AgentProcess(2, now.AddMinutes(-5).ToLocalTime(), cwd, [])
            {
                Variables = new Dictionary<string, string> { ["CODEX_HOME"] = work.Home + Path.DirectorySeparatorChar }
            },
            new AgentProcess(3, now.AddMinutes(-1).ToLocalTime(), cwd, [])
            {
                Variables = new Dictionary<string, string> { ["CODEX_HOME"] = dir.Combine("elsewhere") }
            });
        var homes = new[] { new CodexHome(AccountsState.CodexMainId, main), new CodexHome("work", work) };
        var scanner = new CodexSessionScanner(() => homes, processes, HostOs.Linux, main.Home);

        var scan = scanner.Scan(DateTimeOffset.UtcNow);

        var first = scan.Sessions.Single(s => s.Pid == 1);
        Assert.Equal((ThreadId, "codex"), (first.SessionId, first.AccountId));
        var second = scan.Sessions.Single(s => s.Pid == 2);
        Assert.Equal((Second, "work"), (second.SessionId, second.AccountId));
        var stranger = scan.Sessions.Single(s => s.Pid == 3);
        Assert.Equal(("codex-3", ""), (stranger.SessionId, stranger.AccountId));
        Assert.Equal(12, scan.RateLimits["codex"].FiveHour!.UsedPercent);
        Assert.Equal(77, scan.RateLimits["work"].FiveHour!.UsedPercent);
    }

    [Fact]
    public void
        A_process_without_codex_home_runs_in_the_users_codex_folder_and_one_with_an_unreadable_environment_in_the_main_one()
    {
        using var dir = new TempDir();
        var main = new CodexPaths(dir.Combine("main"));
        var userCodex = new CodexPaths(dir.Combine("user", ".codex"));
        var homes = new[] { new CodexHome(AccountsState.CodexMainId, main), new CodexHome("work", userCodex) };

        Assert.Equal("work",
            CodexSessionScanner
                .HomeOf(new AgentProcess(1, null, null, []) { Variables = new Dictionary<string, string>() }, homes,
                    userCodex.Home)?.AccountId);
        Assert.Equal("codex",
            CodexSessionScanner.HomeOf(new AgentProcess(2, null, null, []), homes, userCodex.Home)?.AccountId);
        Assert.Null(CodexSessionScanner.HomeOf(
            new AgentProcess(3, null, null, [])
                { Variables = new Dictionary<string, string> { ["CODEX_HOME"] = "relative" } }, homes, userCodex.Home));
    }

    [Fact]
    public void Recent_and_history_cover_every_account_and_carry_the_account_of_each_thread()
    {
        using var dir = new TempDir();
        var main = new CodexPaths(dir.Combine("main"));
        var work = new CodexPaths(dir.Combine("work"));
        var cwd = dir.Combine("site");
        dir.Write(Path.Combine("main", "sessions", "2026", "11", "17", $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl"),
            string.Join("\n", Meta(cwd), UserMessage("Main task"), TaskComplete) + "\n");
        dir.Write(Path.Combine("work", "sessions", "2026", "11", "18", $"rollout-2026-11-18T09-12-03-{Second}.jsonl"),
            string.Join("\n", Meta(cwd, Second), UserMessage("Work task"), TaskComplete) + "\n");
        dir.Write(Path.Combine("work", "session_index.jsonl"),
            $$"""{"id":"{{Second}}","thread_name":"Renamed at work"}""" + "\n");
        var homes = new[] { new CodexHome(AccountsState.CodexMainId, main), new CodexHome("work", work) };
        var scanner = new CodexSessionScanner(() => homes, new FakeLister("codex"), HostOs.Linux);

        var recent = scanner.Recent(new HashSet<string>(), 5);
        var history = scanner.History(new HashSet<string> { ThreadId }, 5);

        Assert.Equal([("Main task", "codex"), ("Renamed at work", "work")],
            recent.Select(r => (r.Title, r.AccountId!)).OrderBy(r => r.Item2));
        Assert.Equal(["work"], history.Select(h => h.AccountId!));
    }

    /// <summary>Answers with its processes only when asked for <paramref name="name" />, like the system list by process name.</summary>
    internal sealed class FakeLister(string name, params AgentProcess[] processes) : IProcessLister
    {
        public IReadOnlyList<AgentProcess> List(IReadOnlyList<string> names)
        {
            return names.Contains(name) ? processes : [];
        }
    }
}