using AgentsToolkit.Core.Services.StatusLine.Models;
using AgentsToolkit.Core.Services.StatusLine.Records;

namespace AgentsToolkit.Core.Tests.Services.StatusLine;

public class StatusLineParserTests
{
    private const string Full = """
                                {"cwd":"D:\\Projects\\site","session_id":"11111111-2222-4333-8444-555555555555","session_name":"site",
                                 "transcript_path":"C:\\Users\\user\\.claude\\projects\\D--Projects-site\\11111111.jsonl",
                                 "model":{"id":"claude-opus-5-5","display_name":"Opus"},
                                 "context_window":{"total_input_tokens":999999,"context_window_size":1000000,"used_percentage":41.5,
                                   "current_usage":{"input_tokens":15000,"output_tokens":2000,"cache_creation_input_tokens":10000,"cache_read_input_tokens":390000}},
                                 "rate_limits":{"five_hour":{"used_percentage":23.4,"resets_at":1794925000},
                                                "seven_day":{"used_percentage":61,"resets_at":1795400000}}}
                                """;

    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_794_917_000);

    [Trait("Paths", "Windows")]
    [Fact]
    public void Reads_context_and_rate_limits()
    {
        var record = StatusLineParser.Parse(Full, "main", Now);

        Assert.NotNull(record);
        Assert.Equal("11111111-2222-4333-8444-555555555555", record.SessionId);
        Assert.Equal("main", record.AccountId);
        Assert.Equal("claude-opus-5-5", record.Model);
        Assert.Equal(41.5, record.ContextPercent);
        Assert.Equal(1_000_000, record.ContextWindowSize);
        Assert.Equal(415_000, record.UsedTokens);
        Assert.Equal(new RateWindow(23.4, DateTimeOffset.FromUnixTimeSeconds(1794925000)), record.FiveHour);
        Assert.Equal(new RateWindow(61, DateTimeOffset.FromUnixTimeSeconds(1795400000)), record.SevenDay);
        Assert.Equal(Now, record.ObservedAt);
        Assert.Equal(@"D:\Projects\site", record.Cwd);
    }

    [Fact]
    public void Windows_may_be_absent_independently()
    {
        var json = """{"session_id":"abc","rate_limits":{"seven_day":{"used_percentage":5,"resets_at":1795400000}}}""";
        var record = StatusLineParser.Parse(json, "work", Now);

        Assert.NotNull(record);
        Assert.Null(record.FiveHour);
        Assert.NotNull(record.SevenDay);
        Assert.Null(record.ContextPercent);
        Assert.Null(record.UsedTokens);
    }

    [Fact]
    public void Null_current_usage_before_the_first_call_has_no_token_count()
    {
        var json =
            """{"session_id":"abc","context_window":{"context_window_size":200000,"used_percentage":null,"current_usage":null}}""";
        var record = StatusLineParser.Parse(json, "main", Now);

        Assert.NotNull(record);
        Assert.Null(record.UsedTokens);
        Assert.Null(record.ContextPercent);
        Assert.Equal(200_000, record.ContextWindowSize);
    }

    [Theory]
    [InlineData("""{"rate_limits":{}}""")]
    [InlineData("""{"session_id":"../evil"}""")]
    [InlineData("nope")]
    [InlineData("")]
    public void Rejects_input_without_a_safe_session_id(string json)
    {
        Assert.Null(StatusLineParser.Parse(json, "main", Now));
    }

    [Fact]
    public void Clamps_percentages_and_drops_windows_without_a_reset_time()
    {
        var json = """
                   {"session_id":"abc","rate_limits":{"five_hour":{"used_percentage":180,"resets_at":1794925000},
                    "seven_day":{"used_percentage":10}}}
                   """;
        var record = StatusLineParser.Parse(json, "main", Now)!;

        Assert.Equal(100, record.FiveHour!.UsedPercentage);
        Assert.Null(record.SevenDay);
    }

    [Theory]
    [InlineData(null, "main")]
    [InlineData("", "main")]
    [InlineData("work", "work")]
    [InlineData("Bad Id!", "main")]
    public void Account_ids_from_the_environment_are_validated(string? fromEnvironment, string expected)
    {
        Assert.Equal(expected, StatusLineParser.AccountFromEnvironment(fromEnvironment));
    }
}