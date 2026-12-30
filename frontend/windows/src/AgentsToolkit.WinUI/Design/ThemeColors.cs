namespace AgentsToolkit.WinUI.Design;

/// <summary>The colour tokens of the design code (Windows 11 look on WinUI tokens; see docs/design.md).</summary>
public sealed record ThemeColors(
    bool IsLight,
    bool UseAcrylic,
    Rgba SurfaceFill,
    Rgba SurfaceStroke,
    Rgba TextPrimary,
    Rgba TextSecondary,
    Rgba TextTertiary,
    Rgba TextDisabled,
    Rgba TextOnAccent,
    Rgba ControlFill,
    Rgba ControlFillHover,
    Rgba ControlStroke,
    Rgba SubtleFillHover,
    Rgba Divider,
    Rgba TrackFill,
    Rgba Critical,
    Rgba Caution,
    Rgba Success,
    Rgba AccentBase,
    Rgba AccentFill,
    Rgba AccentFillHover,
    Rgba AccentText,
    Rgba AccentArea,
    Rgba SelectionFill);