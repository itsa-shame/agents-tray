namespace AgentsTray.Domain.Memory;

/// <summary>
///     Notes of Claude Code's own memory that can be imported into the shared memory (docs/shared-memory/PLAN.md,
///     decision 11): the notes of one type in one project, counted. The files stay where they are.
/// </summary>
/// <param name="Project">The project of the shared memory the notes would go to.</param>
/// <param name="Type">Claude Code's type of the notes: <c>user</c>, <c>feedback</c>, <c>project</c>, <c>reference</c>; <c>other</c> for a note that names none.</param>
/// <param name="Notes">How many note files there are.</param>
/// <param name="New">How many of them were not imported yet, or changed since they were.</param>
public sealed record MemoryImportGroup(string Project, string Type, int Notes, int New);
