using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;
using AgentsToolkit.Domain.Launch.Telemetry;
using AgentsToolkit.WinUI.Common.Mvvm;
using AgentsToolkit.WinUI.Components.Settings.Helpers;
using AgentsToolkit.WinUI.Resources;

namespace AgentsToolkit.WinUI.Tests.Components.Settings;

public class TelemetryPageTests
{
    private static readonly Texts T = Texts.For(Language.En);
    private static readonly RelayCommand<string> Nothing = new(_ => { });

    [Fact]
    public void Every_switch_of_the_agent_is_ticked_until_one_is_left_on()
    {
        var all = TelemetryPage.Rows(AgentKind.Claude, TelemetryChoices.None, T, Nothing);
        var errorsOn = TelemetryPage.Rows(AgentKind.Claude,
            TelemetryChoices.None.With(TelemetrySwitches.ClaudeErrorReports, false), T, Nothing);

        Assert.Equal(["claude-telemetry", "claude-error-reports"], all.Select(row => row.Id));
        Assert.All(all, row => Assert.True(row.IsOff));
        Assert.Equal(["DISABLE_TELEMETRY=1", "DISABLE_ERROR_REPORTING=1"], all.Select(row => row.Setting));
        Assert.Equal("Error reports", all[1].Label);
        Assert.Equal([true, false], errorsOn.Select(row => row.IsOff));
    }

    [Fact]
    public void Codex_shows_its_option_and_antigravity_says_where_its_choice_lives()
    {
        var codex = Assert.Single(TelemetryPage.Rows(AgentKind.Codex, TelemetryChoices.None, T, Nothing));

        Assert.Equal("-c analytics.enabled=false", codex.Setting);
        Assert.Empty(TelemetryPage.Rows(AgentKind.Antigravity, TelemetryChoices.None, T, Nothing));
        Assert.Contains("/config", TelemetryPage.Note(AgentKind.Antigravity, T));
        Assert.Equal("", TelemetryPage.Note(AgentKind.Codex, T));
    }

    [Fact]
    public void Every_switch_has_its_text_in_both_languages()
    {
        foreach (var language in new[] { Language.En, Language.Ru })
        {
            var texts = Texts.For(language);
            Assert.All(TelemetrySwitches.All, item => Assert.NotEmpty(texts.TelemetryLabel(item)));
        }
    }
}
