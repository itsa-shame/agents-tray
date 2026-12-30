using AgentsToolkit.WinUI.Design;

namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>What the desktop says about its look: app light/dark, transparency, accent, panel light/dark, motion.</summary>
/// <param name="Animations">False: the user turned the desktop's animations off, and the tray icon stands still.</param>
public sealed record ThemeInfo(
    bool LightApps,
    bool Transparency,
    Rgba? Accent,
    bool LightPanel,
    bool Animations = true);
