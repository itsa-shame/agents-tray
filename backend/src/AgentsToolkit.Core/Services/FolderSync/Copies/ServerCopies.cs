using AgentsToolkit.Core.Services.FolderSync.Git;
using AgentsToolkit.Core.Services.FolderSync.Helpers;
using AgentsToolkit.Core.Services.FolderSync.Models;
using AgentsToolkit.Core.Services.ServerSessions;
using AgentsToolkit.Domain.Config.Machines;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Core.Services.FolderSync.Copies;

/// <summary>
///     A server's copies of local folders, as its backend keeps them for the local one (docs/protocol/methods.md, "A
///     server's copies"): made and set up with git (the exchange pushes into <c>refs/agents-tray/in/</c>, which needs a
///     repository that accepts shallow updates; the identity and line endings the local repository has), their refs read
///     and moved, the executable bit given back to the files git records as executable (Mutagen copies Windows' files
///     without it; S5), a conflict's path moved aside, a copy removed.
/// </summary>
/// <param name="aside">Where a copy's paths are moved aside: <c>&lt;data&gt;/folders/aside</c> of the service user.</param>
public sealed class ServerCopies(ServerProjects projects, GitRunner git, string aside, TimeProvider time)
{
    /// <summary>The namespace the exchange pushes the local objects into; emptied after each move.</summary>
    public const string IncomingRefs = "refs/agents-tray/in/";

    /// <summary>The copy made when missing, git set up in it when asked; its full path.</summary>
    /// <exception cref="ArgumentException">Not a copy's name.</exception>
    /// <exception cref="IOException">The folder cannot be made.</exception>
    /// <exception cref="GitException">Git failed.</exception>
    public string Prepare(string name, CopySetup setup)
    {
        var folder = projects.Prepare(name);
        if (!setup.Repository) return folder;

        if (!new GitRepository(folder, git).IsTopLevel()) git.Check(folder, "init", "-q");
        git.Check(folder, "config", "receive.shallowUpdate", "true");
        if (setup.UserName is { Length: > 0 } user) git.Check(folder, "config", "user.name", user);
        if (setup.UserEmail is { Length: > 0 } email) git.Check(folder, "config", "user.email", email);
        if (setup.LineEndings == LineEndingChoice.Crlf) git.Check(folder, "config", "core.autocrlf", "true");
        else git.Run(folder, GitRunner.ShortLimit, ["config", "--unset", "core.autocrlf"]);
        return folder;
    }

    /// <exception cref="GitException">Git failed.</exception>
    public CopyRefs Refs(string name)
    {
        return Repository(name).Refs();
    }

    /// <summary>The moves, the incoming namespace emptied, the executable bits set.</summary>
    /// <exception cref="GitException">Git failed.</exception>
    /// <exception cref="ArgumentException">A move names something else than a ref and its object ids.</exception>
    public RefMovesOutcome Move(string name, IReadOnlyList<RefMove> moves)
    {
        if (moves.FirstOrDefault(move => !IsMove(move)) is { } bad)
            throw new ArgumentException($"Not a ref move: {bad.Ref}", nameof(moves));

        var repository = Repository(name);
        var outcome = repository.Move(moves);
        repository.DeleteRefs(IncomingRefs);
        ExecutableBits.Apply(repository.Folder, git);
        return outcome;
    }

    /// <summary>A path of the copy moved into <c>aside/&lt;name&gt;/&lt;time&gt;/</c>; where it went.</summary>
    public string SetAsideInCopy(string name, string path)
    {
        return SetAside.Move(Existing(name), path, Path.Combine(aside, name), time.GetUtcNow());
    }

    /// <summary>The copy deleted (and what was moved aside from it).</summary>
    public void Remove(string name)
    {
        DeleteTree(Path.Combine(projects.Root, Checked(name)));
        DeleteTree(Path.Combine(aside, name));
    }

    /// <summary>A folder deleted whole; git's read-only objects first made writable (Windows refuses to delete them).</summary>
    private static void DeleteTree(string folder)
    {
        if (!Directory.Exists(folder)) return;

        foreach (var file in Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(folder, true);
    }

    /// <summary>A ref git's way (<c>HEAD</c> or under <c>refs/</c>) and values that are object ids (a HEAD also <c>ref:refs/…</c>).</summary>
    private static bool IsMove(RefMove move)
    {
        return FolderMapping.IsRef(move.Ref) && IsValue(move.From, move.Ref) && IsValue(move.To, move.Ref);
    }

    private static bool IsValue(string? value, string name)
    {
        return value is null || FolderMapping.IsObjectId(value) ||
               (name == CopyRefs.Head && value.StartsWith(CopyRefs.SymbolicPrefix, StringComparison.Ordinal) &&
                FolderMapping.IsRef(value[CopyRefs.SymbolicPrefix.Length..]));
    }

    private GitRepository Repository(string name)
    {
        return new GitRepository(Existing(name), git);
    }

    private string Existing(string name)
    {
        var folder = Path.Combine(projects.Root, Checked(name));
        return Directory.Exists(folder)
            ? folder
            : throw new DirectoryNotFoundException($"The copy {name} is not on this server.");
    }

    private static string Checked(string name)
    {
        return ServerFolders.IsName(name) ? name : throw new ArgumentException($"Not the name of a folder's copy: {name}");
    }
}
