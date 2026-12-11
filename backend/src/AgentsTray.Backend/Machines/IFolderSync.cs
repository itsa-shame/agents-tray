using AgentsTray.Domain.Config.Machines;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     The synchronization of a local folder with its copy on a server (docs/remote-agents/PLAN.md, Folders): a launch
///     there waits for the mapping's first pass before the agent starts (Launching, step 2).
/// </summary>
public interface IFolderSync
{
    /// <summary>Returns once the copy holds the folder (its first pass is done), or throws why it cannot.</summary>
    /// <exception cref="Protocol.BackendException">The copy cannot be brought in step (R6: Mutagen's failure).</exception>
    Task WaitForFirstPassAsync(FolderMapping mapping, CancellationToken cancel);
}
