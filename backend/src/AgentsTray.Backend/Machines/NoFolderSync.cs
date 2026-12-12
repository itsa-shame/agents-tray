using AgentsTray.Core.Services.Settings.State;
using AgentsTray.Domain.Config.Machines;
using AgentsTray.Domain.Folders;

namespace AgentsTray.Backend.Machines;

/// <summary>
///     Folders without synchronization (tests of the launch path): a stored mapping is ready at once, a folder without one
///     is reviewed as a plain folder. The product's is <see cref="Folders.FolderSync" />.
/// </summary>
public sealed class NoFolderSync(AppState state) : IFolderSync
{
    public Task<FolderMapping?> ReadyAsync(string machineId, string localFolder, CancellationToken cancel)
    {
        return Task.FromResult(state.Config.FolderMappings.Find(new FolderMappingKey(machineId, localFolder)));
    }

    public Task<FolderReview> ReviewAsync(string machineId, string localFolder, CancellationToken cancel)
    {
        return Task.FromResult(new FolderReview(machineId, localFolder, false) { Ignores = FolderIgnores.Default });
    }

    /// <summary>A stored mapping is ready at once: its first copy has always ended.</summary>
    public Task<bool> DropUnfinishedAsync(string machineId, string localFolder)
    {
        return Task.FromResult(false);
    }
}
