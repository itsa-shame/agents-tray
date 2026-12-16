using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Formats;

public class MarkedBlockTests
{
    private static readonly MarkedBlock Block = new("<!-- begin -->", "<!-- end -->");

    [Fact]
    public void A_text_without_the_block_has_no_inner_and_stays_whole()
    {
        Assert.Null(Block.Inner("own text\n"));
        Assert.Equal("own text\n", Block.Without("own text\n"));
    }

    [Fact]
    public void The_block_is_added_after_the_text_with_an_empty_line_between()
    {
        Assert.Equal("<!-- begin -->\ninner\n<!-- end -->\n", Block.With(null, "inner"));
        Assert.Equal("own\n\n<!-- begin -->\ninner\n<!-- end -->\n", Block.With("own\n", "\ninner\n"));
        Assert.Equal("own\n\n<!-- begin -->\ninner\n<!-- end -->\n", Block.With("own", "inner"));
    }

    [Fact]
    public void The_block_is_replaced_where_it_is_and_the_rest_stays()
    {
        var text = "before\n\n<!-- begin -->\nold\n<!-- end -->\n\nafter\n";

        Assert.Equal("old", Block.Inner(text));
        Assert.Equal("before\n\n<!-- begin -->\nnew\n<!-- end -->\n\nafter\n", Block.With(text, "new"));
    }

    [Fact]
    public void Without_the_block_no_empty_lines_are_left_at_the_end()
    {
        Assert.Equal("own\n", Block.Without("own\n\n<!-- begin -->\ninner\n<!-- end -->\n"));
        Assert.Equal("", Block.Without("<!-- begin -->\ninner\n<!-- end -->\n"));
        Assert.Equal("before\n\nafter\n", Block.Without("before\n\n<!-- begin -->\ninner\n<!-- end -->\n\nafter\n"));
    }
}
