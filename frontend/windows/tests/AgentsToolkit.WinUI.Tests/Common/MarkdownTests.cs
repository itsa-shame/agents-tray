using AgentsToolkit.WinUI.Common.Text;

namespace AgentsToolkit.WinUI.Tests.Common;

/// <summary>The Markdown agents write, read into blocks; what is no Markdown stays the text it is.</summary>
public sealed class MarkdownTests
{
    private static (MarkdownBlockKind, int, string, string)[] Blocks(string text)
    {
        return Markdown.Parse(text).Select(block => (block.Kind, block.Level, block.Marker, block.Text)).ToArray();
    }

    [Fact]
    public void Blocks_are_read_by_their_marks()
    {
        Assert.Equal([
            (MarkdownBlockKind.Heading, 2, "", "Порты"),
            (MarkdownBlockKind.Paragraph, 0, "", "one two"),
            (MarkdownBlockKind.ListItem, 0, "•", "a goes on"),
            (MarkdownBlockKind.ListItem, 1, "•", "b"),
            (MarkdownBlockKind.ListItem, 0, "1.", "c"),
            (MarkdownBlockKind.ListItem, 0, "☑", "done"),
            (MarkdownBlockKind.Quote, 0, "", "said"),
            (MarkdownBlockKind.Rule, 0, "", ""),
            (MarkdownBlockKind.Paragraph, 0, "", "end")
        ], Blocks("## Порты\r\none\r\ntwo\r\n\r\n- a\r\n  goes on\r\n  - b\r\n1. c\r\n- [x] done\r\n\r\n> said\r\n\r\n---\r\nend"));
    }

    [Fact]
    public void Code_keeps_its_lines_and_marks_and_an_open_fence_holds_the_rest()
    {
        Assert.Equal([(MarkdownBlockKind.Code, 0, "", "# not a heading\n  **x**"), (MarkdownBlockKind.Paragraph, 0, "", "after")],
            Blocks("```sh\n# not a heading\n  **x**\n```\nafter"));
        Assert.Equal([(MarkdownBlockKind.Code, 0, "", "a\nb")], Blocks("```\na\nb"));
    }

    [Fact]
    public void A_table_lines_its_columns_up()
    {
        var block = Assert.Single(Markdown.Parse("| Name | Port |\n|---|:-:|\n| site | `8080` |\n| a | 1 |"));

        Assert.Equal("Name  Port\n────  ────\nsite  8080\na     1", block.Text);
    }

    [Fact]
    public void A_line_s_look_is_read_and_names_with_underscores_stay()
    {
        Assert.Equal([
            new MarkdownInline("Why:", true), new MarkdownInline(" the "), new MarkdownInline("a_b **c**", IsCode: true),
            new MarkdownInline(" of snake_case_name, 2 * 3 * 4, "), new MarkdownInline("slanted", IsItalic: true),
            new MarkdownInline(" "), new MarkdownInline("other-page", IsItalic: true)
        ], Markdown.Inlines("**Why:** the `a_b **c**` of snake_case_name, 2 * 3 * 4, *slanted* [[other-page]]"));
        Assert.Equal([new MarkdownInline("both", true, true)], Markdown.Inlines("**_both_**"));
    }

    [Fact]
    public void Only_web_addresses_lead_anywhere_and_html_is_text()
    {
        Assert.Equal([
            new MarkdownInline("docs", Url: "https://example.com/a"), new MarkdownInline(" "), new MarkdownInline("file"),
            new MarkdownInline(" "), new MarkdownInline("https://example.com/b", Url: "https://example.com/b"),
            new MarkdownInline(".")
        ], Markdown.Inlines("[docs](https://example.com/a) [file](file:///C:/x.exe) https://example.com/b."));
        Assert.Equal("<script>x</script>", Assert.Single(Markdown.Parse("<script>x</script>")).Text);
    }
}
