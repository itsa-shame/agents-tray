using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.MachineHost;

/// <summary>
///     The copies a machine keeps of another computer's folders (docs/protocol/methods.md, "A server's copies"), by the
///     copy's name: made and set up for git, their refs read and moved in a history exchange, a conflict's losing path
///     set aside, removed.
/// </summary>
public interface IMachineCopies
{
    /// <summary>The copy's folder, made when missing.</summary>
    Task<string> PrepareAsync(string name, CopySetup setup, CancellationToken cancel);

    Task<CopyRefs> RefsAsync(string name, CancellationToken cancel);

    Task<RefMovesOutcome> MoveRefsAsync(string name, IReadOnlyList<RefMove> moves, CancellationToken cancel);

    /// <summary>Where the path went.</summary>
    Task<string> SetAsideAsync(string name, string path, CancellationToken cancel);

    Task RemoveAsync(string name, CancellationToken cancel);
}
