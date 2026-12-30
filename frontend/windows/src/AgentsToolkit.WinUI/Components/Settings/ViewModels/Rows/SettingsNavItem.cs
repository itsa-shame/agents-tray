using System.Windows.Input;
using AgentsToolkit.WinUI.Components.Settings.Models;

namespace AgentsToolkit.WinUI.Components.Settings.ViewModels.Rows;

/// <summary>
///     A node of the settings' tree, a tab (card) or a link on a section's page: its title and place in the tree.
///     A tap on the title selects it; a tap on the chevron cell opens or closes what has pages under it (a section,
///     or a page like Machines), and selects any other page.
/// </summary>
public sealed record SettingsNavItem(
    SettingsPageId Page,
    string Title,
    int Depth,
    bool IsGroup,
    bool HasPages,
    bool IsExpanded,
    bool IsSelected,
    ICommand Select,
    ICommand ChevronTap)
{
    public bool IsTopLevel => Depth == 0;

    /// <summary>Something there waits for a choice (the shared toolkit's conflicts): a dot after the title.</summary>
    public bool HasMark { get; init; }
}