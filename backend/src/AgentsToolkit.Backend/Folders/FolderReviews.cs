using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     A new mapping's review (decisions 18, 19): for a repository's top folder git's rules as patterns, the paths git
///     ignores now and the CRLF question; for any other folder (no git here, or a folder inside a repository, which has no
///     history of its own) the default own patterns.
/// </summary>
internal static class FolderReviews
{
    public static FolderReview Of(string machineId, string folder, GitRunner? git)
    {
        if (git is null || !new GitRepository(folder, git).IsTopLevel())
            return new FolderReview(machineId, folder, false) { Ignores = FolderIgnores.Default };

        var ignores = new GitIgnores(folder, git);
        return new FolderReview(machineId, folder, true)
        {
            GitIgnores = ignores.Rules(),
            IgnoredNow = ignores.IgnoredNow(FolderReview.MaxIgnoredNow),
            Crlf = new GitLineEndings(new GitRepository(folder, git), git).Facts()
        };
    }
}
