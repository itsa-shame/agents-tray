namespace AgentsToolkit.WinUI.Design;

/// <summary>What the tray icon shows: the robot head and, with sessions running, a count badge.</summary>
/// <param name="Size">Pixels per side.</param>
/// <param name="LightPanel">The taskbar or panel is light, so the mark is dark.</param>
/// <param name="Template">macOS menu-bar template: only alpha counts (the system colours it).</param>
/// <param name="Mark">
///     The mark's own colour (a window's title-bar icon, like the card's accent mark); null = panel
///     contrast.
/// </param>
public sealed record TrayIconState(
    int Size,
    int Sessions,
    int Working,
    bool LightPanel,
    Rgba Accent,
    bool Template = false,
    Rgba? Mark = null);