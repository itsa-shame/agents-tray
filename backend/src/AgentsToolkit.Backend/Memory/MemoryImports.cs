using AgentsToolkit.Core.IO;
using AgentsToolkit.Core.Processes;
using AgentsToolkit.Core.Services.Agents;
using AgentsToolkit.Core.Services.Memory.Import;
using AgentsToolkit.Core.Services.Memory.Models;
using AgentsToolkit.Core.Services.Memory.Store;
using AgentsToolkit.Core.Services.Subscriptions;
using AgentsToolkit.Domain.Memory;
using AgentsToolkit.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsToolkit.Backend.Memory;

/// <summary>
///     The import of the agents' own memory into this computer's store (docs/shared-memory/PLAN.md, stages M4 and
///     M7): what every agent keeps in the folders of its subscriptions here, read by the agent's own reader,
///     previewed by agent, project and type, and the chosen groups written. Both need the store running: its program
///     names the projects and writes the pages.
/// </summary>
/// <param name="files">The store's files on this computer; null where it has no build.</param>
internal sealed class MemoryImports(
    MemoryHost memory,
    MemoryFiles? files,
    IAgentsService agents,
    ISubscriptionsService subscriptions,
    ILogger<MemoryImports> logger)
{
    /// <summary>How long one step of the store's program may take.</summary>
    private static readonly TimeSpan StepLimit = TimeSpan.FromSeconds(30);

    /// <exception cref="BackendException">The store does not run.</exception>
    public IReadOnlyList<MemoryImportGroup> Preview()
    {
        return Import().Preview(Folders());
    }

    /// <exception cref="BackendException">The store does not run.</exception>
    /// <exception cref="IOException">The record of what was imported cannot be written.</exception>
    public MemoryImportResult Run(IReadOnlyCollection<MemoryImportChoice> choices)
    {
        var result = Import().Import(Folders(), choices);
        logger.LogInformation(
            "memory: imported the agents' own notes: {Written} written, {Unchanged} unchanged, {Failed} failed",
            result.Written, result.Unchanged, result.Failed);
        if (result.Error is { } error) logger.LogWarning("memory: the store did not take a note: {Error}", error);
        return result;
    }

    /// <summary>The store was emptied: what was imported is forgotten, so the next import writes it again.</summary>
    public void Forget()
    {
        if (files is not null) SharedFile.TryDelete(Path.Combine(files.Root, MemoryImportLedger.FileName));
    }

    private MemoryImport Import()
    {
        if (files is null || memory.Info.State != MemoryState.Running)
            throw new BackendException(BackendErrorCode.Failed,
                "The shared memory's store does not run: enable shared memory first.");

        return new MemoryImport(files, new ProcessCommandRunner(StepLimit),
            new MemoryImportLedger(Path.Combine(files.Root, MemoryImportLedger.FileName)));
    }

    /// <summary>The folders of this computer's subscriptions, agent by agent, each agent's main one first.</summary>
    private List<AgentMemoryFolder> Folders()
    {
        return agents.All
            .SelectMany(agent => subscriptions.FoldersOf(agent.Kind)
                .Select(folder => new AgentMemoryFolder(agent.Kind, agent.OwnMemory, folder.Path)))
            .ToList();
    }
}
