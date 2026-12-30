using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Telemetry;

namespace AgentsToolkit.Domain.Tests.Config;

public class TelemetryChoicesTests
{
    [Fact]
    public void Every_switch_is_off_until_it_is_turned_back_on()
    {
        Assert.All(TelemetrySwitches.All, item => Assert.True(TelemetryChoices.None.IsOff(item)));
        Assert.Equal([TelemetrySwitches.ClaudeTelemetry, TelemetrySwitches.ClaudeErrorReports],
            TelemetryChoices.None.OffFor(AgentKind.Claude));
        Assert.Equal([TelemetrySwitches.CodexAnalytics], TelemetryChoices.None.OffFor(AgentKind.Codex));
        Assert.Empty(TelemetryChoices.None.OffFor(AgentKind.Antigravity));
    }

    [Fact]
    public void A_switch_turned_on_and_off_again_leaves_the_same_choices()
    {
        var on = TelemetryChoices.None.With(TelemetrySwitches.ClaudeErrorReports, false);

        Assert.Equal(["claude-error-reports"], on.Allowed);
        Assert.False(on.IsOff(TelemetrySwitches.ClaudeErrorReports));
        Assert.Equal([TelemetrySwitches.ClaudeTelemetry], on.OffFor(AgentKind.Claude));
        Assert.Same(on, on.With(TelemetrySwitches.ClaudeErrorReports, false));
        Assert.Equal(TelemetryChoices.None, on.With(TelemetrySwitches.ClaudeErrorReports, true));
    }

    [Fact]
    public void Unknown_and_repeated_ids_are_dropped_and_order_does_not_matter()
    {
        var read = new TelemetryChoices(["codex-analytics", "gemini-usage", "claude-telemetry", "codex-analytics"]);

        Assert.Equal(["claude-telemetry", "codex-analytics"], read.Allowed);
        Assert.Equal(new TelemetryChoices(["claude-telemetry", "codex-analytics"]), read);
        Assert.Equal(new TelemetryChoices(["claude-telemetry", "codex-analytics"]).GetHashCode(), read.GetHashCode());
    }

    [Fact]
    public void A_switch_shows_what_the_agent_receives()
    {
        Assert.Equal("DISABLE_TELEMETRY=1", TelemetrySwitches.ClaudeTelemetry.Setting);
        Assert.Equal("-c analytics.enabled=false", TelemetrySwitches.CodexAnalytics.Setting);
    }
}
