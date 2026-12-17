using AgentsTray.Core.Services.Subscriptions.Transfer.Formats;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Formats;

public class FrontmatterTests
{
    [Fact]
    public void A_text_without_a_fence_is_all_body()
    {
        var parsed = Frontmatter.Parse("# Title\n\ntext\n");

        Assert.Empty(parsed.Keys);
        Assert.Equal("# Title\n\ntext\n", parsed.Body);
    }

    [Fact]
    public void An_open_fence_is_all_body()
    {
        var parsed = Frontmatter.Parse("---\nname: x\ntext\n");

        Assert.Empty(parsed.Keys);
        Assert.Equal("---\nname: x\ntext\n", parsed.Body);
    }

    [Fact]
    public void Keys_come_in_the_file_order_and_the_body_follows_the_fence()
    {
        var parsed = Frontmatter.Parse("---\r\nname: review\r\ndescription: Reviews a change\r\nallowed-tools: Read, Grep\r\n---\r\n\r\nBody\r\n");

        Assert.Equal(["name", "description", "allowed-tools"], parsed.Keys);
        Assert.Equal("review", parsed.Value("name"));
        Assert.Equal(["Read", "Grep"], parsed.Values("allowed-tools"));
        Assert.Equal("Body\n", parsed.Body);
    }

    [Theory]
    [InlineData("paths:\n  - \"src/**/*.ts\"\n  - 'lib/*.ts'\n")]
    [InlineData("paths: [\"src/**/*.ts\", lib/*.ts]\n")]
    [InlineData("paths: \"src/**/*.ts, lib/*.ts\"\n")]
    [InlineData("paths: src/**/*.ts,lib/*.ts\n")]
    public void A_list_is_read_in_every_way_it_is_written(string field)
    {
        var parsed = Frontmatter.Parse($"---\n{field}---\ntext");

        Assert.Equal(["src/**/*.ts", "lib/*.ts"], parsed.Values("paths"));
    }

    [Fact]
    public void A_nested_map_is_a_key_without_values()
    {
        var parsed = Frontmatter.Parse("---\nname: x\nhooks:\n  PreToolUse:\n    - matcher: Bash\nmetadata:\n  author: someone\n---\ntext");

        Assert.Equal(["name", "hooks", "metadata"], parsed.Keys);
        Assert.Null(parsed.Value("metadata"));
    }

    [Fact]
    public void A_text_value_is_read_as_a_yaml_scalar_in_each_form()
    {
        var parsed = Frontmatter.Parse("""
            ---
            plain: Reviews code, then tests it: fully # still text
            plain-lines: first part,
              second part
            double: "Line one\nLine \"two\"\tend\x41"
            double-lines: "first
              second

              third"
            single: 'it''s, ok'
            literal: |
              one
                two
              three
            folded: >-
              one
              two

              three
            cyrillic: Проверяет код, пишет тесты
            ---
            Body
            """);

        Assert.Equal("Reviews code, then tests it: fully # still text", parsed.Text("plain"));
        Assert.Equal("first part, second part", parsed.Text("plain-lines"));
        Assert.Equal("Line one\nLine \"two\"\tendA", parsed.Text("double"));
        Assert.Equal("first second\nthird", parsed.Text("double-lines"));
        Assert.Equal("it's, ok", parsed.Text("single"));
        Assert.Equal("one\n  two\nthree\n", parsed.Text("literal"));
        Assert.Equal("one two\nthree", parsed.Text("folded"));
        Assert.Equal("Проверяет код, пишет тесты", parsed.Text("cyrillic"));
        Assert.Null(parsed.Text("absent"));
    }

    [Fact]
    public void A_rewrite_replaces_the_fields_and_the_body_and_keeps_every_other_key()
    {
        const string text = "---\nname: reviewer\ndescription: Old one\nmodel: opus\ntools:\n  - Read\n---\n\nOld body\n";

        var result = Frontmatter.Rewrite(text,
            [FrontmatterField.Scalar("name", "reviewer"), FrontmatterField.Scalar("description", "Проверяет, потом тестирует")],
            "New body\n");

        Assert.Equal(
            "---\nname: reviewer\ndescription: \"Проверяет, потом тестирует\"\nmodel: opus\ntools:\n  - Read\n---\n\nNew body\n",
            result);
    }

    [Fact]
    public void A_rewrite_that_changes_nothing_gives_the_text_back_as_it_was()
    {
        const string text = "---\r\nname: reviewer\r\ndescription: Reviews code, then tests\r\n---\r\nBody\r\n";

        var result = Frontmatter.Rewrite(text,
            [FrontmatterField.Scalar("name", "reviewer"), FrontmatterField.Scalar("description", "Reviews code, then tests")],
            "Body\n");

        Assert.Equal(text, result);
    }

    [Fact]
    public void A_rewrite_adds_a_missing_key_and_composes_a_text_without_frontmatter()
    {
        var added = Frontmatter.Rewrite("---\nname: a\n---\nBody\n",
            [FrontmatterField.Scalar("name", "a"), FrontmatterField.Scalar("description", "line\nbreak")], "Body\n");
        var composed = Frontmatter.Rewrite("Body only\n", [FrontmatterField.Scalar("name", "a")], "Body only\n");

        Assert.Equal("---\nname: a\ndescription: \"line\\nbreak\"\n---\n\nBody\n", added);
        Assert.Equal("line\nbreak", Frontmatter.Parse(added).Text("description"));
        Assert.Equal("---\nname: a\n---\n\nBody only\n", composed);
    }

    [Fact]
    public void A_composed_text_reads_back()
    {
        var text = Frontmatter.Compose(
        [
            FrontmatterField.Scalar("trigger", "glob"),
            FrontmatterField.Scalar("globs", "src/**/*.ts,*.md"),
            FrontmatterField.List("paths", ["a \"b\"", "c"])
        ], "\n\nBody\n");

        Assert.Equal("---\ntrigger: glob\nglobs: \"src/**/*.ts,*.md\"\npaths:\n  - \"a \\\"b\\\"\"\n  - \"c\"\n---\n\nBody\n", text);
        var parsed = Frontmatter.Parse(text);
        Assert.Equal("glob", parsed.Value("trigger"));
        Assert.Equal(["src/**/*.ts", "*.md"], parsed.Values("globs"));
        Assert.Equal("Body\n", parsed.Body);
    }
}
