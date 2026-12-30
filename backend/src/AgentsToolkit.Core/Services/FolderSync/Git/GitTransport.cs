using AgentsToolkit.Core.Services.FolderSync.Models;

namespace AgentsToolkit.Core.Services.FolderSync.Git;

/// <summary>
///     Git's own transport between this computer's repository and the copy's (decision 17), through the shim's ssh (the
///     tray's SSH configuration: <c>GIT_SSH</c>). Objects go into the tray's namespaces only (the copy's
///     <c>refs/agents-tray/in/</c>, here <c>refs/agents-tray/&lt;machine&gt;/</c>); moving the real refs is the exchange's
///     next step. The server's <c>receive-pack</c> runs without hooks; a shallow repository pushes too (the copy accepts
///     shallow updates).
/// </summary>
public sealed class GitTransport(GitRunner git)
{
    /// <summary>The copy as git's scp-like address: the server's Host entry and the path in the service user's home.</summary>
    public static string Url(string host, string serverFolder)
    {
        return host + ":" + serverFolder;
    }

    /// <exception cref="GitException">The push failed.</exception>
    public void Push(string folder, string url, IReadOnlyList<string> refspecs)
    {
        if (refspecs.Count == 0) return;

        git.Check(folder, GitRunner.TransferLimit,
        [
            "push", "-q", "--no-verify", "--receive-pack=git -c core.hooksPath=/dev/null receive-pack", url, .. refspecs
        ]);
    }

    /// <exception cref="GitException">The fetch failed.</exception>
    public void Fetch(string folder, string url, IReadOnlyList<string> refspecs)
    {
        if (refspecs.Count == 0) return;

        git.Check(folder, GitRunner.TransferLimit,
            ["fetch", "-q", "--no-tags", "--no-write-fetch-head", "--no-auto-gc", url, .. refspecs]);
    }
}
