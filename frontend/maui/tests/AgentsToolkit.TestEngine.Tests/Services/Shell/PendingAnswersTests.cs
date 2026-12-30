using AgentsToolkit.TestEngine.Services.Shell;

namespace AgentsToolkit.TestEngine.Tests.Services.Shell;

public class PendingAnswersTests
{
    [Fact]
    public async Task A_request_waits_for_the_answer_and_says_what_it_is_about()
    {
        var answers = new PendingAnswers<string?>();

        var request = answers.RequestAsync("folder");
        Assert.Equal("folder", answers.Waiting);
        Assert.False(request.IsCompleted);

        Assert.True(answers.Answer(@"D:\Projects\site"));
        Assert.Equal(@"D:\Projects\site", await request);
        Assert.Null(answers.Waiting);
    }

    [Fact]
    public async Task An_early_answer_waits_for_the_next_request()
    {
        var answers = new PendingAnswers<string?>();

        Assert.False(answers.Answer("OK"));

        Assert.Equal("OK", await answers.RequestAsync("dialog"));
    }

    [Fact]
    public async Task Cancelling_ends_every_open_request()
    {
        var answers = new PendingAnswers<string?>();
        var first = answers.RequestAsync(1);
        var second = answers.RequestAsync(2);

        answers.CancelAll(null);

        Assert.Null(await first);
        Assert.Null(await second);
    }
}
