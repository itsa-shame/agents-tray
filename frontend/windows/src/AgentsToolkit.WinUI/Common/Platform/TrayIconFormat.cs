namespace AgentsToolkit.WinUI.Common.Platform;

/// <summary>The tray icon's pixels per side and whether it is a menu-bar template image (macOS).</summary>
public readonly record struct TrayIconFormat(int Size, bool Template);