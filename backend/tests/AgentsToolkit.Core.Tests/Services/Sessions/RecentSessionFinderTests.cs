using AgentsToolkit.Core.Services.Sessions.Claude;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class RecentSessionFinderTests
{
    private static string Transcript(string title, string cwd)
    {
        return $$"""{"type":"user","cwd":"{{cwd.Replace("\\", "\\\\")}}","timestamp":"2026-11-17T10:00:00Z"}""" + "\n" +
               $$"""{"type":"ai-title","aiTitle":"{{title}}"}""" + "\n";
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Lists_finished_sessions_newest_first_without_the_active_ones()
    {
        using var claude = new TempDir();
        var a = claude.Write(@"projects\D--Projects\aaa.jsonl", Transcript("Oldest", @"D:\Projects"));
        var b = claude.Write(@"projects\D--Projects\bbb.jsonl", Transcript("Active", @"D:\Projects"));
        var c = claude.Write(@"projects\C--Users-user\ccc.jsonl", Transcript("Newest", @"C:\Users\user"));
        claude.Write(@"projects\C--Users-user\ccc\subagents\agent-1.jsonl", Transcript("Subagent", @"C:\Users\user"));
        File.SetLastWriteTimeUtc(a, DateTime.UtcNow.AddHours(-3));
        File.SetLastWriteTimeUtc(b, DateTime.UtcNow.AddHours(-2));
        File.SetLastWriteTimeUtc(c, DateTime.UtcNow.AddHours(-1));

        var recent = RecentSessionFinder.Find(claude.Combine("projects"), new HashSet<string> { "bbb" }, 5,
            new TranscriptCache());

        Assert.Equal(["Newest", "Oldest"], recent.Select(r => r.Title));
        Assert.Equal(@"C:\Users\user", recent[0].Cwd);
        Assert.Equal("ccc", recent[0].SessionId);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Skips_transcripts_without_a_folder_and_respects_the_limit()
    {
        using var claude = new TempDir();
        claude.Write(@"projects\x\nocwd.jsonl", """{"type":"ai-title","aiTitle":"No folder"}""" + "\n");
        for (var i = 0; i < 4; i++) claude.Write($@"projects\x\s{i}.jsonl", Transcript($"T{i}", @"D:\Projects"));

        var recent =
            RecentSessionFinder.Find(claude.Combine("projects"), new HashSet<string>(), 2, new TranscriptCache());

        Assert.Equal(2, recent.Count);
        Assert.DoesNotContain(recent, r => r.Title == "No folder");
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Carries_the_first_and_the_last_prompt_for_search()
    {
        using var claude = new TempDir();
        claude.Write(@"projects\D--Projects\p.jsonl", string.Join("\n",
            """{"type":"user","cwd":"D:\\Projects","timestamp":"2026-11-17T10:00:00Z","message":{"role":"user","content":"Port the importer"}}""",
            """{"type":"ai-title","aiTitle":"Importer port"}""",
            """{"type":"last-prompt","lastPrompt":"Now add tests"}""") + "\n");
        claude.Write(@"projects\D--Projects\q.jsonl", string.Join("\n",
            """{"type":"user","cwd":"D:\\Projects","timestamp":"2026-11-17T09:00:00Z","message":{"role":"user","content":"Same prompt"}}""",
            """{"type":"last-prompt","lastPrompt":"Same prompt"}""") + "\n");

        var recent =
            RecentSessionFinder.Find(claude.Combine("projects"), new HashSet<string>(), 5, new TranscriptCache());

        Assert.Equal("Port the importer\nNow add tests", recent.Single(r => r.SessionId == "p").PromptText);
        Assert.Equal("Same prompt", recent.Single(r => r.SessionId == "q").PromptText);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Resumes_in_the_folder_the_session_started_in()
    {
        using var claude = new TempDir();
        claude.Write(@"projects\C--Users-user\moved.jsonl",
            Transcript("Moved around", @"C:\Users\user") + Transcript("Moved around", @"D:\Projects\other"));

        var recent = Assert.Single(RecentSessionFinder.Find(claude.Combine("projects"), new HashSet<string>(), 5,
            new TranscriptCache()));

        Assert.Equal(@"C:\Users\user", recent.Cwd);
    }

    [Fact]
    public void A_missing_projects_folder_is_empty()
    {
        Assert.Empty(RecentSessionFinder.Find(@"Z:\nowhere", new HashSet<string>(), 5, new TranscriptCache()));
    }
}