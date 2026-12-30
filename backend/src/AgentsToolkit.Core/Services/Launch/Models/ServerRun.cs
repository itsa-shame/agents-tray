namespace AgentsToolkit.Core.Services.Launch.Models;

/// <summary>
///     A launch whose agent runs on a server (docs/remote-agents/PLAN.md, Launching): the terminal here runs the local
///     runner (<c>run --machine &lt;id&gt; --launch &lt;id&gt;</c>), which attaches to the launch's tmux session there.
/// </summary>
/// <param name="LaunchId">The launch: it names the server's tmux session and the local runner's pass.</param>
/// <param name="ServerFolder">The folder's copy on the server, where a new session starts; null attaches to a running one.</param>
public sealed record ServerRun(string MachineId, string LaunchId, string? ServerFolder)
{
    /// <summary>A new session (the agent starts), not an attach to a running one.</summary>
    public bool IsNew => ServerFolder is not null;
}
