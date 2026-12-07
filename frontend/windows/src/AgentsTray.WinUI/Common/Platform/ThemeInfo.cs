using AgentsTray.WinUI.Design;

namespace AgentsTray.WinUI.Common.Platform;

/// <summary>What the desktop says about its look: app light/dark, transparency, accent, panel light/dark.</summary>
public sealed record ThemeInfo(bool LightApps, bool Transparency, Rgba? Accent, bool LightPanel);