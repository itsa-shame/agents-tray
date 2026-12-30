using AgentsToolkit.Cli.Runner.Typing;

namespace AgentsToolkit.Cli.Tests.Runner.Typing;

public sealed class PromptOnScreenTests
{
    private const string Text = "Fix the login page: it's \"broken\" on phones\nand write a test";

    [Fact]
    public void The_beginning_is_found_across_the_input_s_wrapped_rows_and_borders()
    {
        const string screen = "Welcome\n│ > Fix the login      │\n│   page: it's         │\n│   \"broken\" on phones │";

        Assert.Equal(PromptSight.Shown, Sight("Welcome", screen));
    }

    [Fact]
    public void The_end_is_enough_when_the_input_scrolled()
    {
        Assert.Equal(PromptSight.Shown, Sight("Welcome", "  it's broken on phones\n  and write a test"));
    }

    [Theory]
    [InlineData("❯ [Pasted text #1 +39 lines]")]
    [InlineData("❯ [Pasted text #1]")]
    [InlineData("› [Pasted Content 1270 chars]")]
    public void An_agent_s_placeholder_is_a_folded_prompt(string screen)
    {
        Assert.Equal(PromptSight.Folded, Sight("❯ ", screen));
    }

    [Fact]
    public void What_the_screen_showed_before_the_paste_does_not_count()
    {
        const string resumed = "> Fix the login page: it's \"broken\" on phones and write a test\n[Pasted text #1]";

        Assert.Equal(PromptSight.None, Sight(resumed, resumed + "\nTrust this folder?"));
        Assert.Equal(PromptSight.Shown, Sight(resumed, resumed + "\n> Fix the login page: it's \"broken\" on phones"));
    }

    [Fact]
    public void A_text_that_names_a_placeholder_is_shown_not_folded()
    {
        const string text = "Why does it say [Pasted text #1] here?";

        Assert.Equal(PromptSight.Shown, new PromptOnScreen(text, "❯").Look("❯ " + text));
    }

    [Fact]
    public void A_text_without_letters_is_never_taken_for_shown()
    {
        Assert.Equal(PromptSight.None, new PromptOnScreen("?!", "❯").Look("❯ ?!"));
    }

    private static PromptSight Sight(string before, string after)
    {
        return new PromptOnScreen(Text, before).Look(after);
    }
}
