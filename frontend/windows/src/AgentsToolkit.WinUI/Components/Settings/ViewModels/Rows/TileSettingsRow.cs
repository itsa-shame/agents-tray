using System.Windows.Input;
using AgentsToolkit.Domain.Agents;
using AgentsToolkit.Domain.Config;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A row of the tiles table: shown or hidden (check box), the agent's mark and the name, the agent, the
///     background.
/// </summary>
public sealed record TileSettingsRow(
    string Id,
    string Name,
    AgentKind Agent,
    string AgentName,
    bool IsShown,
    TileColor Color,
    bool IsSelected,
    bool IsMatch,
    ICommand Toggle,
    ICommand Select);