using AgentsToolkit.Domain.Agents;

namespace AgentsToolkit.Domain.Memory;

/// <summary>
///     Notes of an agent's own memory that can be imported into the shared memory (docs/shared-memory/PLAN.md,
///     decision 11 and stage M7): the notes of one type that one agent keeps for one project, counted. The files
///     stay where they are.
/// </summary>
/// <param name="Agent">Whose notes they are.</param>
/// <param name="Project">
///     The project of the shared memory the notes would go to; <see cref="AllProjects" /> for notes that are about no
///     project.
/// </param>
/// <param name="Type">
///     The agent's type of the notes. Claude Code: <c>user</c>, <c>feedback</c>, <c>project</c>, <c>reference</c>;
///     Codex: <c>summary</c>, <c>handbook</c>, <c>session</c>; Antigravity: <c>knowledge</c>; <c>other</c> for a note
///     that names none.
/// </param>
/// <param name="Notes">How many notes there are.</param>
/// <param name="New">How many of them were not imported yet, or changed since they were.</param>
public sealed record MemoryImportGroup(AgentKind Agent, string Project, string Type, int Notes, int New)
{
    /// <summary>The store's own project for what holds in every project: a page there is found from each of them.</summary>
    public const string AllProjects = "_global";
}
