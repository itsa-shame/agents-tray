using AgentsToolkit.Backend.Machines;
using AgentsToolkit.Core.Services.Toolkit.Abstractions;
using AgentsToolkit.Core.Services.Toolkit.Helpers;
using AgentsToolkit.Core.Services.Toolkit.Models;
using AgentsToolkit.MachineHost;
using AgentsToolkit.Protocol;

namespace AgentsToolkit.Backend.Toolkit;

/// <summary>
///     A server's subscription's folder in this computer's toolkit (docs/shared-toolkit/PLAN.md, U5, K5): its part reads
///     and writes it through the link, with the server's own OS and backups. A lost link, a refusal or an answer that
///     is not understood is an <see cref="IOException" />, so a pass leaves the folder out and keeps its marks.
/// </summary>
/// <param name="allowed">Which entries the user has let the server have (<see cref="ServerAccess" />).</param>
internal sealed class RemoteToolkitFolder(ServerMachineHost server, string accountId, Func<ToolkitKey, bool> allowed)
    : IToolkitFolder
{
    public string Id => $"{server.MachineId}/{accountId}";

    /// <summary>How long one call may take: a folder with large skills crosses the link whole.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromMinutes(2);

    public FolderSnapshot Read()
    {
        return ToolkitWire.Of(Id, Call((machine, cancel) => machine.Toolkit.ReadAsync(accountId, cancel)))
            with { ReceivesOnly = true, Allowed = allowed };
    }

    public IReadOnlyList<ApplyOutcome> Apply(FolderActions actions, string backupLabel)
    {
        var outcomes = Call((machine, cancel) => machine.Toolkit.ApplyAsync(accountId,
            actions.Writes.Select(ToolkitWire.Of).ToList(), actions.Removes.Select(key => key.ToString()).ToList(),
            actions.Own.Select(key => key.ToString()).ToList(),
            backupLabel, cancel));
        return outcomes.Select(ToolkitWire.Of).ToList();
    }

    public IReadOnlyList<EntryNotes> Check(IReadOnlyList<ToolkitItem> items)
    {
        var notes = Call((machine, cancel) => machine.Toolkit.CheckAsync(accountId, items.Select(ToolkitWire.Of).ToList(),
            cancel));
        return notes.Select(ToolkitWire.Of).ToList();
    }

    /// <exception cref="IOException">The call did not come back with an answer this computer understands.</exception>
    private T Call<T>(Func<IMachineHost, CancellationToken, Task<T>> call)
    {
        try
        {
            return server.AskAsync(call, Limit).GetAwaiter().GetResult();
        }
        catch (Exception error) when (error is BackendException or FormatException)
        {
            throw new IOException($"{Id}: {error.Message}", error);
        }
    }
}
