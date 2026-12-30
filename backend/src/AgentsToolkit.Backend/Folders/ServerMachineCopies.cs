using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Domain.Folders;

namespace AgentsToolkit.Backend.Folders;

/// <summary>
///     A server's copies of local folders (docs/protocol/methods.md, "A server's copies"), by the copy's name: made and
///     set up for git, their refs read and moved in a history exchange, a conflict's losing path set aside, removed.
/// </summary>
/// <param name="limit">How long each call may take.</param>
internal sealed class ServerMachineCopies(ServerMachineHost server, TimeSpan limit)
{
    /// <summary>The copy's folder on the server, made when missing.</summary>
    public Task<string> PrepareAsync(string name, CopySetup setup)
    {
        return server.AskAsync((machine, cancel) => machine.Copies.PrepareAsync(name, setup, cancel), limit);
    }

    public Task<CopyRefs> RefsAsync(string name)
    {
        return server.AskAsync((machine, cancel) => machine.Copies.RefsAsync(name, cancel), limit);
    }

    public Task<RefMovesOutcome> MoveRefsAsync(string name, IReadOnlyList<RefMove> moves)
    {
        return server.AskAsync((machine, cancel) => machine.Copies.MoveRefsAsync(name, moves, cancel), limit);
    }

    /// <summary>Where the path went on the server.</summary>
    public Task<string> SetAsideAsync(string name, string path)
    {
        return server.AskAsync((machine, cancel) => machine.Copies.SetAsideAsync(name, path, cancel), limit);
    }

    public Task RemoveAsync(string name)
    {
        return server.AskAsync((machine, cancel) => machine.Copies.RemoveAsync(name, cancel), limit);
    }
}
