namespace AgentsToolkit.WinUI.Components.Memory.Models;

/// <summary>What the memory browser's list is narrowed to; an empty value takes every page.</summary>
/// <param name="Project">The project.</param>
/// <param name="Kind">The store's kind of the page.</param>
/// <param name="Writer">Who added or last changed the page, by the name shown.</param>
/// <param name="Upkeep">The pages the store writes for itself (its reports) are listed too.</param>
public sealed record MemoryFilter(string Project = "", string Kind = "", string Writer = "", bool Upkeep = false);
