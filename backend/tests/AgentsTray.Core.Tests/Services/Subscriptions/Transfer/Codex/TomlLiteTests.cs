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
    [InlineData("text = \"\"\"\nmany\nlines, never closed\n")]
    [InlineData("text = '''\nnever closed")]
    [InlineData("text = \"open")]
    [InlineData("= \"no key\"")]
    [InlineData("key \"no equals\"")]
    [InlineData("key = \"x\" trailing")]
    public void What_is_not_read_is_refused(string body)
    {
        Assert.Throws<FormatException>(() => TomlLite.Table(body));
    }

    [Fact]
    public void A_file_is_read_with_its_tables_and_the_spans_of_its_keys()
    {
        var text = """""
            name = 'reviewer'  # the agent
            developer_instructions = """
            Line "one" \
                still one
            Проверяй тесты""""
            literal = '''
            C:\path\n'''
            [features]
            shell_tool = false
            [[skills.config]]
            path = "x"
            """"";

        var document = TomlLite.Read(text);

        Assert.Equal(["name", "developer_instructions", "literal", "shell_tool", "path"],
            document.Entries.Select(entry => entry.Pair.Path[0]));
        Assert.Equal(["", "", "", "features", "skills.config"],
            document.Entries.Select(entry => string.Join('.', entry.Table)));
        Assert.Equal(["features", "skills.config"], document.Tables.Select(table => string.Join('.', table)));
        Assert.Equal("Line \"one\" still one\nПроверяй тесты\"", document.Entries[1].Pair.Value);
        Assert.Equal(@"C:\path\n", document.Entries[2].Pair.Value);
        var name = document.Entries[0];
        Assert.Equal("name = 'reviewer'", text[name.Start..name.End]);
    }

    [Fact]
    public void A_line_end_right_after_the_opening_quotes_is_not_in_the_string()
    {
        var document = TomlLite.Read("a = '''\r\nfirst\r\nsecond'''\nb = \"\"\"one\"\"\"");

        Assert.Equal("first\nsecond", document.Entries[0].Pair.Value);
        Assert.Equal("one", document.Entries[1].Pair.Value);
    }

    [Theory]
    [InlineData("Ты проверяешь изменения.\nПотом тесты.\n", "'''\n")]
    [InlineData("It's fine'", "'''\n")]
    [InlineData("Has ''' inside and a \\ backslash \"quoted\"\n", "\"\"\"\n")]
    [InlineData("A bell \a here", "\"\"\"\n")]
    public void A_string_over_several_lines_reads_back(string value, string opening)
    {
        var written = TomlLite.MultilineText(value);

        Assert.StartsWith(opening, written, StringComparison.Ordinal);
        Assert.Equal(value, TomlLite.Read($"key = {written}").Entries[0].Pair.Value);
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
