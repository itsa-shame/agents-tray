using System.Text.Json.Nodes;
using AgentsToolkit.Sandbox.Services.Claude.Models;
using AgentsToolkit.Sandbox.Storage.Claude;

namespace AgentsToolkit.Sandbox.Tests.Storage.Claude;

public sealed class ClaudeSessionFilesTests : IDisposable
{
    private const string SessionId = "11111111-2222-4333-8444-555555555555";
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("at-claude-emu-");

    public void Dispose()
    {
        _folder.Delete(true);
    }

    [Fact]
    public void The_session_file_says_who_runs_where_and_whether_it_is_busy()
    {
        var home = new ClaudeHome(Path.Combine(_folder.FullName, ".claude"));
        var session = new ClaudeSessionFiles(home, SessionId, _folder.FullName, "2.1.0");

        session.WriteSessionFile(ClaudeState.Initial with { Status = "busy", Name = "Build fixes" });

        var file = JsonNode.Parse(File.ReadAllText(home.SessionFile(Environment.ProcessId)))!;
        Assert.Equal(Environment.ProcessId, file["pid"]!.GetValue<int>());
        Assert.Equal(SessionId, file["sessionId"]!.GetValue<string>());
        Assert.Equal(_folder.FullName, file["cwd"]!.GetValue<string>());
        Assert.Equal("busy", file["status"]!.GetValue<string>());
        Assert.Equal("Build fixes", file["name"]!.GetValue<string>());
        Assert.Equal("user", file["nameSource"]!.GetValue<string>());
        Assert.Equal(OperatingSystem.IsWindows(), file["procStart"] is not null);

        session.RemoveSessionFile();
        Assert.False(File.Exists(home.SessionFile(Environment.ProcessId)));
    }

    [Fact]
    public void A_turn_writes_the_prompt_the_reply_with_usage_the_title_and_the_history()
    {
        var home = new ClaudeHome(Path.Combine(_folder.FullName, ".claude"));
        var session = new ClaudeSessionFiles(home, SessionId, @"C:\Users\user\site", "2.1.0");

        var prompt = session.AppendPrompt("Explain the build", null);
        session.AppendReply("OK", "claude-sonnet-4-5", 80_000, prompt);
        session.AppendTitle("Explaining the build");

        Assert.EndsWith(Path.Combine("projects", "C--Users-user-site", SessionId + ".jsonl"), session.TranscriptPath);
        var lines = File.ReadAllLines(session.TranscriptPath).Select(line => JsonNode.Parse(line)!).ToList();
        Assert.Equal(["user", "last-prompt", "assistant", "ai-title"], lines.Select(line => line["type"]!.GetValue<string>()));
        Assert.Equal("Explain the build", lines[0]["message"]!["content"]!.GetValue<string>());
        Assert.Equal(prompt, lines[2]["parentUuid"]!.GetValue<string>());
        Assert.Equal("claude-sonnet-4-5", lines[2]["message"]!["model"]!.GetValue<string>());
        Assert.All(lines, line => Assert.Equal(SessionId, line["sessionId"]!.GetValue<string>()));
        Assert.Equal(@"C:\Users\user\site",
            JsonNode.Parse(File.ReadAllLines(home.HistoryFile).Single())!["project"]!.GetValue<string>());
    }

    [Fact]
    public void Usage_adds_up_to_the_context_and_never_goes_negative()
    {
        foreach (var used in new long[] { 0, 2, 80_000 })
        {
            var usage = ClaudeSessionFiles.Usage(used);
            var total = usage["input_tokens"]!.GetValue<long>() + usage["cache_creation_input_tokens"]!.GetValue<long>() +
                        usage["cache_read_input_tokens"]!.GetValue<long>();
            Assert.Equal(used, total);
            Assert.True(usage["cache_read_input_tokens"]!.GetValue<long>() >= 0);
        }
    }
}
