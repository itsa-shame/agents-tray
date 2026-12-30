using System.Text.Json;
using AgentsToolkit.Core.Services.Sessions.Helpers;

namespace AgentsToolkit.Core.Tests.Services.Sessions;

public class ContextMathTests
{
    [Theory]
    [InlineData("claude-opus-5-5")]
    [InlineData("claude-sonnet-5-5")]
    [InlineData("claude-haiku-5-5")]
    [InlineData("claude-fable-5-2")]
    [InlineData("claude-opus-4-6")]
    [InlineData("claude-sonnet-4-6")]
    [InlineData("claude-sonnet-4-5[1m]")]
    public void Current_models_have_a_million_tokens(string model)
    {
        Assert.Equal(1_000_000, ContextMath.WindowFor(model, 1000));
    }

    [Theory]
    [InlineData("claude-haiku-4-5")]
    [InlineData("claude-sonnet-4-5")]
    public void Older_models_have_two_hundred_thousand(string model)
    {
        Assert.Equal(200_000, ContextMath.WindowFor(model, 1000));
    }

    [Fact]
    public void Usage_beyond_the_small_window_means_the_large_one()
    {
        Assert.Equal(1_000_000, ContextMath.WindowFor("claude-sonnet-4-5", 300_000));
    }

    [Theory]
    [InlineData("gpt-5")]
    [InlineData("")]
    [InlineData(null)]
    public void Unknown_models_have_no_window(string? model)
    {
        Assert.Null(ContextMath.WindowFor(model, 1000));
    }

    [Theory]
    [InlineData(500_000L, 1_000_000L, 50)]
    [InlineData(1_200_000L, 1_000_000L, 100)]
    [InlineData(0L, 1_000_000L, 0)]
    public void Percent_is_rounded_and_clamped(long used, long window, int expected)
    {
        Assert.Equal(expected, ContextMath.Percent(used, window));
    }

    [Fact]
    public void Percent_needs_both_values()
    {
        Assert.Null(ContextMath.Percent(null, 1_000_000));
        Assert.Null(ContextMath.Percent(10, null));
        Assert.Null(ContextMath.Percent(10, 0));
    }

    [Fact]
    public void Used_tokens_count_the_prompt_cached_or_not_but_not_the_output()
    {
        using var doc = JsonDocument.Parse("""
                                           {"input_tokens": 10, "cache_creation_input_tokens": 200, "cache_read_input_tokens": 3000,
                                            "output_tokens": 99999}
                                           """);
        Assert.Equal(3210, ContextMath.UsedTokens(doc.RootElement));
    }

    [Fact]
    public void Used_tokens_ignore_junk()
    {
        using var doc = JsonDocument.Parse("""{"input_tokens": "lots", "cache_read_input_tokens": -5}""");
        Assert.Equal(0, ContextMath.UsedTokens(doc.RootElement));
        using var notObject = JsonDocument.Parse("[]");
        Assert.Equal(0, ContextMath.UsedTokens(notObject.RootElement));
    }
}