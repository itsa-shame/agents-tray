namespace AgentsToolkit.Domain.Memory;

/// <summary>
///     A folder on a server whose sessions belong to a project of the shared memory (docs/shared-memory/PLAN.md,
///     decision 9): the copy of a local folder is the local folder's project, not one named after the copy.
/// </summary>
/// <param name="Folder">The copy's folder on the server, absolute.</param>
/// <param name="Project">The project's name in the store, as the local folder has it.</param>
public sealed record MemoryRoute(string Folder, string Project);
