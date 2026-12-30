namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>A restore or an undo (docs/toolkit-history/PLAN.md, T5, T6) and the pass that wrote it into the folders.</summary>
/// <param name="Left">The entries an undo left as they are: changed again after the change it undid.</param>
public sealed record ToolkitRestoreResult(ToolkitPassResult Pass, IReadOnlyList<ToolkitKey> Left);
