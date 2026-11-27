using AgentsTray.Core.Agents;
using AgentsTray.Core.Presentation;

namespace AgentsTray.Core.Tests.Presentation;

public class TileLayoutTests
{
    [Theory]
    [InlineData(0, TileMode.Row)]
    [InlineData(4, TileMode.Row)]
    [InlineData(5, TileMode.TwoRows)]
    [InlineData(16, TileMode.TwoRows)]
    [InlineData(17, TileMode.List)]
    public void Until_one_is_chosen_the_view_follows_the_number(int count, TileMode expected) =>
        Assert.Equal(expected, TileLayout.DefaultView(count));

    [Fact]
    public void Tiles_stay_one_row_that_scrolls_past_four()
    {
        Assert.Equal(new TileLayout(TileMode.Row, [4]), TileLayout.For(4, TileMode.Row));
        Assert.False(TileLayout.For(4, TileMode.Row).Scrolls);
        Assert.Equal(new TileLayout(TileMode.Row, [6]), TileLayout.For(6, TileMode.Row));
        Assert.True(TileLayout.For(6, TileMode.Row).Scrolls);
    }

    [Theory]
    [InlineData(1, new[] { 1 })]
    [InlineData(5, new[] { 3, 2 })]
    [InlineData(9, new[] { 5, 4 })]
    [InlineData(16, new[] { 8, 8 })]
    [InlineData(19, new[] { 10, 9 })]
    public void Icons_are_two_rows_the_longer_first(int count, int[] rows)
    {
        var layout = TileLayout.For(count, TileMode.TwoRows);

        Assert.Equal(TileMode.TwoRows, layout.Mode);
        Assert.Equal(rows, layout.Rows);
        Assert.Equal(count > TileLayout.TwoRowsMax, layout.Scrolls);
    }

    [Fact]
    public void The_list_has_no_rows_and_never_scrolls_sideways()
    {
        Assert.Equal(new TileLayout(TileMode.List, []), TileLayout.For(3, TileMode.List));
        Assert.False(TileLayout.For(30, TileMode.List).Scrolls);
        Assert.Empty(TileLayout.For(0, TileMode.TwoRows).Rows);
    }

    [Theory]
    [InlineData(4, 5, TileMode.Row, TileMode.TwoRows)]
    [InlineData(4, 17, TileMode.Row, TileMode.List)]
    [InlineData(16, 17, TileMode.Row, TileMode.List)]
    [InlineData(16, 17, TileMode.TwoRows, TileMode.List)]
    public void Reaching_a_limit_switches_to_the_next_view_once(int previous, int count, TileMode view, TileMode expected) =>
        Assert.Equal(expected, TileLayout.AutoSwitch(previous, count, view));

    [Theory]
    [InlineData(5, 6, TileMode.Row)]
    [InlineData(4, 5, TileMode.TwoRows)]
    [InlineData(4, 5, TileMode.List)]
    [InlineData(17, 18, TileMode.TwoRows)]
    [InlineData(6, 5, TileMode.Row)]
    [InlineData(5, 5, TileMode.Row)]
    public void A_chosen_view_stays_when_no_limit_is_crossed_upward(int previous, int count, TileMode view) =>
        Assert.Null(TileLayout.AutoSwitch(previous, count, view));

    [Fact]
    public void Splits_items_by_the_rows()
    {
        Assert.Equal([[1, 2, 3, 4], [5, 6, 7]], TileLayout.For(7, TileMode.TwoRows).Split(Enumerable.Range(1, 7).ToList()));
    }

    [Theory]
    [InlineData("", true)]
    [InlineData("  ", true)]
    [InlineData("work", true)]
    [InlineData("WORK codex", true)]
    [InlineData("plus", true)]
    [InlineData("work claude", false)]
    [InlineData("personal", false)]
    public void Search_needs_every_term_in_the_name_agent_or_plan(string query, bool expected)
    {
        var row = new AccountRow("work", "Work", "Codex · Plus", false, true, ValueList<LimitRow>.Empty, null, "")
        {
            Agent = AgentKind.Codex,
            PlanName = "Plus",
        };

        Assert.Equal(expected, TileLayout.Matches(row, query));
    }
}
