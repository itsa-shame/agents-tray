namespace AgentsToolkit.WinUI.Components.Toolkit.ViewModels;

/// <summary>What the toolkit's sheet does.</summary>
public enum ToolkitSheetMode
{
    /// <summary>The first merge, then the toolkit is on.</summary>
    Enable,

    /// <summary>A subscription joins the enabled toolkit.</summary>
    Join,

    /// <summary>The open conflicts get a variant each.</summary>
    Resolve
}
