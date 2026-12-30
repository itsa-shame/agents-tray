using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     A repository as the history exchange sees it (decision 17; docs/remote-agents/measurements/s4-s5-folders.md): its
///     refs (branches, tags, <c>HEAD</c>), what is open in it, guarded moves of refs with the index reset after a move of
///     the checked-out branch (its files are Mutagen's), and the tray's own refs. The same class works on this computer's
///     folder and, in a server's backend, on the copy.
/// </summary>
public sealed class GitRepository(string folder, GitRunner git)
{
    public string Folder { get; } = folder;

    /// <summary>What an open rebase, merge, cherry-pick or revert leaves in the git folder.</summary>
    private static readonly string[] OpenOperations =
        ["rebase-merge", "rebase-apply", "MERGE_HEAD", "CHERRY_PICK_HEAD", "REVERT_HEAD"];

    private const string Zero = "0000000000000000000000000000000000000000";

    /// <summary>
    ///     The folder is the top of a repository or of a worktree (a folder inside one is not: it has no history of its
    ///     own). git reports the top by its real path, so the folder is compared by its real path too: one reached through
    ///     a link (macOS's <c>/tmp</c> and <c>/var/folders</c>, a linked projects folder, a junction) is still the top.
    /// </summary>
    public bool IsTopLevel()
    {
        var result = git.Run(Folder, GitRunner.ShortLimit, ["rev-parse", "--show-toplevel"]);
        return result.Succeeded && RealPath.Same(result.Output.Trim(), Folder, Host.Current);
    }

    /// <summary>The refs the exchange compares, and what is open.</summary>
    /// <exception cref="GitException">Git failed.</exception>
    public CopyRefs Refs()
    {
        var refs = new Dictionary<string, string>(StringComparer.Ordinal);
        var listed = git.Check(Folder, "for-each-ref", "--format=%(objectname) %(refname)", "refs/heads", "refs/tags");
        foreach (var line in listed.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var space = line.IndexOf(' ');
            if (space > 0) refs[line[(space + 1)..]] = line[..space];
        }

        var symbolic = git.Run(Folder, GitRunner.ShortLimit, ["symbolic-ref", "-q", "HEAD"]);
        if (symbolic.Succeeded)
        {
            // A branch with no commit yet (a fresh repository) has no value: the other side's HEAD is taken.
            var branch = symbolic.Output.Trim();
            if (refs.ContainsKey(branch)) refs[CopyRefs.Head] = CopyRefs.SymbolicPrefix + branch;
        }
        else if (git.Run(Folder, GitRunner.ShortLimit, ["rev-parse", "-q", "--verify", "HEAD"]) is { Succeeded: true } detached)
        {
            refs[CopyRefs.Head] = detached.Output.Trim();
        }

        return new CopyRefs(refs) { Busy = Busy() };
    }

    /// <summary>The open operation that makes the exchange wait; null when none.</summary>
    public string? Busy()
    {
        var gitDir = git.Run(Folder, GitRunner.ShortLimit, ["rev-parse", "--absolute-git-dir"]);
        if (!gitDir.Succeeded) return null;

        var path = gitDir.Output.Trim();
        return OpenOperations.FirstOrDefault(name => Path.Exists(Path.Combine(path, name)));
    }

    /// <summary>
    ///     Each ref moved with its old value as a guard (a ref changed meanwhile is refused and left), then the index reset
    ///     when <c>HEAD</c> or its branch moved.
    /// </summary>
    /// <exception cref="GitException">The reset failed.</exception>
    public RefMovesOutcome Move(IReadOnlyList<RefMove> moves)
    {
        var head = HeadBranch();
        var moved = new List<string>();
        var refused = new List<string>();
        foreach (var move in moves.OrderBy(move => move.Ref == CopyRefs.Head))
            (MoveOne(move) ? moved : refused).Add(move.Ref);

        if (moved.Contains(CopyRefs.Head) || (head is not null && moved.Contains(head)))
            git.Check(Folder, "reset", "-q", "--mixed");
        return new RefMovesOutcome(moved, refused);
    }

    /// <summary>Every ref under a prefix of the tray's (<c>refs/agents-tray/…</c>) deleted.</summary>
    /// <exception cref="GitException">Git failed.</exception>
    public void DeleteRefs(string prefix)
    {
        var listed = git.Check(Folder, "for-each-ref", "--format=delete %(refname)", prefix);
        if (listed.Trim().Length > 0) git.Check(Folder, GitRunner.ShortLimit, ["update-ref", "--stdin"], listed);
    }

    /// <summary>A ref set without a guard (the tray's own refs: the server's branches as last fetched, kept values).</summary>
    /// <exception cref="GitException">Git failed.</exception>
    public void SetRef(string name, string value)
    {
        git.Check(Folder, "update-ref", name, value);
    }

    /// <summary>Whether <paramref name="ancestor" /> is an ancestor of (or equal to) <paramref name="of" />.</summary>
    public bool IsAncestor(string ancestor, string of)
    {
        return git.Run(Folder, GitRunner.ShortLimit, ["merge-base", "--is-ancestor", ancestor, of]).Succeeded;
    }

    /// <summary>Uncommitted changes to tracked files (what a switch of line endings would lose).</summary>
    /// <exception cref="GitException">Git failed.</exception>
    public string Uncommitted()
    {
        return git.Check(Folder, "status", "--porcelain=v1", "--untracked-files=no").Trim();
    }

    /// <summary>The identity commits here carry (the repository's, else the user's): name and e-mail, null when unset.</summary>
    public (string? Name, string? Email) Identity()
    {
        return (Config("user.name"), Config("user.email"));
    }

    public string? Config(string key)
    {
        var result = git.Run(Folder, GitRunner.ShortLimit, ["config", "--get", key]);
        return result.Succeeded && result.Output.Trim().Length > 0 ? result.Output.Trim() : null;
    }

    private string? HeadBranch()
    {
        var result = git.Run(Folder, GitRunner.ShortLimit, ["symbolic-ref", "-q", "HEAD"]);
        return result.Succeeded ? result.Output.Trim() : null;
    }

    private bool MoveOne(RefMove move)
    {
        if (move.Ref == CopyRefs.Head) return MoveHead(move);

        string[] arguments = move.To is null
            ? ["update-ref", "-d", move.Ref, move.From ?? ""]
            : ["update-ref", move.Ref, move.To, move.From ?? Zero];
        return git.Run(Folder, GitRunner.ShortLimit, arguments).Succeeded;
    }

    /// <summary><c>HEAD</c> to a branch (symbolic) or a commit (detached), only while it still has its old value.</summary>
    private bool MoveHead(RefMove move)
    {
        var now = Refs().Refs.GetValueOrDefault(CopyRefs.Head);
        if (now != move.From || move.To is null) return false;

        var to = move.To;
        return to.StartsWith(CopyRefs.SymbolicPrefix, StringComparison.Ordinal)
            ? git.Run(Folder, GitRunner.ShortLimit, ["symbolic-ref", CopyRefs.Head, to[CopyRefs.SymbolicPrefix.Length..]]).Succeeded
            : git.Run(Folder, GitRunner.ShortLimit, ["update-ref", "--no-deref", CopyRefs.Head, to]).Succeeded;
    }
}
