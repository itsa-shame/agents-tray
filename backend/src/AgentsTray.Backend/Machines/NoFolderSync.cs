using AgentsTray.Domain.Config.Machines;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     Stage R5's folders: the copy on the server is made empty and nothing is copied, so there is no pass to wait for.
///     R6 puts Mutagen's first pass here.
/// </summary>
public sealed class NoFolderSync : IFolderSync
{
    public Task WaitForFirstPassAsync(FolderMapping mapping, CancellationToken cancel)
    {
        return Task.CompletedTask;
    }
}
