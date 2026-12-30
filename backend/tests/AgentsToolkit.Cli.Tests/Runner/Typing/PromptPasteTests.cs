using AgentsToolkit.Cli.Runner.Typing;

namespace AgentsToolkit.Cli.Tests.Runner.Typing;

public sealed class PromptPasteTests
{
    private const string Start = "\u001b[200~";
    private const string End = "\u001b[201~";

    [Theory]
    [InlineData("one\ntwo", "one\rtwo")]
    [InlineData("one\r\ntwo\rthree", "one\rtwo\rthree")]
    [InlineData("\n  indented\tkept\n\n", "  indented\tkept")]
    [InlineData("Привет, \"мир\" `x` $y", "Привет, \"мир\" `x` $y")]
    public void The_text_is_one_paste_with_the_terminal_s_line_breaks(string text, string pasted)
    {
        Assert.Equal(Start + pasted + End, PromptPaste.Of(text));
    }

    [Theory]
    [InlineData("a\u001b[201~\rb")]
    [InlineData("a\u009b201~\rb")]
    [InlineData("a\u0003\u0000\u007f\rb")]
    public void No_control_character_of_the_text_can_end_the_paste_or_press_a_key(string text)
    {
        var paste = PromptPaste.Of(text)!;
        var inside = paste[Start.Length..^End.Length];

        Assert.DoesNotContain(inside, c => char.IsControl(c) && c != '\r');
        Assert.EndsWith("\rb", inside, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" \r\n\t")]
    [InlineData("\u001b\u0007")]
    public void A_text_with_nothing_to_show_makes_no_paste(string text)
    {
        Assert.Null(PromptPaste.Of(text));
    }
}
