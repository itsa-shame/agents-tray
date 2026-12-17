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
