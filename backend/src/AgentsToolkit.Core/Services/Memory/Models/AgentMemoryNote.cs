namespace AgentsToolkit.Core.Services.Memory.Models;

/// <summary>
///     One note of an agent's own memory, as its <see cref="Abstractions.IAgentMemorySource" /> read it: what the
///     import needs to place it in the shared memory and to write it as a page.
/// </summary>
/// <param name="WorkingFolder">
///     The folder the note is about, as the agent recorded it: the shared memory's project is the one that folder
///     has. Null when the agent recorded none.
/// </param>
/// <param name="FallbackProject">
///     The project's name when no working folder tells it: the agent's own name for the note's project, or
///     <see cref="Domain.Memory.MemoryImportGroup.AllProjects" /> for a note that is about no project.
/// </param>
/// <param name="Type">The agent's type of the note, one of its source's types; <see cref="OtherType" /> without one.</param>
/// <param name="Rule">Whether the note tells how to work (a rule page) and not what is so (a fact page).</param>
/// <param name="Slug">What the page's file is named after: the note file's name, a knowledge item's folder.</param>
/// <param name="Name">The note's name: the page's title.</param>
/// <param name="Description">A line that says what the note is about; empty without one.</param>
/// <param name="Body">The note's text.</param>
/// <param name="Source">Where the note is: a file or a folder. What the import remembers it by.</param>
/// <param name="Written">When the note was last written (UTC).</param>
public sealed record AgentMemoryNote(
    string? WorkingFolder,
    string FallbackProject,
    string Type,
    bool Rule,
    string Slug,
    string Name,
    string Description,
    string Body,
    string Source,
    DateTime Written)
{
    /// <summary>The type of a note whose agent gave it none.</summary>
    public const string OtherType = "other";
}
