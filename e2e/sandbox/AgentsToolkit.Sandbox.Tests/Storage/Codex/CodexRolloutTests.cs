using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Storage.Codex;

namespace AgentsToolkit.Sandbox.Tests.Storage.Codex;

public sealed class CodexRolloutTests : IDisposable
{
    private const string ThreadId = "11111111-2222-4333-8444-555555555555";
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-codex-emu-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void A_turn_writes_the_rollout_codex_writes_named_by_the_day_and_thread()
    {
        var home = new CodexHome(Path.Combine(_folder.FullName, ".codex"));
        var rollout = new CodexRollout(home, ThreadId, @"D:\Projects\site", "0.172.0");
        var limits = new JsonObject
        {
            ["limit_id"] = "codex",
            ["primary"] = new JsonObject { ["used_percent"] = 37, ["window_minutes"] = 300, ["resets_at"] = 1_800_000_000 }
        };

        rollout.AppendTurnStart("gpt-5.5-codex", "Fix the tests");
        rollout.AppendTurnEnd("Fixed.", 129_200, 258_400, limits);

        var name = Path.GetFileName(rollout.Path)!;
        Assert.Matches(@"^rollout-\d{4}-\d{2}-\d{2}T\d{2}-\d{2}-\d{2}-" + ThreadId + @"\.jsonl$", name);
        var lines = File.ReadAllLines(rollout.Path!).Select(line => JsonNode.Parse(line)!).ToList();
        Assert.Equal("session_meta", lines[0]["type"]!.GetValue<string>());
        Assert.Equal(ThreadId, lines[0]["payload"]!["id"]!.GetValue<string>());
        Assert.Equal("user", lines[0]["payload"]!["thread_source"]!.GetValue<string>());
        var events = lines.Where(line => line["type"]!.GetValue<string>() == "event_msg")
            .Select(line => line["payload"]!["type"]!.GetValue<string>()).ToList();
        Assert.Equal(["task_started", "user_message", "agent_message", "token_count", "task_complete"], events);
        var tokens = lines.Single(line => line["payload"]?["type"]?.GetValue<string>() == "token_count")["payload"]!;
        Assert.Equal(129_200, tokens["info"]!["last_token_usage"]!["total_tokens"]!.GetValue<long>());
        Assert.Equal(258_400, tokens["info"]!["model_context_window"]!.GetValue<long>());
        Assert.Equal(37, tokens["rate_limits"]!["primary"]!["used_percent"]!.GetValue<int>());
    }

    [Fact]
    public void A_rename_is_a_line_in_the_session_index()
    {
        var home = new CodexHome(Path.Combine(_folder.FullName, ".codex"));

        new CodexRollout(home, ThreadId, @"D:\Projects\site", "0.172.0").Rename("Test fixes");

        var line = JsonNode.Parse(File.ReadAllLines(home.SessionIndexFile).Single())!;
        Assert.Equal(ThreadId, line["id"]!.GetValue<string>());
        Assert.Equal("Test fixes", line["thread_name"]!.GetValue<string>());
    }

    [Fact]
    public void Config_settings_and_switched_off_sections_are_read()
    {
        var home = new CodexHome(_folder.FullName);
        File.WriteAllText(home.ConfigFile,
            "chatgpt_base_url = \"https://proxy.example/backend-api\"\nmodel = \"gpt-5.5-codex\"\n\n[analytics]\nenabled = false\n");

        Assert.Equal("https://proxy.example/backend-api", home.Setting("chatgpt_base_url"));
        Assert.Null(home.Setting("openai_base_url"));
        Assert.True(home.IsOff("analytics", "enabled"));
        Assert.False(home.IsOff("feedback", "enabled"));
    }
}
