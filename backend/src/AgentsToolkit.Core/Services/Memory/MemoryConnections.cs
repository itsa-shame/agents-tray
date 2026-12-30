using AgentsToolkit.Core.Platform;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Memory.Connection;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Settings.State;
using AgentsToolkit.Core.Services.Subscriptions.Folders;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Core.Services.Memory;

/// <summary>
///     <see cref="IMemoryConnections" /> over the app's state: each agent brings its own folders to connected or not
///     (<see cref="Abstractions.IMemoryConnection" />). A folder that is not there (an agent never used) is left
///     alone, and so is everything while shared memory was never enabled on this computer.
/// </summary>
/// <param name="files">The store's files for this computer; null where the store has no build.</param>
/// <param name="linked">
///     A server's part: whether it holds the link to the store of another computer (its folders follow that, not the
///     server's own setting). Null on the computer that runs the store: the setting decides.
/// </param>
/// <param name="cli">The tray's CLI, which records what the agents write (<see cref="MemoryLink.Cli" />); null: nothing is.</param>
public sealed class MemoryConnections(
    AppState state,
    IAgentsService agents,
    MemoryFiles? files,
    HostOs os,
    ILogger<MemoryConnections> logger,
    Func<bool>? linked = null,
    string? cli = null) : IMemoryConnections
{
    private readonly Lock _gate = new();
    private string? _reconciled;
    private bool _watching;

    public IReadOnlyList<MemoryConnectionResult> Reconcile()
    {
        if (files is null) return [];

        lock (_gate)
        {
            _reconciled = Signature();
            var enabled = Enabled();
            // Never enabled here: no entry of the tray's can be in any folder.
            if (!enabled && !Directory.Exists(files.Root)) return [];

            var ready = enabled && files.IsInstalled();
            var link = MemoryLink.Of(files, os) with { Cli = cli };
            var results = new List<MemoryConnectionResult>();
            foreach (var agent in agents.All)
            foreach (var folder in SubscriptionFolders.For(state.Accounts, agent.Kind, agent.Subscriptions.MainFolder,
                         state.Paths))
            {
                if (!Directory.Exists(folder.Path)) continue;

                var wanted = ready && state.Accounts.Find(folder.AccountId)?.SharedMemory == true;
                results.Add(Apply(agent, folder.AccountId, folder.Path, link with { AccountId = folder.AccountId },
                    wanted));
            }

            return results;
        }
    }

    public void Watch()
    {
        lock (_gate)
        {
            if (_watching) return;

            _watching = true;
        }

        state.Changed += (_, _) =>
        {
            if (Signature() != _reconciled) _ = Task.Run(Reconcile);
        };
    }

    private MemoryConnectionResult Apply(Agents.Abstractions.IAgent agent, string accountId, string folder,
        MemoryLink link, bool wanted)
    {
        try
        {
            var outcome = agent.Memory.Apply(folder, link, wanted);
            if (outcome == MemoryConnectionOutcome.Foreign)
                logger.LogWarning(
                    "memory: {Folder} has an MCP server '{Name}' of its own; the tray leaves it as it is", folder,
                    MemoryLink.ServerName);
            else if (outcome != MemoryConnectionOutcome.Unchanged)
                logger.LogInformation("memory: {Folder} {Outcome}", folder,
                    outcome == MemoryConnectionOutcome.Connected ? "connected" : "disconnected");
            return new MemoryConnectionResult(agent.Kind, accountId, folder, wanted, outcome);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or FormatException)
        {
            logger.LogWarning("memory: {Folder} could not be {Wanted}: {Message}", folder,
                wanted ? "connected" : "disconnected", error.Message);
            return new MemoryConnectionResult(agent.Kind, accountId, folder, wanted, MemoryConnectionOutcome.Unchanged,
                error.Message);
        }
    }

    private bool Enabled()
    {
        return linked?.Invoke() ?? state.Config.SharedMemory;
    }

    /// <summary>What the folders depend on: the switch, and this computer's subscriptions with their own switches.</summary>
    private string Signature()
    {
        return (Enabled() ? "on" : "off") + "|" + string.Join(',', state.Accounts.Accounts
            .Where(account => account.IsLocal)
            .Select(account => $"{account.Agent}:{account.Id}:{(account.SharedMemory ? 1 : 0)}"));
    }
}
