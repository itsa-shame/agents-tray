namespace AgentsToolkit.WinUI.Common.Controls;

public enum ButtonKind
{
    /// <summary>Accent fill, text on accent: the primary action.</summary>
    Accent,

    /// <summary>Control fill with a hairline stroke.</summary>
    Standard,

    /// <summary>A 28 px icon button, subtle fill on hover.</summary>
    Icon,

    /// <summary>A 28 px icon button in accent fill: one that is on ("find by shortcut" waiting for keys).</summary>
    IconAccent,

    /// <summary>Accent text, subtle fill on hover.</summary>
    Text,

    /// <summary>Critical fill: confirms something destructive.</summary>
    Danger
}