using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Folders;

/// <summary>The user's answers to a <see cref="FolderReview" />: the own patterns, and the line endings.</summary>
/// <param name="LineEndings">
///     <see cref="LineEndingChoice.Lf" /> or <see cref="LineEndingChoice.Crlf" /> when the review had CRLF facts;
///     <see cref="LineEndingChoice.None" /> otherwise.
/// </param>
public sealed record FolderAnswers(IReadOnlyList<string> Ignores, LineEndingChoice LineEndings)
{
    public bool Equals(FolderAnswers? other)
    {
        return other is not null && LineEndings == other.LineEndings && Ignores.SequenceEqual(other.Ignores);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(LineEndings, Ignores.Count);
    }
}
