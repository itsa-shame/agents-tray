using AgentsToolkit.Core.Services.Agents.Claude;
using AgentsToolkit.Core.Services.Sessions.Claude;
using AgentsToolkit.Core.Services.Sessions.Models;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class TranscriptCacheTests
{
    [Fact]
    public void Rereads_a_transcript_only_after_it_changed()
    {
        using var dir = new TempDir();
        var path = dir.Write("t.jsonl", """{"type":"ai-title","aiTitle":"First"}""" + "\n");
        var cache = new TranscriptCache();

        Assert.Equal("First", cache.Get(path).AiTitle);

        File.AppendAllText(path, """{"type":"ai-title","aiTitle":"Second title"}""" + "\n");
        File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddSeconds(5));

        Assert.Equal("Second title", cache.Get(path).AiTitle);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void A_missing_transcript_is_empty_and_locations_are_remembered()
    {
        using var claude = new TempDir();
        var cache = new TranscriptCache();
        var paths = new ClaudePaths(claude.Path);

        Assert.Equal(TranscriptFacts.Empty, cache.Get(claude.Combine("none.jsonl")));
        Assert.Null(cache.Locate(paths, "abc", ""));

        var path = claude.Write(@"projects\D--Projects\abc.jsonl", "");
        Assert.Equal(path, cache.Locate(paths, "abc", ""));
        Assert.Equal(path, cache.Locate(paths, "abc", @"C:\elsewhere"));
    }
}