namespace AgentsToolkit.Sandbox.Services.Tmux.Models;

/// <summary>
///     A session of the tmux stand-in (<c>&lt;server&gt;/tmux/sessions/&lt;name&gt;.json</c>): its name (a launch id), the
///     host process that keeps it and the program it runs, the folder (as the server names it), what it was started for
///     (agent, subscription), when.
/// </summary>
public sealed record TmuxSession(string Name, int HostPid, string Folder, IReadOnlyList<string> Program, string Created)
{
    /// <summary>The program's process once the host started it; 0 before.</summary>
    public int ProgramPid { get; init; }

    public string? Agent { get; init; }

    public string? Account { get; init; }
}
