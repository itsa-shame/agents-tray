using AgentsToolkit.Domain.Memory;

namespace AgentsToolkit.WinUI.Components.Memory.Models;

/// <summary>A line of what a version changed, as the memory browser shows it: with its sign, or "…" for what is left out.</summary>
public sealed class MemoryDiffRow(MemoryDiffLine line)
{
    public string Text { get; } = line.Kind switch
    {
        MemoryDiffLineKind.Added => "+ " + line.Text,
        MemoryDiffLineKind.Removed => "− " + line.Text,
        MemoryDiffLineKind.Gap => "…",
        _ => "  " + line.Text
    };

    public bool IsAdded { get; } = line.Kind == MemoryDiffLineKind.Added;

    public bool IsRemoved { get; } = line.Kind == MemoryDiffLineKind.Removed;
}
