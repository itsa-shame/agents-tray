namespace AgentsToolkit.WinUI.Components.Memory.Models;

/// <summary>What the memory browser's list is ordered by.</summary>
public enum MemorySort
{
    Changed,
    Added,
    Title,
    Project,

    /// <summary>Who changed the page last.</summary>
    Writer
}
