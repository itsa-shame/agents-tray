using AgentsToolkit.Core.Services.FolderSync.Mutagen;
using AgentsToolkit.MachineHost.Errors;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.Protocol;
using AgentsToolkit.Protocol.Api;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     The folder mappings of a desktop's backend (docs/protocol/methods.md, Folders) over <see cref="FolderSync" />; a
///     backend without it (a screenshot run) has none and refuses changes.
/// </summary>
internal sealed class FoldersApi(FolderSync? folders) : IFoldersApi
{
    public event EventHandler<FoldersChange>? Changed
    {
        add
        {
            if (folders is not null) folders.Changed += value;
        }
        remove
        {
            if (folders is not null) folders.Changed -= value;
        }
    }

    public Task<IReadOnlyList<FolderState>> ListAsync(CancellationToken cancel = default)
    {
        return Task.FromResult(folders?.States ?? []);
    }

    /// <summary>The daemon's list is a process run: on the thread pool. A backend without mappings has no Mutagen.</summary>
    public Task<MutagenInfo> MutagenAsync(CancellationToken cancel = default)
    {
        return folders is null
            ? Task.FromResult(new MutagenInfo(MutagenRelease.Version))
            : BackendErrors.OffThread(folders.Mutagen, cancel);
    }

    public Task<FolderMapOutcome> MapAsync(string machineId, string folder, FolderAnswers? answers,
        CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().MapAsync(machineId, folder, answers, cancel));
    }

    public Task UnmapAsync(string machineId, string folder, bool deleteCopy, CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().UnmapAsync(machineId, folder, deleteCopy, cancel));
    }

    public Task<FolderState> SetIgnoresAsync(string machineId, string folder, IReadOnlyList<string> ignores,
        CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().SetIgnoresAsync(machineId, folder, ignores, cancel));
    }

    public Task<FolderState> ResolveAsync(string machineId, string folder, FolderResolution resolution,
        CancellationToken cancel = default)
    {
        if ((resolution.Path is null) == (resolution.Ref is null))
            return Task.FromException<FolderState>(new BackendException(BackendErrorCode.InvalidArgument,
                "A resolution names a path or a ref."));

        return BackendErrors.RunAsync(() => Sync().ResolveAsync(machineId, folder, resolution, cancel));
    }

    public Task<FolderState> ExchangeAsync(string machineId, string folder, CancellationToken cancel = default)
    {
        return BackendErrors.RunAsync(() => Sync().ExchangeAsync(machineId, folder, cancel));
    }

    private FolderSync Sync()
    {
        return folders ?? throw new BackendException(BackendErrorCode.Unsupported, "This backend keeps no folder mappings.");
    }
}
