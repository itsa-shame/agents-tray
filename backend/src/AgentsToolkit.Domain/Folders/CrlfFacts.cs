namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     A repository whose working tree has CRLF line endings where git stores LF (decision 19): the question a mapping
///     asks once.
/// </summary>
/// <param name="Files">How many files git would convert (<c>git ls-files --eol</c>: <c>i/lf w/crlf</c>).</param>
/// <param name="Uncommitted">The working tree has uncommitted changes: the switch to LF is refused until they are committed.</param>
public sealed record CrlfFacts(int Files, bool Uncommitted);
