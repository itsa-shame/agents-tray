using System.Text;
using AgentsToolkit.Cli.Runner.Unix.Pty;

namespace AgentsToolkit.Cli.Tests.Runner.Pty;

public sealed class ScreenModelTests
{
    private const string Esc = "\u001b";

    [Theory]
    [InlineData("ab\r\ncd", "ab\ncd\n")]
    [InlineData("abcdefghijkl", "abcdefghij\nkl\n")]
    [InlineData("1\r\n2\r\n3\r\n4", "2\n3\n4")]
    [InlineData("a\tb", "a       b\n\n")]
    [InlineData("ab\bc", "ac\n\n")]
    public void Plain_text_wraps_and_scrolls(string output, string screen)
    {
        Assert.Equal(screen, Show(output));
    }

    [Theory]
    [InlineData("abc[2;3Hx", "abc\n  x\n")]
    [InlineData("abc[1;2HB", "aBc\n\n")]
    [InlineData("abcdef[3D[K", "abc\n\n")]
    [InlineData("a\r\nb\r\nc[2J[Hz", "z\n\n")]
    [InlineData("a\r\nb\r\nc[H[M", "b\nc\n")]
    [InlineData("a\r\nb[H[L", "\na\nb")]
    [InlineData("abc[H[2P", "c\n\n")]
    [InlineData("abc[H[2@", "  abc\n\n")]
    [InlineData("a\r\nb\r\nc[1;2r[2;1H\r\nx", "b\nx\nc")]
    [InlineData("ab7\r\ncd8X", "abX\ncd\n")]
    [InlineData("abc[2G[2X", "a\n\n")]
    public void The_cursor_and_the_erasing_are_followed(string output, string screen)
    {
        Assert.Equal(screen, Show(output.Replace("[", Esc + "[").Replace("7\r", Esc + "7\r").Replace("8X", Esc + "8X")));
    }

    [Fact]
    public void Colours_titles_modes_and_keyboard_protocols_leave_no_trace()
    {
        Assert.Equal("ab\n\n", Show($"{Esc}]0;title\aa{Esc}[1;38;5;2m{Esc}[?2004h{Esc}[>1u{Esc}[=5;1u{Esc}P+q54{Esc}\\{Esc}(Bb{Esc}[0m"));
    }

    [Fact]
    public void Cells_drawn_one_by_one_make_the_text()
    {
        // As Claude Code draws a changed input: the cells that already show the right character are jumped over.
        Assert.Equal("fix it\n\n", Show($"f_x _t{Esc}[H{Esc}[Ci{Esc}[2Ci"));
    }

    [Fact]
    public void A_character_split_between_two_reads_is_one()
    {
        var model = new ScreenModel(10, 1);
        var bytes = Encoding.UTF8.GetBytes("жук");
        model.Feed(bytes.AsSpan(0, 1));
        model.Feed(bytes.AsSpan(1));

        Assert.Equal("жук", model.Text);
    }

    [Fact]
    public void Wide_characters_take_two_cells()
    {
        Assert.Equal("漢 字 a\n\n", Show("漢字a"));
    }

    [Fact]
    public void A_smaller_window_keeps_what_fits()
    {
        var model = new ScreenModel(10, 3);
        model.Feed("abcdef\r\ngh\r\ni"u8);
        model.Resize(4, 2);
        model.Feed("!"u8);

        Assert.Equal("abcd\ng!", model.Text);
    }

    [Fact]
    public void Random_output_never_throws()
    {
        var random = new Random(7);
        var model = new ScreenModel(7, 3);
        const string alphabet = "\u001b[];?0123456789ABCDEFGHJKLMPSTXrdhlsu@`\r\n\t\bжx漢\a\\";
        for (var i = 0; i < 20_000; i++)
        {
            model.Feed(Encoding.UTF8.GetBytes(alphabet[random.Next(alphabet.Length)].ToString()));
            if (i % 997 == 0) model.Resize(random.Next(1, 12), random.Next(1, 6));
        }

        Assert.NotNull(model.Text);
    }

    private static string Show(string output)
    {
        var model = new ScreenModel(10, 3);
        model.Feed(Encoding.UTF8.GetBytes(output));
        return model.Text;
    }
}
