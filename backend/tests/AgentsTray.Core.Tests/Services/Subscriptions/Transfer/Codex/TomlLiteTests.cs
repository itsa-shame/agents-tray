using AgentsTray.Core.Services.Subscriptions.Transfer.Codex;

namespace AgentsTray.Core.Tests.Services.Subscriptions.Transfer.Codex;

public class TomlLiteTests
{
    [Fact]
    public void Strings_arrays_inline_tables_and_other_values_are_read()
    {
        var pairs = TomlLite.Table("""
            command = "npx" # the program
            args = [
              "-y",        # yes
              'C:\Tools\server.js',
            ]
            env = { TOKEN = "a\"b", "MY KEY" = 'v' }
            env.EXTRA = "x"
            startup_timeout_sec = 20
            enabled = true
            """);

        Assert.Equal(["command", "args", "env", "env.EXTRA", "startup_timeout_sec", "enabled"],
            pairs.Select(pair => string.Join('.', pair.Path)));
        Assert.Equal("npx", pairs[0].Value);
        Assert.Equal(["-y", @"C:\Tools\server.js"], Assert.IsType<List<object>>(pairs[1].Value).Cast<string>());
        var env = Assert.IsType<List<TomlLite.Pair>>(pairs[2].Value);
        Assert.Equal(["TOKEN", "MY KEY"], env.Select(pair => pair.Path[0]));
        Assert.Equal("a\"b", env[0].Value);
        Assert.Equal("x", pairs[3].Value);
        Assert.Equal(new TomlLite.Bare("20"), pairs[4].Value);
        Assert.Equal(new TomlLite.Bare("true"), pairs[5].Value);
    }

    [Fact]
    public void Escapes_of_a_basic_string_are_read()
    {
        var pairs = TomlLite.Table("""text = "tab\tline\nquote\" slash\\ \u00e9" """);

        Assert.Equal("tab\tline\nquote\" slash\\ é", pairs[0].Value);
    }

    [Theory]
    [InlineData("text = \"\"\"\nmany\nlines\n\"\"\"")]
    [InlineData("text = \"open")]
    [InlineData("= \"no key\"")]
    [InlineData("key \"no equals\"")]
    [InlineData("key = \"x\" trailing")]
    public void What_is_not_read_is_refused(string body)
    {
        Assert.Throws<FormatException>(() => TomlLite.Table(body));
    }

    [Theory]
    [InlineData("[mcp_servers.docs]", "mcp_servers|docs")]
    [InlineData("  [mcp_servers.\"my server\".env]  # note", "mcp_servers|my server|env")]
    [InlineData("[[profiles]]", "profiles")]
    public void A_header_gives_its_path(string line, string expected)
    {
        Assert.Equal(expected, string.Join('|', TomlLite.Header(line)!));
    }

    [Theory]
    [InlineData("command = \"x\"")]
    [InlineData("[broken")]
    [InlineData("")]
    public void Any_other_line_is_no_header(string line)
    {
        Assert.Null(TomlLite.Header(line));
    }

    [Theory]
    [InlineData(@"C:\Tools\x.exe", @"'C:\Tools\x.exe'")]
    [InlineData("it's", "\"it's\"")]
    [InlineData("a\nb", "\"a\\nb\"")]
    public void A_string_is_literal_where_it_can_be(string value, string expected)
    {
        Assert.Equal(expected, TomlLite.Text(value));
    }

    [Theory]
    [InlineData("API_KEY", "API_KEY")]
    [InlineData("my-server", "my-server")]
    [InlineData("X Header", "'X Header'")]
    public void A_key_is_bare_where_it_can_be(string key, string expected)
    {
        Assert.Equal(expected, TomlLite.Key(key));
    }
}
