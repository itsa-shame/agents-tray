using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Tests.Design;

public class RowFitTests
{
    [Fact]
    public void Items_that_fit_keep_their_natural_widths()
    {
        var widths = RowFit.Widths([70, 40], [true, true], 8, 200);

        Assert.Equal([70, 40], widths);
    }

    [Fact]
    public void The_last_shrinking_item_gives_up_the_excess_first()
    {
        // 70 + 8 + 40 = 118, 18 too wide: the plan (last) loses 18, the name keeps its width.
        var widths = RowFit.Widths([70, 40], [true, true], 8, 100);

        Assert.Equal([70, 22], widths);
    }

    [Fact]
    public void An_earlier_shrinking_item_gives_up_what_the_last_one_could_not()
    {
        // 50 too wide: the plan goes to nothing (40), the name loses the other 10.
        var widths = RowFit.Widths([70, 40], [true, true], 8, 68);

        Assert.Equal([60, 0], widths);
    }

    [Fact]
    public void Items_that_do_not_shrink_keep_their_width_even_when_the_row_stays_too_wide()
    {
        // A tile's name row: dot 6, configuration mark 9, name 56, spacing 4, in 68.
        var widths = RowFit.Widths([6, 9, 56], [false, false, true], 4, 68);

        Assert.Equal([6, 9, 45], widths);

        var tooNarrow = RowFit.Widths([6, 9, 56], [false, false, true], 4, 10);
        Assert.Equal([6, 9, 0], tooNarrow);
    }

    [Fact]
    public void An_unbounded_row_keeps_every_natural_width()
    {
        var widths = RowFit.Widths([300, 200], [true, true], 8, double.PositiveInfinity);

        Assert.Equal([300, 200], widths);
    }

    [Fact]
    public void An_empty_row_has_no_widths()
    {
        Assert.Empty(RowFit.Widths([], [], 8, 100));
    }

    [Fact]
    public void Natural_widths_and_shrink_flags_must_pair_up()
    {
        Assert.Throws<ArgumentException>(() => RowFit.Widths([70, 40], [true], 8, 100));
    }
}