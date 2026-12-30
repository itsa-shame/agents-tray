using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Models;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class TranscriptReaderTests
{
    private static string Assistant(int input, int cacheRead, string model = "claude-opus-5-5", bool sidechain = false)
    {
        return
            $$$"""{"type":"assistant","isSidechain":{{{(sidechain ? "true" : "false")}}},"cwd":"D:\\Projects\\site","timestamp":"2026-11-17T12:00:00.000Z","message":{"model":"{{{model}}}","usage":{"input_tokens":{{{input}}},"cache_read_input_tokens":{{{cacheRead}}},"output_tokens":5}}""" +
            "}";
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Takes_the_latest_main_thread_usage_and_title()
    {
        var lines = new[]
        {
            """{"type":"ai-title","aiTitle":"Old title"}""",
            Assistant(100, 1000),
            """{"type":"ai-title","aiTitle":"◐ Fixing the tray icon"}""",
            """{"type":"last-prompt","lastPrompt":"make the icon bigger"}""",
            Assistant(200, 400_000),
            Assistant(1, 1, sidechain: true),
            "garbage line"
        };

        var facts = TranscriptReader.FromLines(lines);

        Assert.Equal(400_200, facts.UsedTokens);
        Assert.Equal("claude-opus-5-5", facts.Model);
        Assert.Equal("Fixing the tray icon", facts.AiTitle);
        Assert.Equal("make the icon bigger", facts.LastPrompt);
        Assert.Equal(@"D:\Projects\site", facts.Cwd);
        Assert.Equal(DateTimeOffset.Parse("2026-11-17T12:00:00Z"), facts.LastTimestamp);
    }

    [Fact]
    public void Empty_transcripts_have_no_facts()
    {
        var facts = TranscriptReader.FromLines([]);

        Assert.Null(facts.UsedTokens);
        Assert.Null(facts.Model);
        Assert.Equal("", facts.AiTitle);
        Assert.Null(facts.Cwd);
    }

    [Fact]
    public void Reads_a_file_and_skips_the_cut_line_of_a_tail()
    {
        using var dir = new TempDir();
        var filler = string.Join("\n",
            Enumerable.Range(0, 3000).Select(i => $$"""{"type":"api-request-blob","n":{{i}}}"""));
        var path = dir.Write("t.jsonl",
            filler + "\n" + """{"type":"ai-title","aiTitle":"Title at the end"}""" + "\n" + Assistant(5, 10) + "\n");

        var facts = TranscriptReader.Read(path, [1024, 1 << 20]);

        Assert.Equal("Title at the end", facts.AiTitle);
        Assert.Equal(15, facts.UsedTokens);
    }

    [Fact]
    public void Grows_the_tail_until_the_title_turns_up()
    {
        using var dir = new TempDir();
        var blobs = string.Join("\n",
            Enumerable.Range(0, 200)
                .Select(i => $$"""{"type":"api-request-blob","blob":"{{new string('b', 100)}}"}"""));
        var path = dir.Write("t.jsonl",
            """{"type":"ai-title","aiTitle":"Early title"}""" + "\n" + Assistant(1, 2) + "\n" + blobs + "\n");

        var facts = TranscriptReader.Read(path, [512, 1 << 20]);

        Assert.Equal("Early title", facts.AiTitle);
        Assert.Equal(3, facts.UsedTokens);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Read_also_finds_the_folder_the_session_started_in()
    {
        using var dir = new TempDir();
        var path = dir.Write("t.jsonl",
            """{"type":"mode","mode":"default"}""" + "\n" +
            """{"type":"user","cwd":"C:\\Users\\user","timestamp":"2026-11-17T10:00:00Z"}""" + "\n" +
            """{"type":"user","cwd":"D:\\Projects\\other","timestamp":"2026-11-17T11:00:00Z"}""" + "\n");

        var facts = TranscriptReader.Read(path);

        Assert.Equal(@"C:\Users\user", facts.StartCwd);
        Assert.Equal(@"D:\Projects\other", facts.Cwd);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void The_start_folder_is_looked_for_only_near_the_top()
    {
        using var dir = new TempDir();
        var filler = string.Join("\n",
            Enumerable.Range(0, 200).Select(i => $$"""{"type":"api-request-blob","n":{{i}}}"""));
        var path = dir.Write("t.jsonl", filler + "\n" + """{"type":"user","cwd":"C:\\Users\\user"}""" + "\n");

        Assert.Null(TranscriptReader.ReadStartCwd(path, 1024));
        Assert.Equal(@"C:\Users\user", TranscriptReader.ReadStartCwd(path));
        Assert.Null(TranscriptReader.ReadStartCwd(@"Z:\missing.jsonl"));
    }

    [Fact]
    public void A_missing_file_has_no_facts()
    {
        var facts = TranscriptReader.Read(@"Z:\does\not\exist.jsonl");
        Assert.Equal(TranscriptFacts.Empty, facts);
    }

    [Theory]
    [InlineData("◑ Installing Telegram", "Installing Telegram")]
    [InlineData("✳ Claude Code", "Claude Code")]
    [InlineData("⠙  Fixing tests", "Fixing tests")]
    [InlineData("Plain title", "Plain title")]
    [InlineData("   ", "")]
    [InlineData(null, "")]
    public void Clean_title_strips_status_glyphs(string? raw, string expected)
    {
        Assert.Equal(expected, TranscriptReader.CleanTitle(raw));
    }
}