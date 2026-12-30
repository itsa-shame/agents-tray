using AgentsToolkit.WinUI.Common;

namespace AgentsToolkit.WinUI.Components.Folders.Models;

/// <summary>A mapping's state in a few words, and how much it wants the user (its colour).</summary>
public sealed record FolderStatus(string Text, StateLevel Level);
