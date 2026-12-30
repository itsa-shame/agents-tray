using AgentsToolkit.WinUI.Common.Text;

namespace AgentsToolkit.WinUI.Tests.Common.Text;

public class MiddleEllipsisTests
{
    private const string Path = @"D:\Projects\clients\site\a-very-long-folder-name";

    [Fact]
    public void Text_that_fits_stays_whole()
    {
        Assert.Equal(Path, MiddleEllipsis.Shorten(Path, Path.Length));
        Assert.Equal(Path, MiddleEllipsis.Shorten(Path, Path.Length + 5));
    }

    [Fact]
    public void A_cut_text_keeps_its_start_and_more_of_its_end()
    {
        // 30 characters kept: a third from the start, two thirds from the end, where a path names its folder.
        var shortened = MiddleEllipsis.Shorten(Path, 30);

        Assert.Equal(@"D:\Project…ery-long-folder-name", shortened);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Nothing_kept_leaves_the_ellipsis(int keep)
    {
        Assert.Equal("…", MiddleEllipsis.Shorten(Path, keep));
    }

    [Fact]
    public void One_kept_character_is_the_last()
    {
        Assert.Equal("…e", MiddleEllipsis.Shorten(Path, 1));
    }

    [Fact]
    public void Empty_text_stays_empty()
    {
        Assert.Equal("", MiddleEllipsis.Shorten("", 0));
    }

    [Fact]
    public void Longest_fit_finds_the_most_characters_that_fit()
    {
        // A made-up measure: every character is 10 wide, the ellipsis too.
        static double Width(string text)
        {
            return text.Length * 10;
        }

        var fitted = MiddleEllipsis.Fit(Path, 205, Width);

        Assert.Equal(20, fitted.Length);
        Assert.Contains("…", fitted);
        Assert.True(Width(fitted) <= 205);
        Assert.True(Width(MiddleEllipsis.Shorten(Path, 20)) > 205);
    }

    [Fact]
    public void Fit_keeps_text_that_fits_untouched()
    {
        Assert.Equal(Path, MiddleEllipsis.Fit(Path, 10_000, text => text.Length * 10));
    }
}