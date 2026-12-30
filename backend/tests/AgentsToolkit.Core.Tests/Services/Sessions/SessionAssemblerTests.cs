using AgentsToolkit.Core.Services.Sessions.Helpers;
using AgentsToolkit.Core.Services.Sessions.Models;
using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Domain.Sessions;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class SessionAssemblerTests
{
    private static readonly DateTimeOffset Started = DateTimeOffset.FromUnixTimeSeconds(1_794_900_000);

    private static SessionFile File(string name = "site-9f", bool custom = false,
        SessionStatus status = SessionStatus.Idle)
    {
        return new SessionFile(4242, "abc", @"D:\Projects\site", Started, null, name, custom, status, "interactive",
            "cli");
    }

    private static TranscriptFacts Facts(string aiTitle = "", string? lastPrompt = null, long? used = 100_000)
    {
        return new TranscriptFacts(used, "claude-opus-5-5", aiTitle, @"D:\Projects\site", null, lastPrompt);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Prefers_the_ai_title_and_computes_context_from_the_transcript()
    {
        var session = SessionAssembler.Build(File(status: SessionStatus.Busy), Facts("Fixing tests"), null, null);

        Assert.Equal("Fixing tests", session.Title);
        Assert.True(session.Working);
        Assert.Equal(10, session.ContextPercent);
        Assert.Equal(100_000, session.UsedTokens);
        Assert.Equal(1_000_000, session.WindowTokens);
        Assert.Equal("main", session.AccountId);
        Assert.Equal("site", session.FolderName);
    }

    [Fact]
    public void A_name_the_user_chose_wins_over_the_ai_title()
    {
        var session = SessionAssembler.Build(File("release prep", true), Facts("Something else"), null, null);
        Assert.Equal("release prep", session.Title);
    }

    [Trait("Paths", "Windows")]
    [Fact]
    public void Falls_back_to_the_last_prompt_then_the_derived_name()
    {
        var longPrompt = "please look at the tray icon\nand also the card " + new string('x', 200);

        Assert.Equal("please look at the tray icon",
            SessionAssembler.Build(File(), Facts(lastPrompt: longPrompt), null, null).Title);
        Assert.Equal("site-9f", SessionAssembler.Build(File(), Facts(), null, null).Title);
        Assert.Equal("site", SessionAssembler.Build(File(""), null, null, null).Title);
    }

    [Fact]
    public void Status_line_data_beats_the_transcript_estimate()
    {
        var status = new StatusRecord("abc", "work", "claude-opus-5-5", 41.6, 1_000_000, 416_000, null, null, Started,
            null);

        var session = SessionAssembler.Build(File(), Facts(used: 5), status, null);

        Assert.Equal(42, session.ContextPercent);
        Assert.Equal(416_000, session.UsedTokens);
        Assert.Equal("work", session.AccountId);
    }

    [Fact]
    public void The_launch_marker_names_the_account_first()
    {
        var status = new StatusRecord("abc", "main", null, null, null, null, null, null, Started, null);
        var marker = new LaunchMarker(4242, "work", Started);

        Assert.Equal("work", SessionAssembler.Build(File(), null, status, marker).AccountId);
    }

    [Fact]
    public void No_data_means_no_percentage()
    {
        var session = SessionAssembler.Build(File(), null, null, null);

        Assert.Null(session.ContextPercent);
        Assert.Null(session.UsedTokens);
        Assert.Null(session.WindowTokens);
    }
}