using AgentsTray.Core.Config;
using AgentsTray.Core.Design;

namespace AgentsTray.Core.Tests.Config;

public class TileLooksTests
{
    private static readonly TileLook Hidden = new(Hidden: true);
    private static readonly TileLook Blue = new(Color: TileColor.Blue);

    [Fact]
    public void A_subscription_without_an_entry_has_the_default_look()
    {
        Assert.Equal(TileLook.Default, TileLooks.None.For("work"));
        Assert.Null(TileLooks.None.Find("work"));
        Assert.False(TileLooks.None.IsHidden("work"));
        Assert.True(TileLooks.None.IsEmpty);
    }

    [Fact]
    public void With_keeps_a_default_look_and_normalizing_drops_it()
    {
        var looks = TileLooks.None.With("work", Hidden).With("main", TileLook.Default);

        Assert.Equal(TileLook.Default, looks.Find("main"));
        Assert.True(looks.IsHidden("work"));
        Assert.Null(looks.Normalized().Find("main"));
        Assert.Equal(Hidden, looks.Normalized().Find("work"));
    }

    [Fact]
    public void Merging_puts_the_overrides_over_the_looks_and_drops_default_ones()
    {
        var saved = TileLooks.None.With("work", Hidden).With("main", Blue);
        var overrides = TileLooks.None.With("work", TileLook.Default).With("codex", Hidden);

        var merged = saved.Merge(overrides);

        Assert.Null(merged.Find("work"));
        Assert.Equal(Blue, merged.For("main"));
        Assert.True(merged.IsHidden("codex"));
    }

    [Fact]
    public void Showing_all_brings_every_hidden_tile_back_and_keeps_the_colours()
    {
        var looks = TileLooks.None.With("work", Hidden).With("main", new TileLook(true, TileColor.Teal)).With("codex", Blue);

        var shown = looks.ShowingAll();

        Assert.DoesNotContain(shown.Entries, entry => entry.Value.Hidden);
        Assert.Null(shown.Find("work"));
        Assert.Equal(new TileLook(Color: TileColor.Teal), shown.For("main"));
        Assert.Equal(Blue, shown.For("codex"));
    }

    [Fact]
    public void Looks_compare_by_value_whatever_the_order_they_were_set_in()
    {
        var first = TileLooks.None.With("work", Hidden).With("main", Blue);
        var second = TileLooks.None.With("main", Blue).With("work", Hidden);

        Assert.Equal(first, second);
        Assert.True(first == second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.NotEqual(first, second.With("work", TileLook.Default));
        Assert.True(first != TileLooks.None);
    }

    [Fact]
    public void Where_keeps_the_entries_asked_for()
    {
        var looks = TileLooks.None.With("work", Hidden).With("main", Blue);

        var kept = looks.Where((_, look) => look.Hidden);

        Assert.Equal(TileLooks.None.With("work", Hidden), kept);
    }

    [Fact]
    public void Counts_the_hidden_tiles_among_the_given_subscriptions()
    {
        var looks = TileLooks.None.With("work", Hidden).With("gone", Hidden).With("main", Blue);

        Assert.Equal(1, looks.HiddenCount(["main", "work", "codex"]));
    }

    [Fact]
    public void Every_colour_but_none_has_a_tint_in_both_themes()
    {
        foreach (var color in TileColors.All)
        {
            var light = TileColors.Tint(color, light: true);
            var dark = TileColors.Tint(color, light: false);
            Assert.Equal(color == TileColor.None, light is null);
            Assert.Equal(color == TileColor.None, dark is null);
        }
    }

    [Fact]
    public void Colour_codes_read_back_and_unknown_ones_are_none()
    {
        foreach (var color in TileColors.All)
        {
            Assert.Equal(color, TileColors.Parse(TileColors.Code(color)));
        }

        Assert.Equal("blue", TileColors.Code(TileColor.Blue));
        Assert.Equal(TileColor.Blue, TileColors.Parse(" Blue "));
        Assert.Null(TileColors.Parse("magenta"));
        Assert.Null(TileColors.Parse(null));
    }
}
