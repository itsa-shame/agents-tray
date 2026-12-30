using AgentsToolkit.Core.IO;
using AgentsToolkit.Domain.Config.Machines;

namespace AgentsToolkit.Core.Services.ServerSessions;

/// <summary>
///     The copies of local folders on a server (docs/remote-agents/PLAN.md, Server layout): <c>~/projects/&lt;name&gt;</c>
///     of the service user, each 0700 like the folder that holds them (a copy of the user's code). In this stage a copy is
///     made empty; the synchronization of the files (R6) fills it.
/// </summary>
/// <param name="home">The service user's home folder.</param>
public sealed class ServerProjects(string home)
{
    public string Root => Path.Combine(home, ServerFolders.ProjectsFolder);

    /// <summary>The copy's folder, made when missing: its full path.</summary>
    /// <exception cref="ArgumentException"><paramref name="name" /> is not a copy's name (<see cref="ServerFolders.IsName" />).</exception>
    /// <exception cref="IOException">The folder cannot be made.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder belongs to someone else.</exception>
    public string Prepare(string name)
    {
        if (!ServerFolders.IsName(name)) throw new ArgumentException($"Not the name of a folder's copy: {name}", nameof(name));

        PrivateFolder.Ensure(Root);
        var folder = Path.Combine(Root, name);
        PrivateFolder.Ensure(folder);
        return folder;
    }
}
