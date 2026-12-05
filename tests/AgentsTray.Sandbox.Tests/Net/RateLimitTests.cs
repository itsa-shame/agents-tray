using AgentsTray.Sandbox.Agents.Claude;
using AgentsTray.Sandbox.Agents.Codex;

namespace AgentsTray.Sandbox.Tests.Net;

public class RateLimitTests
{
    [Fact]
    public void Claudes_unified_limiter_headers_become_the_status_lines_rate_limits()
    {
        using var response = new HttpResponseMessage();
        response.Headers.Add("anthropic-ratelimit-unified-5h-utilization", "0.42");
        response.Headers.Add("anthropic-ratelimit-unified-5h-reset", "1800000000");
        response.Headers.Add("anthropic-ratelimit-unified-7d-utilization", "0.1");
        response.Headers.Add("anthropic-ratelimit-unified-7d-reset", "1800300000");

        var limits = ClaudeBackend.RateLimits(response)!;

        Assert.Equal(42.0, limits["five_hour"]!["used_percentage"]!.GetValue<double>());
        Assert.Equal(1_800_000_000, limits["five_hour"]!["resets_at"]!.GetValue<long>());
        Assert.Equal(10.0, limits["seven_day"]!["used_percentage"]!.GetValue<double>());
        Assert.Null(ClaudeBackend.RateLimits(new HttpResponseMessage()));
    }

    [Fact]
    public void Codex_limit_headers_become_the_rollouts_rate_limits()
    {
        using var response = new HttpResponseMessage();
        response.Headers.Add("x-codex-primary-used-percent", "37");
        response.Headers.Add("x-codex-primary-window-minutes", "300");
        response.Headers.Add("x-codex-primary-reset-at", "1800000000");
        response.Headers.Add("x-codex-secondary-used-percent", "10.5");
        response.Headers.Add("x-codex-secondary-window-minutes", "10080");
        response.Headers.Add("x-codex-secondary-reset-at", "1800300000");

        var limits = CodexBackend.RateLimits(response)!;

        Assert.Equal("codex", limits["limit_id"]!.GetValue<string>());
        Assert.Equal(37.0, limits["primary"]!["used_percent"]!.GetValue<double>());
        Assert.Equal(300, limits["primary"]!["window_minutes"]!.GetValue<long>());
        Assert.Equal(10_080, limits["secondary"]!["window_minutes"]!.GetValue<long>());
        Assert.Null(CodexBackend.RateLimits(new HttpResponseMessage()));
    }
}
