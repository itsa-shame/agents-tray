using AgentsToolkit.WinUI.Common.Platform;

namespace AgentsToolkit.WinUI.Common.Shell;

/// <summary>
///     What the folder menu does: start an agent in a folder or in a chosen one; pin a folder (null = last used) or a
///     chosen one.
/// </summary>
public sealed record FolderMenuActions(Action<string> StartIn, Action Choose, Action<string?> Pin, Action ChoosePin)
{
    /// <summary>The selected tile's "Configuration" entries (<see cref="TrayMenus.TileConfig" />); null = no submenu.</summary>
    public IReadOnlyList<MenuEntry>? Configurations { get; init; }

    /// <summary>The selected tile's "Launch in" entries (<see cref="TrayMenus.TileLaunch" />); null = no submenu.</summary>
    public IReadOnlyList<MenuEntry>? LaunchMethods { get; init; }
}