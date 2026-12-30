using AgentsToolkit.Core.Services.FolderSync.Copies;
using AgentsToolkit.Domain.Folders;
using AgentsToolkit.MachineHost.Errors;

namespace AgentsToolkit.MachineHost.Local;

/// <summary>The copies this machine keeps, over Core's copies: git and files, off the caller's thread.</summary>
/// <param name="copies">Made at the first call: a machine that is asked for no copy looks for no git.</param>
public sealed class LocalMachineCopies(Lazy<ServerCopies> copies) : IMachineCopies
{
    public Task<string> PrepareAsync(string name, CopySetup setup, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => copies.Value.Prepare(name, setup), cancel);
    }

    public Task<CopyRefs> RefsAsync(string name, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => copies.Value.Refs(name), cancel);
    }

    public Task<RefMovesOutcome> MoveRefsAsync(string name, IReadOnlyList<RefMove> moves, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => copies.Value.Move(name, moves), cancel);
    }

    public Task<string> SetAsideAsync(string name, string path, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() => copies.Value.SetAsideInCopy(name, path), cancel);
    }

    public Task RemoveAsync(string name, CancellationToken cancel)
    {
        return BackendErrors.OffThread(() =>
        {
            copies.Value.Remove(name);
            return true;
        }, cancel);
    }
}
