using AgentsToolkit.Core.Services.Sessions.Codex;
using AgentsToolkit.Core.Services.Sessions.Models;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class CodexRolloutTests
{
    internal const string ThreadId = "019a8f3c-1d2e-7a10-9b3c-0123456789ab";

    internal const string TurnContext =
        """{"timestamp":"2026-11-17T09:12:10.000Z","type":"turn_context","payload":{"cwd":"D:\\Projects\\site","model":"gpt-5-codex"}}""";

    internal const string TaskStarted =
        """{"timestamp":"2026-11-17T09:12:10.100Z","type":"event_msg","payload":{"type":"task_started","turn_id":"t1"}}""";

    internal const string TaskComplete =
        """{"timestamp":"2026-11-17T09:13:20.000Z","type":"event_msg","payload":{"type":"task_complete","turn_id":"t1","last_agent_message":"Done."}}""";

    internal const string Question =
        """{"timestamp":"2026-11-17T09:12:40.000Z","type":"response_item","payload":{"type":"function_call","name":"request_user_input","namespace":"message_user","arguments":"{\"questions\":[]}","call_id":"call_q"}}""";

    internal const string Answer =
        """{"timestamp":"2026-11-17T09:13:00.000Z","type":"response_item","payload":{"type":"function_call_output","call_id":"call_q","output":"{}"}}""";

    internal static string Meta(string cwd, string id = ThreadId, string time = "2026-11-17T09:12:03.512Z",
        string extra = "\"source\":\"cli\",\"thread_source\":\"user\"")
    {
        return
            $$$"""{"timestamp":"{{{time}}}","type":"session_meta","payload":{"id":"{{{id}}}","session_id":"{{{id}}}","timestamp":"{{{time}}}","cwd":"{{{cwd.Replace("\\", "\\\\")}}}","originator":"codex_cli_rs","cli_version":"0.169.0",{{{extra}}},"history_mode":"paginated"}}""";
    }

    internal static string UserMessage(string text)
    {
        return
            $$$$"""{"timestamp":"2026-11-17T09:12:09.000Z","type":"event_msg","payload":{"type":"item_completed","thread_id":"{{{{ThreadId}}}}","turn_id":"t1","item":{"type":"UserMessage","id":"u1","content":[{"type":"text","text":"{{{{text}}}}","text_elements":[]}]}}}""";
    }

    internal static string TokenCount(string limitId = "codex", double primary = 12, double secondary = 3)
    {
        return
            $$$$"""{"timestamp":"2026-11-17T09:13:10.004Z","ordinal":41,"type":"event_msg","payload":{"type":"token_count","info":{"total_token_usage":{"input_tokens":48213,"total_tokens":49745},"last_token_usage":{"input_tokens":20110,"cached_input_tokens":19840,"output_tokens":410,"total_tokens":20520},"model_context_window":258400},"rate_limits":{"limit_id":"{{{{limitId}}}}","primary":{"used_percent":{{{{primary}}}},"window_minutes":300,"resets_at":1763380000},"secondary":{"used_percent":{{{{secondary}}}},"window_minutes":10080,"resets_at":1763900000},"plan_type":"plus"}}}""";
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Session_meta_gives_the_thread_folder_and_start()
    {
        var meta = CodexRolloutReader.ParseMeta(Meta(@"D:\Projects\site"))!;

        Assert.Equal(ThreadId, meta.Id);
        Assert.Equal(@"D:\Projects\site", meta.Cwd);
        Assert.Equal(DateTimeOffset.Parse("2026-11-17T09:12:03.512Z"), meta.StartedAt);
        Assert.True(meta.IsUserThread);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Sub_agent_threads_and_broken_lines_are_not_user_sessions()
    {
        var subAgent = CodexRolloutReader.ParseMeta(Meta(@"D:\Projects\site",
            extra: "\"source\":{\"subagent\":\"review\"},\"thread_source\":\"subagent\""))!;

        Assert.False(subAgent.IsUserThread);
        Assert.True(CodexRolloutReader.ParseMeta(Meta(@"D:\Projects\site", extra: "\"model_provider\":\"openai\""))!
            .IsUserThread);
        Assert.False(CodexRolloutReader.ParseMeta(Meta(@"D:\Projects\site",
            extra: $"\"source\":\"cli\",\"parent_thread_id\":\"{ThreadId}\""))!.IsUserThread);
        Assert.Null(
            CodexRolloutReader.ParseMeta("""{"type":"session_meta","payload":{"id":"x y","cwd":"relative"}}"""));
        Assert.Null(CodexRolloutReader.ParseMeta(TurnContext));
        Assert.Null(CodexRolloutReader.ParseMeta("not json"));
    }

    [Fact]
    public void The_tail_tells_a_running_turn_context_model_and_limits()
    {
        var facts = CodexRolloutReader.FromLines([
            Meta(@"D:\Projects\site"), TurnContext, UserMessage("Fix it"), TaskStarted, TokenCount()
        ]);

        Assert.True(facts.Busy);
        Assert.Equal(20_520, facts.UsedTokens);
        Assert.Equal(258_400, facts.WindowTokens);
        Assert.Equal("gpt-5-codex", facts.Model);
        Assert.Equal(12, facts.RateLimits!.FiveHour!.UsedPercent);
        Assert.Equal(300, facts.RateLimits.FiveHour.WindowMinutes);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1763380000), facts.RateLimits.FiveHour.ResetsAt);
        Assert.Equal(10080, facts.RateLimits.Weekly!.WindowMinutes);
        Assert.Equal("plus", facts.RateLimits.PlanType);
        Assert.Equal(DateTimeOffset.Parse("2026-11-17T09:13:10.004Z"), facts.RateLimits.ObservedAt);
        Assert.Equal(DateTimeOffset.Parse("2026-11-17T09:13:10.004Z"), facts.LastTimestamp);
    }

    [Fact]
    public void A_completed_turn_is_idle_and_a_tail_without_turns_is_unknown()
    {
        Assert.False(CodexRolloutReader.FromLines([TaskStarted, TokenCount(), TaskComplete]).Busy);
        Assert.False(CodexRolloutReader
            .FromLines([TaskStarted, """{"type":"event_msg","payload":{"type":"turn_aborted"}}"""]).Busy);
        Assert.Null(CodexRolloutReader.FromLines([TokenCount()]).Busy);
        Assert.Equal(CodexTailFacts.Empty, CodexRolloutReader.FromLines([]));
    }

    [Fact]
    public void A_question_without_its_answer_waits_for_the_user()
    {
        const string command =
            """{"type":"response_item","payload":{"type":"function_call","name":"exec_command","arguments":"{}","call_id":"call_c"}}""";

        Assert.True(CodexRolloutReader.FromLines([TaskStarted, Question, TokenCount()]).AsksUser);
        Assert.False(CodexRolloutReader.FromLines([TaskStarted, Question, Answer]).AsksUser);
        Assert.False(CodexRolloutReader.FromLines([TaskStarted, command]).AsksUser);
        Assert.False(CodexRolloutReader
            .FromLines([TaskStarted, Question, """{"type":"event_msg","payload":{"type":"turn_aborted"}}"""]).AsksUser);
    }

    [Fact]
    public void Limits_of_another_family_are_skipped_for_the_default_one()
    {
        var facts = CodexRolloutReader.FromLines([TokenCount("codex", 40), TokenCount("codex_spark", 99)]);

        Assert.Equal(40, facts.RateLimits!.FiveHour!.UsedPercent);
        Assert.Null(CodexRolloutReader.FromLines([TokenCount("codex_spark")]).RateLimits);
    }

    [Fact]
    public void Api_key_sessions_without_windows_have_no_limits()
    {
        const string line =
            """{"timestamp":"2026-11-17T09:13:10Z","type":"event_msg","payload":{"type":"token_count","info":null,"rate_limits":{"limit_id":"codex","primary":null,"secondary":null}}}""";

        var facts = CodexRolloutReader.FromLines([line]);

        Assert.Null(facts.RateLimits);
        Assert.Null(facts.UsedTokens);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void The_first_prompt_comes_from_paginated_or_legacy_events_without_the_files_preamble()
    {
        using var dir = new TempDir();
        var paginated = dir.Write("a.jsonl",
            string.Join("\n", Meta(@"D:\Projects\site"), TurnContext, UserMessage("Fix the login test"), TaskStarted) +
            "\n");
        var legacy = dir.Write("b.jsonl", Meta(@"D:\Projects\site") + "\n"
                                                                    + """{"type":"event_msg","payload":{"type":"user_message","message":"# Files mentioned by the user:\n\n## a.cs\n\n## My request:\nRename the class"}}""" +
                                                                    "\n");
        var empty = dir.Write("c.jsonl", Meta(@"D:\Projects\site") + "\n");

        Assert.Equal("Fix the login test", CodexRolloutReader.ReadFirstPrompt(paginated));
        Assert.Equal("Rename the class", CodexRolloutReader.ReadFirstPrompt(legacy));
        Assert.Null(CodexRolloutReader.ReadFirstPrompt(empty));
        Assert.Equal(ThreadId, CodexRolloutReader.ReadMeta(paginated)!.Id);
        Assert.Null(CodexRolloutReader.ReadMeta(dir.Combine("missing.jsonl")));
    }

    [Fact]
    public void Rollouts_are_listed_newest_first_from_the_day_folders()
    {
        using var dir = new TempDir();
        const string other = "019a8f3c-1d2e-7a10-9b3c-0123456789ac";
        var old = dir.Write(Path.Combine("2026", "11", "16", $"rollout-2026-11-16T10-00-00-{other}.jsonl"), "{}");
        var recent = dir.Write(Path.Combine("2026", "11", "17", $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl"), "{}");
        dir.Write(Path.Combine("2026", "11", "17", $"rollout-2026-11-17T09-12-03-{ThreadId}.jsonl.zst"), "");
        dir.Write(Path.Combine("2026", "11", "17", "notes.txt"), "");
        dir.Write(Path.Combine("2026", "xx", "01", $"rollout-2026-11-01T09-12-03-{ThreadId}.jsonl"), "{}");
        File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddHours(-1));

        var files = CodexRolloutFiles.Recent(dir.Path, 7);
        var newestDayOnly = CodexRolloutFiles.Recent(dir.Path, 1);

        Assert.Equal([recent, old], files.Select(f => f.Path));
        Assert.Equal([ThreadId, other], files.Select(f => f.ThreadId));
        Assert.Equal(recent, Assert.Single(newestDayOnly).Path);
        Assert.Empty(CodexRolloutFiles.Recent(dir.Combine("missing"), 7));
    }

    [Fact]
    public void Thread_names_take_the_last_rename()
    {
        var names = CodexSessionIndex.Parse(
        [
            $$"""{"id":"{{ThreadId}}","thread_name":"First","updated_at":"2026-11-17T09:00:00Z"}""",
            $$"""{"id":"{{ThreadId}}","thread_name":"Login fix","updated_at":"2026-11-17T10:00:00Z"}""",
            """{"id":"bad id","thread_name":"x"}""",
            "garbage"
        ]);

        Assert.Equal("Login fix", Assert.Single(names).Value);
    }
}