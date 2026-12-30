namespace AgentsToolkit.WinUI.Components.Settings.Models;

/// <summary>
///     A node with its place in the tree: the section above it, its depth (0 = top level), and whether it is a
///     section.
/// </summary>
public sealed record SettingsNode(SettingsPageId Page, SettingsPageId? Parent, int Depth, bool IsGroup);