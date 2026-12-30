using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     Decision 19: a working tree with CRLF endings where git stores LF (Git for Windows' default <c>core.autocrlf=true</c>
///     makes most Windows checkouts so: S5's django clone had 4,550 such files), and the switch of a repository to LF.
/// </summary>
public sealed class GitLineEndings(GitRepository repository, GitRunner git)
{
    /// <summary>The CRLF facts; null when git converts no file (an LF tree, or no git).</summary>
    public CrlfFacts? Facts()
    {
        var result = git.Run(repository.Folder, GitRunner.TransferLimit, ["ls-files", "-z", "--eol"]);
        if (!result.Succeeded) return null;

        var files = result.Output.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Count(entry => entry.StartsWith("i/lf ", StringComparison.Ordinal) && entry.Contains(" w/crlf ", StringComparison.Ordinal));
        return files == 0 ? null : new CrlfFacts(files, repository.Uncommitted().Length > 0);
    }

    /// <summary>
    ///     The repository's own <c>core.autocrlf=false</c> and <c>core.eol=lf</c>, the index read again and the files checked
    ///     out again with LF. Refused (null) while tracked files have uncommitted changes: their content would be lost.
    /// </summary>
    /// <returns>The uncommitted changes that refused it; null when it was done.</returns>
    /// <exception cref="GitException">Git failed on the way (the repository's config is set; the files may be as before).</exception>
    public string? SwitchToLf()
    {
        var uncommitted = repository.Uncommitted();
        if (uncommitted.Length > 0) return uncommitted;

        var folder = repository.Folder;
        git.Check(folder, "config", "core.autocrlf", "false");
        git.Check(folder, "config", "core.eol", "lf");
        git.Check(folder, GitRunner.TransferLimit, ["rm", "-r", "-q", "--cached", "."]);
        git.Check(folder, GitRunner.TransferLimit, ["reset", "-q", "--hard"]);
        return null;
    }
}
