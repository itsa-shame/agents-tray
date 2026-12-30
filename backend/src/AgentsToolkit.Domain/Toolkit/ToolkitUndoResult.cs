namespace AgentsToolkit.Domain.Toolkit;

/// <summary>An undo (<c>toolkit.undo</c>): the toolkit after its pass, and the entries it left as they are.</summary>
public sealed record ToolkitUndoResult(ToolkitInfo Info)
{
    /// <summary>The entries changed again after the change (<c>kind/name</c>), left as they are.</summary>
    public IReadOnlyList<string> Left { get; init; } = [];
}
