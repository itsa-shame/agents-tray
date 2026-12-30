using System.Windows.Input;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     One of the agent's telemetry switches at the bottom of Settings › Configurations: ticked = turned off at launch (the
///     default), with what the tray passes for it (<c>DISABLE_TELEMETRY=1</c>, <c>-c analytics.enabled=false</c>).
/// </summary>
public sealed record TelemetryRow(string Id, string Label, string Setting, bool IsOff, ICommand Toggle);
