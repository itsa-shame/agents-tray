using AgentsTray.Core.Processes;
using AgentsTray.Core.Services.Memory.Import;
using AgentsTray.Core.Services.Memory.Store;
using AgentsTray.Core.Services.Subscriptions;
using AgentsTray.Domain.Agents;
using AgentsTray.Domain.Memory;
using AgentsTray.Protocol;
using Microsoft.Extensions.Logging;

namespace AgentsTray.Backend.Memory;

/// <summary>
///     The import of Claude Code's own memory into this computer's store (docs/shared-memory/PLAN.md, stage M4): the
///     notes of every Claude subscription's folder here, previewed by project and type, and the chosen groups
///     written. Both need the store running: its program names the projects and writes the pages.
/// </summary>
/// <param name="files">The store's files on this computer; null where it has no build.</param>
internal sealed class MemoryImports(
    MemoryHost memory,
    MemoryFiles? files,
    ISubscriptionsService subscriptions,
    ILogger<MemoryImports> logger)
{
    /// <summary>How long one step of the store's program may take.</summary>
    private static readonly TimeSpan StepLimit = TimeSpan.FromSeconds(30);

    /// <exception cref="BackendException">The store does not run.</exception>
    public IReadOnlyList<MemoryImportGroup> Preview()
    {
        return Import().Preview(ClaudeFolders());
    }

    /// <exception cref="BackendException">The store does not run.</exception>
    /// <exception cref="IOException">The record of what was imported cannot be written.</exception>
    public MemoryImportResult Run(IReadOnlyCollection<MemoryImportChoice> choices)
    {
        var result = Import().Import(ClaudeFolders(), choices);
        logger.LogInformation(
            "memory: imported Claude Code's notes: {Written} written, {Unchanged} unchanged, {Failed} failed",
            result.Written, result.Unchanged, result.Failed);
        return result;
    }

    private MemoryImport Import()
    {
        if (files is null || memory.Info.State != MemoryState.Running)
            throw new BackendException(BackendErrorCode.Failed,
                "The shared memory's store does not run: enable shared memory first.");

        return new MemoryImport(files, new ProcessCommandRunner(StepLimit),
            new MemoryImportLedger(Path.Combine(files.Root, MemoryImportLedger.FileName)));
    }

    /// <summary>The folders of this computer's Claude subscriptions, the main one first.</summary>
    private List<string> ClaudeFolders()
    {
        return subscriptions.FoldersOf(AgentKind.Claude).Select(folder => folder.Path).ToList();
    }
}
