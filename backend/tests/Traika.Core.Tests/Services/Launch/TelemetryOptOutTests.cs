using Traika.Core.Services.Launch.Commands;
using Traika.Domain.Agents;
using Traika.Domain.Config;
using Traika.Domain.Launch.Telemetry;
using Traika.Domain.Processes;

namespace Traika.Core.Tests.Services.Launch;

public class TelemetryOptOutTests
{
    private static ProcessStartSpec Spec(params string[] arguments)
    {
        return new ProcessStartSpec("agent", arguments,
            new Dictionary<string, string?> { ["DISABLE_TELEMETRY"] = "0", ["TRAIKA_ACCOUNT"] = "work" }, "/home/user");
    }

    [Fact]
    public void Claude_gets_both_variables_over_what_it_had()
    {
        var spec = TelemetryOptOut.Apply(Spec("--resume", "x"), AgentKind.Claude, TelemetryChoices.None);

        Assert.Equal("1", spec.Environment["DISABLE_TELEMETRY"]);
        Assert.Equal("1", spec.Environment["DISABLE_ERROR_REPORTING"]);
        Assert.Equal("work", spec.Environment["TRAIKA_ACCOUNT"]);
        Assert.Equal(["--resume", "x"], spec.Arguments);
    }

    [Fact]
    public void Codex_gets_its_option_before_any_subcommand()
    {
        var spec = TelemetryOptOut.Apply(Spec("resume", "x"), AgentKind.Codex, TelemetryChoices.None);

        Assert.Equal(["-c", "analytics.enabled=false", "resume", "x"], spec.Arguments);
        Assert.False(spec.Environment.ContainsKey("DISABLE_ERROR_REPORTING"));
    }

    [Fact]
    public void A_switch_left_on_and_an_agent_without_switches_change_nothing()
    {
        var codexOn = TelemetryChoices.None.With(TelemetrySwitches.CodexAnalytics, false);
        var errorsOn = TelemetryChoices.None.With(TelemetrySwitches.ClaudeErrorReports, false);
        var spec = Spec("login");

        Assert.Same(spec, TelemetryOptOut.Apply(spec, AgentKind.Codex, codexOn));
        Assert.Same(spec, TelemetryOptOut.Apply(spec, AgentKind.Antigravity, TelemetryChoices.None));
        Assert.False(TelemetryOptOut.Apply(spec, AgentKind.Claude, errorsOn).Environment
            .ContainsKey("DISABLE_ERROR_REPORTING"));
    }
}
