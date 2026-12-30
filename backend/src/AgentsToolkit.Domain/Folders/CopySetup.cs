using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Domain.Folders;

/// <summary>
///     What a server's copy is set up with (<c>folders.prepareCopy</c>, asked of a server's backend by the local one):
///     git in it or not, its line endings, and the identity its commits carry (the local repository's).
/// </summary>
public sealed record CopySetup(bool Repository, LineEndingChoice LineEndings)
{
    public string? UserName { get; init; }

    public string? UserEmail { get; init; }
}
