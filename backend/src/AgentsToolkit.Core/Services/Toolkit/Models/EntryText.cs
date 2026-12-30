using AgentsToolkit.Domain.Toolkit;

namespace AgentsToolkit.Core.Services.Toolkit.Models;

/// <summary>One part of an entry as the history's diff shows it (docs/toolkit-history/PLAN.md, T7, T8).</summary>
/// <param name="Text">The part's text; null for a file that is no text.</param>
/// <param name="Size">The part's size in bytes.</param>
/// <param name="Digest">The SHA-256 of its bytes: two parts are the same when their digests are.</param>
public sealed record EntryText(ToolkitTextKind Kind, string Name, string? Text, long Size, string Digest);
