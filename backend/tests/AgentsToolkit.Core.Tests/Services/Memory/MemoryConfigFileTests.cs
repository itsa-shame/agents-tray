using AgentsToolkit.Core.Services.Memory.Store;

namespace AgentsToolkit.Core.Tests.Services.Memory;

/// <summary>The store's own configuration file brought to what the tray needs, its other lines left as they are.</summary>
public sealed class MemoryConfigFileTests
{
    private const string Default =
        """
        # ai-memory configuration.
        language = "en"

        # HTTP bind address used by `ai-memory serve`.
        bind = "127.0.0.1:49374"

        # backfill_on_start = true
        #   embedding_provider = "none"           # opt out
        allowed_hosts = ["localhost", "127.0.0.1", "::1"]

        [auth]
        token_pepper = "00ff"
        bearer_token_file = "auth-tokens/default"
        """;

    [Fact]
    public void The_port_is_read_from_the_bind_line()
    {
        Assert.Equal(49374, MemoryConfigFile.Port(Default));
        Assert.Null(MemoryConfigFile.Port("language = \"en\"\n[auth]\nbind = \"127.0.0.1:1\"\n"));
        Assert.Null(MemoryConfigFile.Port("bind = \"127.0.0.1:99999\"\n"));
    }

    [Fact]
    public void The_trays_values_are_set_as_top_level_keys_and_the_rest_stays()
    {
        var text = MemoryConfigFile.With(Default, 50123);

        Assert.Equal(50123, MemoryConfigFile.Port(text));
        var lines = text.Split('\n').Select(line => line.TrimEnd('\r')).ToList();
        var table = lines.FindIndex(line => line.StartsWith('['));
        Assert.Contains("bind = \"127.0.0.1:50123\"", lines.Take(table));
        Assert.Contains("embedding_provider = \"none\"", lines.Take(table));
        Assert.Contains("backfill_on_start = false", lines.Take(table));
        Assert.Contains("# backfill_on_start = true", lines);
        Assert.Contains("token_pepper = \"00ff\"", lines.Skip(table));
        Assert.Contains("bearer_token_file = \"auth-tokens/default\"", lines.Skip(table));
        Assert.DoesNotContain("bind = \"127.0.0.1:49374\"", lines);
    }

    [Fact]
    public void A_second_pass_changes_nothing_and_a_set_value_is_replaced_in_place()
    {
        var once = MemoryConfigFile.With(Default, 50123);

        Assert.Equal(once, MemoryConfigFile.With(once, 50123));

        var edited = once.Replace("embedding_provider = \"none\"", "embedding_provider = \"local\"");
        var again = MemoryConfigFile.With(edited, 50124);
        Assert.Single(again.Split('\n'), line => line.StartsWith("embedding_provider", StringComparison.Ordinal));
        Assert.Contains("embedding_provider = \"none\"", again);
        Assert.Equal(50124, MemoryConfigFile.Port(again));
    }

    [Fact]
    public void A_file_without_a_bind_line_gets_the_keys_at_its_top()
    {
        var text = MemoryConfigFile.With("[auth]\ntoken_pepper = \"00ff\"\n", 50123);

        Assert.StartsWith("bind = \"127.0.0.1:50123\"", text);
        Assert.Equal(50123, MemoryConfigFile.Port(text));
        Assert.True(text.IndexOf("backfill_on_start = false", StringComparison.Ordinal) <
                    text.IndexOf("[auth]", StringComparison.Ordinal));
    }

    [Fact]
    public void Line_endings_are_kept()
    {
        var text = MemoryConfigFile.With("language = \"en\"\r\nbind = \"127.0.0.1:1\"\r\n[auth]\r\n", 50123);

        Assert.DoesNotContain("\n", text.Replace("\r\n", ""));
        Assert.Contains("bind = \"127.0.0.1:50123\"\r\n", text);
    }
}
