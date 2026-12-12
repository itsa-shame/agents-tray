using System.Windows.Input;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Config;
using AgentsTray.Domain.Launch.Telemetry;
using AgentsTray.WinUI.Components.Settings.ViewModels.Rows;
using AgentsTray.WinUI.Resources;

namespace AgentsTray.WinUI.Components.Settings.Helpers;

/// <summary>The telemetry part of the configurations page, built from the choices the page shows (drafted or saved).</summary>
public static class TelemetryPage
{
    /// <summary>The agent's switches: ticked = off at launch.</summary>
    public static IReadOnlyList<TelemetryRow> Rows(AgentKind agent, TelemetryChoices shown, Texts texts, ICommand toggle)
    {
        return TelemetrySwitches.For(agent)
            .Select(item => new TelemetryRow(item.Id, texts.TelemetryLabel(item), item.Setting, shown.IsOff(item), toggle))
            .ToList();
    }

    /// <summary>Where an agent without switches keeps the choice; empty for an agent that has switches.</summary>
    public static string Note(AgentKind agent, Texts texts)
    {
        return agent == AgentKind.Antigravity ? texts.TelemetryAntigravityNote : "";
    }
}
