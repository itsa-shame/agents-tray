using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents.Antigravity;
using AgentsToolkit.Core.Services.Sessions.Antigravity;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.Sessions.Processes;
using AgentsToolkit.Core.Services.StatusLine.Records;
using AgentsToolkit.Core.Services.Subscriptions.Models;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Sessions;

using static AgentsToolkit.Core.Tests.Services.Sessions.CodexSessionScannerTests;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class AntigravityTests
{
    private const string Conversation = "12345678-abcd-ef01-2345-6789abcdef01";
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-11-17T10:00:00Z");

    private static readonly string Project =
        OperatingSystem.IsWindows() ? @"D:\Projects\my-project" : "/home/user/my-project";

    /// <summary>The documented example payload (antigravity.google/docs/cli/statusline), trimmed.</summary>
    internal static string Payload(string cwd, string state = "idle", string conversation = Conversation,
        string extra = "")
    {
        return $$"""
                 {
                   "cwd": "{{cwd.Replace("\\", "\\\\")}}",
                   "session_id": "{{conversation}}",
                   "conversation_id": "{{conversation}}",
                   "transcript_path": "/home/user/.gemini/antigravity/brain/x/.system_generated/logs/transcript.jsonl",
                   "conversation_title": "Explain the factorial function",
                   "model": { "id": "Gemini 4 Argon (Medium)", "display_name": "Gemini 4 Argon (Medium)", "effort": "medium" },
                   "workspace": { "current_dir": "{{cwd.Replace("\\", "\\\\")}}", "project_dir": "{{cwd.Replace("\\", "\\\\")}}" },
                   "version": "1.4.5",
                   "context_window": {
                     "total_input_tokens": 88244, "total_output_tokens": 61074, "context_window_size": 1048576,
                     "used_percentage": 14.24, "remaining_percentage": 85.76,
                     "current_usage": { "input_tokens": 63382, "output_tokens": 346, "cache_creation_input_tokens": 0, "cache_read_input_tokens": 20857 }
                   },
                   "product": "antigravity",
                   "quota": {
                     "gemini-weekly": { "remaining_fraction": 0.9378, "reset_time": "2026-11-20T07:50:32Z", "reset_in_seconds": 560580 },
                     "gemini-5h": { "remaining_fraction": 0.5, "reset_in_seconds": 3600 },
                     "3p-5h": { "remaining_amount": 12 },
                     "3p-weekly": { "remaining_fraction": 0.2, "disabled": true }
                   },
                   "agent_state": "{{state}}",
                   "plan_tier": "Pro",
                   "email": "developer@example.com"{{extra}}
                 }
                 """;
    }

    [Fact]
    public void The_status_line_payload_gives_conversation_state_context_and_quota()
    {
        var record = AgyStatusParser.Parse(Payload(Project), Now, 4100, 133L, Now.AddMinutes(-5))!;

        Assert.Equal(Conversation, record.Key);
        Assert.Equal(Conversation, record.ConversationId);
        Assert.Equal("Explain the factorial function", record.Title);
        Assert.Equal(Project, record.Cwd);
        Assert.Equal(SessionStatus.Idle, record.Status);
        Assert.Equal("Gemini 4 Argon (Medium)", record.Model);
        Assert.Equal(14.24, record.ContextPercent);
        Assert.Equal(84_239, record.UsedTokens);
        Assert.Equal(1_048_576, record.WindowTokens);
        Assert.Equal("Pro", record.PlanTier);
        Assert.Equal(4100, record.Pid);
        Assert.Equal(133L, record.ProcStart);
        Assert.Equal(["gemini-weekly", "gemini-5h", "3p-weekly"], record.Quota.Select(b => b.Id));
        Assert.Equal(DateTimeOffset.Parse("2026-11-20T07:50:32Z"), record.Quota[0].ResetsAt);
        Assert.Equal(Now.AddHours(1), record.Quota[1].ResetsAt);
        Assert.True(record.Quota[2].Disabled);
    }

    [Theory]
    [InlineData("working", "", SessionStatus.Busy)]
    [InlineData("tool_use", "", SessionStatus.Busy)]
    [InlineData("reviewing", "", SessionStatus.Busy)]
    [InlineData("idle", "", SessionStatus.Idle)]
    [InlineData("initializing", "", SessionStatus.Idle)]
    [InlineData("tool_use", ",\"tool_confirmation_pending\": true", SessionStatus.Waiting)]
    [InlineData("dreaming", "", SessionStatus.Unknown)]
    public void Agent_states_map_to_working_idle_and_waiting(string state, string extra, SessionStatus expected)
    {
        Assert.Equal(expected,
            AgyStatusParser.Parse(Payload(Project, state, extra: extra), Now, 1, null, null)!.Status);
    }

    [Fact]
    public void Before_the_first_conversation_the_record_is_keyed_by_the_process()
    {
        var record = AgyStatusParser.Parse(Payload(Project, conversation: ""), Now, 4100, null, null)!;

        Assert.Equal("pid-4100", record.Key);
        Assert.Null(record.ConversationId);
        Assert.Null(AgyStatusParser.Parse(Payload(Project, conversation: ""), Now, null, null, null));
        Assert.Null(AgyStatusParser.Parse("""{"conversation_id":"abc","cwd":"relative"}""", Now, 1, null, null));
        Assert.Null(AgyStatusParser.Parse("not json", Now, 1, null, null));
    }

    [Fact]
    public void The_store_keeps_one_record_per_conversation_and_drops_the_process_placeholder()
    {
        using var dir = new TempDir();
        var store = new AgyStatusStore(dir.Path);
        store.Write(AgyStatusParser.Parse(Payload(Project, conversation: ""), Now, 4100, null, null)!);
        store.Write(AgyStatusParser.Parse(Payload(Project), Now, 4100, null, null)!);
        store.Write(AgyStatusParser.Parse(Payload(Project, conversation: "aaaaaaaa-abcd-ef01-2345-6789abcdef01"),
            Now.AddDays(-20), 4000, null, null)!);

        var all = store.ReadAll();

        Assert.Equal(2, all.Count);
        Assert.DoesNotContain(all, record => record.Key == "pid-4100");
        Assert.Equal(1, store.Prune(TimeSpan.FromDays(14), Now));
        Assert.Equal(Conversation, Assert.Single(store.ReadAll()).ConversationId);
        Assert.Empty(new AgyStatusStore(dir.Combine("missing")).ReadAll());
    }

    [Fact]
    public void Scan_shows_live_records_and_other_agy_processes_with_their_folder_conversation()
    {
        using var dir = new TempDir();
        var paths = new AntigravityPaths(dir.Combine(".gemini"));
        var store = new AgyStatusStore(dir.Combine("data"));
        var project = dir.Combine("p");
        var other = dir.Combine("other");
        store.Write(AgyStatusParser.Parse(Payload(project, "working"), Now, 4100, null, Now.AddMinutes(-3))!);
        store.Write(AgyStatusParser.Parse(Payload(project, conversation: "bbbbbbbb-abcd-ef01-2345-6789abcdef01"),
            Now.AddMinutes(-60), 3900, null, null)!);
        dir.Write(Path.Combine(".gemini", "antigravity-cli", "cache", "last_conversations.json"),
            $$"""{"{{other.Replace("\\", "\\\\")}}":"cccccccc-abcd-ef01-2345-6789abcdef01"}""");
        var processes = new FakeLister("agy",
            new AgentProcess(4100, DateTime.Now, project, []),
            new AgentProcess(4200, DateTime.Now, other, []),
            new AgentProcess(4300, DateTime.Now, other, ["--bg-updater"]));
        var scanner = new AgySessionScanner(paths, store, processes, new FakeProbe(4100), HostOs.Linux);

        var scan = scanner.Scan(Now);

        Assert.Equal(2, scan.Sessions.Count);
        var live = scan.Sessions.Single(s => s.Pid == 4100);
        Assert.Equal(AgentKind.Antigravity, live.Agent);
        Assert.Equal(SessionStatus.Busy, live.Status);
        Assert.Equal(14, live.ContextPercent);
        Assert.Equal("antigravity", live.AccountId);
        var fallback = scan.Sessions.Single(s => s.Pid == 4200);
        Assert.Equal("cccccccc-abcd-ef01-2345-6789abcdef01", fallback.SessionId);
        Assert.Equal("other", fallback.Title);
        Assert.Equal(SessionStatus.Unknown, fallback.Status);
        Assert.Equal(Conversation, scan.LatestQuota["antigravity"].ConversationId);

        var recent = scanner.Recent(scan.Records, scan.Sessions.Select(s => s.SessionId).ToHashSet(), 5);
        Assert.Equal("bbbbbbbb-abcd-ef01-2345-6789abcdef01", Assert.Single(recent).SessionId);
        Assert.Equal(AgentKind.Antigravity, recent[0].Agent);
        Assert.Equal("antigravity", recent[0].AccountId);
    }

    [Fact]
    public void Records_processes_and_quota_belong_to_the_subscription_whose_folder_agy_runs_on()
    {
        using var dir = new TempDir();
        var main = new AntigravityPaths(dir.Combine(".gemini"));
        var second = new AntigravityPaths(dir.Combine("data", "agy", "second"));
        var store = new AgyStatusStore(dir.Combine("data", "antigravity"));
        var project = dir.Combine("p");
        const string other = "dddddddd-abcd-ef01-2345-6789abcdef01";
        const string cached = "eeeeeeee-abcd-ef01-2345-6789abcdef01";
        store.Write(AgyStatusParser.Parse(Payload(project, "working"), Now, 4100, null, Now.AddMinutes(-3))!);
        store.Write(AgyStatusParser.Parse(Payload(project, conversation: other), Now.AddMinutes(-1), 4200, null,
            Now.AddMinutes(-2),
            second.GeminiDir + Path.DirectorySeparatorChar)!);
        dir.Write(Path.Combine("data", "agy", "second", "antigravity-cli", "cache", "last_conversations.json"),
            $$"""{"{{project.Replace("\\", "\\\\")}}":"{{cached}}"}""");
        var processes = new FakeLister("agy",
            new AgentProcess(4100, DateTime.Now, project, []),
            new AgentProcess(4200, DateTime.Now, project, [$"--gemini_dir={second.GeminiDir}"]),
            new AgentProcess(4300, DateTime.Now, project, ["--gemini_dir", second.GeminiDir]),
            new AgentProcess(4400, DateTime.Now, project, [$"--gemini_dir={dir.Combine("elsewhere")}"]));
        var homes = new[] { new AntigravityHome("antigravity", main), new AntigravityHome("second", second) };
        var scanner = new AgySessionScanner(() => homes, store, processes, new FakeProbe(4100, 4200), HostOs.Linux);

        var scan = scanner.Scan(Now);

        Assert.Equal("antigravity", scan.Sessions.Single(s => s.Pid == 4100).AccountId);
        Assert.Equal("second", scan.Sessions.Single(s => s.Pid == 4200).AccountId);
        var fromArguments = scan.Sessions.Single(s => s.Pid == 4300);
        Assert.Equal(("second", cached), (fromArguments.AccountId, fromArguments.SessionId));
        Assert.Equal("", scan.Sessions.Single(s => s.Pid == 4400).AccountId);
        Assert.Equal(Conversation, scan.LatestQuota["antigravity"].ConversationId);
        Assert.Equal(other, scan.LatestQuota["second"].ConversationId);
        Assert.Equal("second",
            scanner.Recent(scan.Records, new HashSet<string>(), 5).Single(r => r.SessionId == other).AccountId);
    }

    private sealed class FakeProbe(params int[] alive) : IProcessProbe
    {
        public bool IsAlive(int pid, long? procStart, DateTimeOffset? startedAt)
        {
            return alive.Contains(pid);
        }
    }
}