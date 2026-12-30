namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A variable the tray sets in the agent's process, shown read-only: what it is for, and that it lasts only the
///     session.
/// </summary>
public sealed record TrayVariableRow(string Name, string Value, string Help, string Tag);