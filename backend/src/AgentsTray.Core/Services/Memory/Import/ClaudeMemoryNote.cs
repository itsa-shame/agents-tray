namespace AgentsTray.Core.Services.Memory.Import;

/// <summary>
///     One note of Claude Code's own memory: a Markdown file under a project's <c>memory/</c> folder, with a name, a
///     description and a type in its frontmatter.
/// </summary>
/// <param name="Project">The project of the shared memory the note belongs to.</param>
/// <param name="Type"><c>user</c>, <c>feedback</c>, <c>project</c>, <c>reference</c>; <c>other</c> without one.</param>
/// <param name="Name">The note's name: its frontmatter's, else the file's.</param>
/// <param name="Body">The text after the frontmatter.</param>
/// <param name="SourceFile">Where the note is.</param>
/// <param name="Written">When the file was last written (UTC).</param>
public sealed record ClaudeMemoryNote(
    string Project,
    string Type,
    string Name,
    string Description,
    string Body,
    string SourceFile,
    DateTime Written)
{
    public const string OtherType = "other";

    /// <summary>The types Claude Code gives its notes.</summary>
    public static readonly IReadOnlyList<string> Types = ["user", "feedback", "project", "reference"];
}
